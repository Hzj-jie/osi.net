
Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.event
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.device
Imports osi.service.selector
Imports osi.service.transmitter

Public Class async_getter_device_test
    Inherits [case]

    Private Shared Function eventually_closed() As Boolean
        Dim w As New signal_event()
        Dim r As New mock_dev(Of async_getter_device_test)()
        Dim d As idevice(Of async_getter(Of mock_dev(Of async_getter_device_test))) = New async_getter_mock_dev_device(Of async_getter_device_test)(r, w)
        assert(d.get().not_initialized())
        d.close()
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        assertion.is_false(r.closed())
        w.mark()
        assertion.is_true(timeslice_sleep_wait_until(Function() r.closed(), seconds_to_milliseconds(10)))
        assertion.is_true(d.get().initialized())
        assertion.is_true(d.closed())
        assertion.is_false(d.is_valid())
        Return True
    End Function

    Private Shared Function valid_before_initialized() As Boolean
        Dim w As New signal_event()
        Dim d As idevice(Of async_getter(Of mock_dev(Of async_getter_device_test))) = New async_getter_mock_dev_device(Of async_getter_device_test)(w)
        Dim r As mock_dev(Of async_getter_device_test) = Nothing
        assert(d.get().not_initialized())
        assertion.is_true(d.is_valid())
        assert(Not d.get().get(r))
        assert(r Is Nothing)
        w.mark()
        If assertion.is_true(d.get().wait_until_initialized(seconds_to_milliseconds(1))) Then  ' may not always success
            assertion.is_true(d.is_valid())
            assert(d.get().get(r))
            assert(Not r Is Nothing)
        End If
        Return True
    End Function

    <type_attribute()>
    Private NotInheritable Class adapter_source
        Shared Sub New()
            type_attribute.of(Of adapter_source)().set(New Object())
        End Sub
    End Class

    Private Shared Function concurrent_adapter_convert_runs_once() As Boolean
        Const caller_count As Int32 = 8
        For iter As Int32 = 0 To 7
            Dim gate As New signal_event()
            Dim inner_started As New signal_event()
            Dim inner As New async_thread_safe_lazier(Of adapter_source)(
                Function(ByVal r As ref(Of adapter_source)) As event_comb
                    Return New event_comb(Function() As Boolean
                                              inner_started.mark()
                                              Return waitfor(gate) AndAlso
                                                     goto_next()
                                          End Function,
                                          Function() As Boolean
                                              Return eva(r, New adapter_source()) AndAlso
                                                     goto_end()
                                          End Function)
                End Function)
            Dim convert_count As Int32 = 0
            Dim adapted As async_getter_adapter(Of Object) =
                async_getter_adapter.[New](inner,
                                           Function(ByVal src As adapter_source) As Object
                                               assertion.is_not_null(src)
                                               Interlocked.Increment(convert_count)
                                               Return New Object()
                                           End Function)
            Dim ecs(caller_count - 1) As event_comb
            Dim results(caller_count - 1) As ref(Of Object)
            For i As Int32 = 0 To caller_count - 1
                results(i) = New ref(Of Object)()
                ecs(i) = adapted.get(results(i))
                assert_begin(ecs(i))
            Next
            If Not assertion.is_true(sleep_wait_until(
                                         Function() As Boolean
                                             If Not inner_started.marked() Then
                                                 Return False
                                             End If
                                             For i As Int32 = 0 To caller_count - 1
                                                 If Not ecs(i).pending() Then
                                                     Return False
                                                 End If
                                             Next
                                             Return True
                                         End Function,
                                         1,
                                         seconds_to_milliseconds(10))) Then
                gate.mark()
                Return False
            End If
            gate.mark()
            If Not assertion.is_true(sleep_wait_until(
                                         Function() As Boolean
                                             For i As Int32 = 0 To caller_count - 1
                                                 If Not ecs(i).end() Then
                                                     Return False
                                                 End If
                                             Next
                                             Return True
                                         End Function,
                                         1,
                                         seconds_to_milliseconds(10))) Then
                Return False
            End If
            assertion.equal(convert_count, 1)
            For i As Int32 = 0 To caller_count - 1
                assertion.is_true(ecs(i).end_result())
                assertion.is_not_null(+results(i))
                assertion.reference_equal(+results(i), +results(0))
            Next
        Next
        Return True
    End Function

    Private Shared Function to_device_syncs_close_and_prevents_double_close() As Boolean
        Dim w1 As New signal_event()
        w1.mark()
        Dim r1 As New mock_dev(Of async_getter_device_test)()
        Dim ad1 As New async_getter_mock_dev_device(Of async_getter_device_test)(r1, w1)
        assertion.is_true(ad1.get().wait_until_initialized(seconds_to_milliseconds(5)))
        Dim closing_count As Int32 = 0
        AddHandler ad1.closing, Sub()
                                    Interlocked.Increment(closing_count)
                                End Sub
        Dim o1 As idevice(Of mock_dev(Of async_getter_device_test)) = Nothing
        If assertion.is_true(ad1.to_device(o1)) Then
            o1.close()
            assertion.is_true(ad1.closed())
            assertion.is_false(ad1.idevice_is_valid())
            assertion.equal(closing_count, 1)
            assertion.equal(r1.close_times(), CUInt(1))
            ad1.idevice_close()
            assertion.equal(closing_count, 1)
            assertion.equal(r1.close_times(), CUInt(1))
        End If

        Dim w2 As New signal_event()
        w2.mark()
        Dim r2 As New mock_dev(Of async_getter_device_test)()
        Dim ad2 As New async_getter_mock_dev_device(Of async_getter_device_test)(r2, w2)
        assertion.is_true(ad2.get().wait_until_initialized(seconds_to_milliseconds(5)))
        Dim o2 As idevice(Of mock_dev(Of async_getter_device_test)) = Nothing
        If assertion.is_true(ad2.to_device(o2)) Then
            ad2.idevice_close()
            assertion.is_false(o2.is_valid())
            assertion.equal(r2.close_times(), CUInt(1))
            o2.close()
            assertion.equal(r2.close_times(), CUInt(1))
        End If

        Dim sentinel As idevice(Of mock_dev(Of async_getter_device_test)) =
            New delegate_device(Of mock_dev(Of async_getter_device_test))(New mock_dev(Of async_getter_device_test)())
        Dim o3 As idevice(Of mock_dev(Of async_getter_device_test)) = sentinel
        assertion.is_false(ad2.to_device(o3))
        assertion.reference_equal(o3, sentinel)
        Return True
    End Function

    Private Shared Function ctor_rejects_null_async_getter() As Boolean
        assertion.is_true(assertion.death(Sub()
                                              Dim d As New async_getter_delegate_device(Of Object)(Nothing)
                                              GC.KeepAlive(d)
                                          End Sub))
        GC.Collect()
        GC.WaitForPendingFinalizers()
        Return True
    End Function

    Private NotInheritable Class recording_async_getter_device(Of T)
        Inherits async_getter_device(Of T)

        Public ReadOnly close_calls As New atomic_int()
        Public last_closed As T

        Public Sub New(ByVal c As async_getter(Of T))
            MyBase.New(c)
        End Sub

        Protected Overrides Sub check(ByVal c As T)
        End Sub

        Protected Overrides Function identity(ByVal c As T) As String
            Return Convert.ToString(c)
        End Function

        Protected Overrides Sub close(ByVal c As T)
            last_closed = c
            close_calls.increment()
        End Sub

        Protected Overrides Function validate(ByVal c As T) As Boolean
            Return True
        End Function
    End Class

    Private NotInheritable Class partial_failing_async_getter(Of T)
        Implements async_getter(Of T)

        Private ReadOnly gate As signal_event
        Private ReadOnly partial_value As T
        Private ReadOnly finished_evt As New ManualResetEvent(False)
        Private state As ternary = ternary.unknown

        Public Sub New(ByVal gate As signal_event, ByVal partial_value As T)
            Me.gate = gate
            Me.partial_value = partial_value
        End Sub

        Public Function initialized_wait_handle() As WaitHandle Implements async_getter(Of T).initialized_wait_handle
            Return finished_evt
        End Function

        Public Function alive() As ternary Implements async_getter(Of T).alive
            Return state
        End Function

        Public Function [get](ByRef r As T) As Boolean Implements async_getter(Of T).get
            Return False
        End Function

        Public Function [get](ByVal r As ref(Of T)) As event_comb Implements async_getter(Of T).get
            Return New event_comb(Function() As Boolean
                                      Return waitfor(gate) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      eva(r, partial_value)
                                      state = ternary.false
                                      assert(finished_evt.Set())
                                      Return False
                                  End Function)
        End Function
    End Class

    Private Shared Function failed_uninitialized_close_skips_close_callback() As Boolean
        Dim fail_gate As New signal_event()
        Dim fail_int_getter As New async_thread_safe_lazier(Of Int32)(
            Function(ByVal r As ref(Of Int32)) As event_comb
                Return New event_comb(Function() As Boolean
                                          Return waitfor(fail_gate) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return False
                                      End Function)
            End Function)
        Dim fail_int_dev As New recording_async_getter_device(Of Int32)(fail_int_getter)
        fail_int_dev.idevice_close()
        fail_gate.mark()
        assertion.is_true(fail_int_getter.wait_until_initialized(seconds_to_milliseconds(5)))
        sleep(50)
        assertion.equal(+fail_int_dev.close_calls, 0)

        Dim zero_gate As New signal_event()
        Dim zero_int_getter As New async_thread_safe_lazier(Of Int32)(
            Function(ByVal r As ref(Of Int32)) As event_comb
                Return New event_comb(Function() As Boolean
                                          Return waitfor(zero_gate) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return eva(r, 0) AndAlso
                                                 goto_end()
                                      End Function)
            End Function)
        Dim zero_int_dev As New recording_async_getter_device(Of Int32)(zero_int_getter)
        zero_int_dev.last_closed = -1
        zero_int_dev.idevice_close()
        zero_gate.mark()
        assertion.is_true(sleep_wait_until(Function() +zero_int_dev.close_calls = 1, 1, seconds_to_milliseconds(5)))
        assertion.equal(zero_int_dev.last_closed, 0)

        Dim ref_gate As New signal_event()
        Dim ref_getter As New partial_failing_async_getter(Of Object)(ref_gate, New Object())
        Dim ref_dev As New recording_async_getter_device(Of Object)(ref_getter)
        ref_dev.idevice_close()
        ref_gate.mark()
        assertion.is_true(ref_getter.initialized_wait_handle().WaitOne(seconds_to_milliseconds(5)))
        sleep(50)
        assertion.equal(+ref_dev.close_calls, 0)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return eventually_closed() AndAlso
               valid_before_initialized() AndAlso
               concurrent_adapter_convert_runs_once() AndAlso
               to_device_syncs_close_and_prevents_double_close() AndAlso
               ctor_rejects_null_async_getter() AndAlso
               failed_uninitialized_close_skips_close_callback()
    End Function
End Class

<attributes.test>
Public NotInheritable Class async_getter_adapter_staging_test
    Private NotInheritable Class op_ctrl
        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public fail_op As Boolean
        Public wrap_nested As Boolean
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function run_op(Of RT)(ByVal r As ref(Of RT), ByVal v As RT) As event_comb
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim f As Boolean = fail_op
            Dim make_inner As Func(Of event_comb) =
                Function() As event_comb
                    Dim ie As New event_comb(Function() As Boolean
                                                 If Not s Is Nothing Then
                                                     s.mark()
                                                 End If
                                                 If Not g Is Nothing Then
                                                     Return waitfor(g) AndAlso goto_next()
                                                 End If
                                                 Return goto_next()
                                             End Function,
                                             Function() As Boolean
                                                 eva(r, v)
                                                 If Not d Is Nothing Then
                                                     d.mark()
                                                 End If
                                                 Return Not f AndAlso goto_end()
                                             End Function)
                    inner_ec.set(ie)
                    Return ie
                End Function
            If wrap_nested Then
                Dim nested As event_comb = Nothing
                Return New event_comb(Function() As Boolean
                                          nested = make_inner()
                                          Return waitfor(nested) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return nested.end_result() AndAlso goto_end()
                                      End Function)
            End If
            Return make_inner()
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_dev_T
        Implements dev_T(Of String)

        Shared Sub New()
            type_attribute.of(Of stub_dev_T)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly ctrl As New op_ctrl()

        Public Function send(ByVal i As String) As event_comb Implements T_injector(Of String).send
            Return ctrl.run_op(New ref(Of String)(), i)
        End Function

        Public Function receive(ByVal result As ref(Of String)) As event_comb Implements T_pump(Of String).receive
            Return ctrl.run_op(result, "new")
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return ctrl.run_op(pending, True)
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_flow
        Implements flow

        Shared Sub New()
            type_attribute.of(Of stub_flow)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly ctrl As New op_ctrl()

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow_injector.send
            Return ctrl.run_op(sent, 4UI)
        End Function

        Public Function receive(ByVal buff() As Byte,
                                ByVal offset As UInt32,
                                ByVal count As UInt32,
                                ByVal result As ref(Of UInt32)) As event_comb Implements flow_pump.receive
            Return ctrl.run_op(result, 3UI)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return ctrl.run_op(pending, True)
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of stub_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly ctrl As New op_ctrl()

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return ctrl.run_op(result, New Byte() {1, 2})
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return ctrl.run_op(pending, True)
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_datagram
        Implements datagram

        Shared Sub New()
            type_attribute.of(Of stub_datagram)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly ctrl As New op_ctrl()

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow_injector.send
            Return ctrl.run_op(sent, 5UI)
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return ctrl.run_op(result, New Byte() {3, 4})
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return ctrl.run_op(pending, True)
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_stream_text
        Implements stream_text

        Shared Sub New()
            type_attribute.of(Of stub_stream_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly ctrl As New op_ctrl()

        Public Function send(ByVal s As IO.Stream, ByVal len As UInt32) As event_comb Implements stream_injector.send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of String)) As event_comb Implements text_pump.receive
            Return ctrl.run_op(result, "st")
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return ctrl.run_op(pending, True)
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_text
        Implements text

        Shared Sub New()
            type_attribute.of(Of stub_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly ctrl As New op_ctrl()

        Public Function send(ByVal s As String,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements text_injector.send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of String)) As event_comb Implements text_pump.receive
            Return ctrl.run_op(result, "tx")
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return ctrl.run_op(pending, True)
        End Function
    End Class

    Private Shared Function ready_getter(Of T)(ByVal v As T) As async_getter(Of T)
        Return New async_thread_safe_lazier(Of T)(Function(ByVal r As ref(Of T)) As event_comb
                                                      Return sync_async(Sub()
                                                                            r.set(v)
                                                                        End Sub)
                                                  End Function)
    End Function

    Private Shared Sub verify_staged(ByVal ctrl As op_ctrl,
                                     ByVal invoke As Func(Of event_comb),
                                     ByVal reset_sentinel As Action,
                                     ByVal assert_sentinel As Action,
                                     ByVal assert_committed As Action)
        ctrl.started = Nothing : ctrl.gate = Nothing : ctrl.done = Nothing : ctrl.fail_op = True : ctrl.wrap_nested = False
        reset_sentinel()
        assertion.is_false(async_sync(invoke()))
        assert_sentinel()

        ' Direct inner operation must be promptly cancelled on both cancel and timeout without opening gate.
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim s As New signal_event()
            Dim g As New signal_event()
            Dim d As New signal_event()
            ctrl.started = s : ctrl.gate = g : ctrl.done = d : ctrl.fail_op = False : ctrl.wrap_nested = False
            ctrl.inner_ec.clear()
            reset_sentinel()
            Dim ec As event_comb = invoke()
            Try
                assert_begin(ec)
                assertion.is_true(s.wait(seconds_to_milliseconds(5)))
                assertion.is_true(sleep_wait_until(Function() (+ctrl.inner_ec).pending(), 1, seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() (+ctrl.inner_ec).end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false((+ctrl.inner_ec).end_result())
                assertion.is_false(d.marked())
                assert_sentinel()
            Finally
                g.mark()
                If Not (+ctrl.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+ctrl.inner_ec).end(), 1, seconds_to_milliseconds(5))
                End If
            End Try
        Next

        ' Non-cancelling nested event_comb completing late must still not overwrite caller sentinels.
        Dim ns As New signal_event()
        Dim ng As New signal_event()
        Dim nd As New signal_event()
        ctrl.started = ns : ctrl.gate = ng : ctrl.done = nd : ctrl.fail_op = False : ctrl.wrap_nested = True
        reset_sentinel()
        Dim nec As event_comb = invoke()
        Try
            assert_begin(nec)
            assertion.is_true(ns.wait(seconds_to_milliseconds(5)))
            nec.cancel()
            assertion.is_true(sleep_wait_until(Function() nec.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(nec.end_result())
            assert_sentinel()
        Finally
            ng.mark()
            assertion.is_true(nd.wait(seconds_to_milliseconds(5)))
        End Try
        sleep(20)
        assert_sentinel()

        ctrl.started = Nothing : ctrl.gate = Nothing : ctrl.done = Nothing : ctrl.fail_op = False : ctrl.wrap_nested = False
        reset_sentinel()
        assertion.is_true(async_sync(invoke()))
        assert_committed()
    End Sub

    <attributes.test>
    Private Shared Sub all_six_async_getter_adapters_stage_output_refs()
        Dim sr As New ref(Of String)()
        Dim br As New ref(Of Boolean)()
        Dim ur As New ref(Of UInt32)()
        Dim byr As New ref(Of Byte())()
        Dim sentinel_bytes() As Byte = {9, 9}
        Dim buf(3) As Byte

        Dim dt As New stub_dev_T()
        Dim ag_dt As async_getter_dev_T(Of String) = async_getter_dev_T(Of String).[New](ready_getter(dt), Function(x As stub_dev_T) x)
        verify_staged(dt.ctrl, Function() ag_dt.receive(sr), Sub() sr.set("keep"), Sub() assertion.equal(+sr, "keep"), Sub() assertion.equal(+sr, "new"))
        verify_staged(dt.ctrl, Function() ag_dt.sense(br, 100), Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))

        Dim fl As New stub_flow()
        Dim ag_fl As async_getter_flow = async_getter_flow.[New](ready_getter(fl), Function(x As stub_flow) x)
        verify_staged(fl.ctrl, Function() ag_fl.send(buf, 0UI, 4UI, ur), Sub() ur.set(99UI), Sub() assertion.equal(+ur, 99UI), Sub() assertion.equal(+ur, 4UI))
        verify_staged(fl.ctrl, Function() ag_fl.receive(buf, 0UI, 4UI, ur), Sub() ur.set(99UI), Sub() assertion.equal(+ur, 99UI), Sub() assertion.equal(+ur, 3UI))
        verify_staged(fl.ctrl, Function() ag_fl.sense(br, 100), Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))

        Dim bl As New stub_block()
        Dim ag_bl As async_getter_block = async_getter_block.[New](ready_getter(bl), Function(x As stub_block) x)
        verify_staged(bl.ctrl, Function() ag_bl.receive(byr), Sub() byr.set(sentinel_bytes), Sub() assertion.reference_equal(+byr, sentinel_bytes), Sub() assertion.array_equal(+byr, New Byte() {1, 2}))
        verify_staged(bl.ctrl, Function() ag_bl.sense(br, 100), Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))

        Dim dg As New stub_datagram()
        Dim ag_dg As async_getter_datagram = async_getter_datagram.[New](ready_getter(dg), Function(x As stub_datagram) x)
        verify_staged(dg.ctrl, Function() ag_dg.send(buf, 0UI, 4UI, ur), Sub() ur.set(99UI), Sub() assertion.equal(+ur, 99UI), Sub() assertion.equal(+ur, 5UI))
        verify_staged(dg.ctrl, Function() ag_dg.receive(byr), Sub() byr.set(sentinel_bytes), Sub() assertion.reference_equal(+byr, sentinel_bytes), Sub() assertion.array_equal(+byr, New Byte() {3, 4}))
        verify_staged(dg.ctrl, Function() ag_dg.sense(br, 100), Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))

        Dim st As New stub_stream_text()
        Dim ag_st As async_getter_stream_text = async_getter_stream_text.[New](ready_getter(st), Function(x As stub_stream_text) x)
        verify_staged(st.ctrl, Function() ag_st.receive(sr), Sub() sr.set("keep"), Sub() assertion.equal(+sr, "keep"), Sub() assertion.equal(+sr, "st"))
        verify_staged(st.ctrl, Function() ag_st.sense(br, 100), Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))

        Dim tx As New stub_text()
        Dim ag_tx As async_getter_text = async_getter_text.[New](ready_getter(tx), Function(x As stub_text) x)
        verify_staged(tx.ctrl, Function() ag_tx.receive(sr), Sub() sr.set("keep"), Sub() assertion.equal(+sr, "keep"), Sub() assertion.equal(+sr, "tx"))
        verify_staged(tx.ctrl, Function() ag_tx.sense(br, 100), Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    <type_attribute()>
    Private NotInheritable Class blocking_async_getter(Of T)
        Implements async_getter(Of T)

        Shared Sub New()
            type_attribute.of(Of blocking_async_getter(Of T))().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Private ReadOnly wh As New ManualResetEvent(False)

        Public Function initialized_wait_handle() As WaitHandle Implements async_getter(Of T).initialized_wait_handle
            Return wh
        End Function

        Public Function alive() As ternary Implements async_getter(Of T).alive
            Return ternary.unknown
        End Function

        Public Function [get](ByRef r As T) As Boolean Implements async_getter(Of T).get
            Return False
        End Function

        Public Function [get](ByVal r As ref(Of T)) As event_comb Implements async_getter(Of T).get
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return False
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function
    End Class

    <attributes.test>
    Private Shared Sub do_and_convert_forward_cancel_and_timeout_to_dev_get_and_action()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' _do(d) cancels dev.get(p) when waiting for device initialization.
            Dim bg As New blocking_async_getter(Of stub_dev_T)()
            Dim ag_dt As async_getter_dev_T(Of String, stub_dev_T) =
                async_getter_dev_T(Of String, stub_dev_T).[New](bg)
            Dim ec_get As event_comb = ag_dt.send("hi")
            Try
                assert_begin(ec_get)
                assertion.is_true(bg.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+bg.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_get.cancellation_control.timeout(30)
                Else
                    ec_get.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec_get.end(), 1, 2000))
                assertion.is_false(ec_get.end_result())
                assertion.is_true(sleep_wait_until(Function() (+bg.inner_ec).end(), 1, 2000))
                assertion.is_false((+bg.inner_ec).end_result())
            Finally
                bg.gate.mark()
                If Not (+bg.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+bg.inner_ec).end(), 1, 2000)
                End If
            End Try

            ' _do(d) cancels inner d(+p) after device initialization.
            Dim dt As New stub_dev_T()
            Dim s As New signal_event()
            Dim g As New signal_event()
            dt.ctrl.started = s : dt.ctrl.gate = g
            Dim ag_ready As async_getter_dev_T(Of String) =
                async_getter_dev_T(Of String).[New](ready_getter(dt), Function(x As stub_dev_T) x)
            Dim ec_act As event_comb = ag_ready.send("hi")
            Try
                assert_begin(ec_act)
                assertion.is_true(s.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+dt.ctrl.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_act.cancellation_control.timeout(30)
                Else
                    ec_act.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec_act.end(), 1, 2000))
                assertion.is_false(ec_act.end_result())
                assertion.is_true(sleep_wait_until(Function() (+dt.ctrl.inner_ec).end(), 1, 2000))
                assertion.is_false((+dt.ctrl.inner_ec).end_result())
            Finally
                g.mark()
                If Not (+dt.ctrl.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+dt.ctrl.inner_ec).end(), 1, 2000)
                End If
            End Try

            ' convert(i, c) inner adapter_event_comb forwards cancel to i.get(p).
            Dim conv_bg As New blocking_async_getter(Of stub_dev_T)()
            Dim converted As async_getter_adapter(Of Object) =
                async_getter_adapter.[New](conv_bg, Function(ByVal x As stub_dev_T) As Object
                                                        Return x
                                                    End Function)
            Dim dev_field As Reflection.FieldInfo =
                GetType(async_getter_adapter(Of Object)).GetField("dev",
                                                                  Reflection.BindingFlags.Instance Or
                                                                  Reflection.BindingFlags.NonPublic)
            Dim lazier As Object = dev_field.GetValue(converted)
            Dim d_field As Reflection.FieldInfo =
                lazier.GetType().GetField("d", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            Dim factory As Func(Of ref(Of Object), event_comb) =
                DirectCast(d_field.GetValue(lazier), Func(Of ref(Of Object), event_comb))
            Dim conv_out As New ref(Of Object)()
            Dim conv_ec As event_comb = factory(conv_out)
            Try
                assert_begin(conv_ec)
                assertion.is_true(conv_bg.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+conv_bg.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    conv_ec.cancellation_control.timeout(30)
                Else
                    conv_ec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() conv_ec.end(), 1, 2000))
                assertion.is_false(conv_ec.end_result())
                assertion.is_true(sleep_wait_until(Function() (+conv_bg.inner_ec).end(), 1, 2000))
                assertion.is_false((+conv_bg.inner_ec).end_result())
                assertion.is_true(conv_out.empty())
            Finally
                conv_bg.gate.mark()
                If Not (+conv_bg.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+conv_bg.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
