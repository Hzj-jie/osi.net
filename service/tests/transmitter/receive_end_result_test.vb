
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class receive_end_result_test
    <type_attribute()>
    Private NotInheritable Class stub_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of stub_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Private ReadOnly payload() As Byte
        Private ReadOnly succeed As Boolean

        Public Sub New(ByVal payload() As Byte, ByVal succeed As Boolean)
            Me.payload = payload
            Me.succeed = succeed
        End Sub

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return New event_comb(Function() As Boolean
                                      eva(result, payload)
                                      Return succeed AndAlso goto_end()
                                  End Function)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  eva(pending, True)
                              End Sub)
        End Function
    End Class

    Private NotInheritable Class stub_text_pump
        Implements text_pump

        Private ReadOnly payload As String
        Private ReadOnly succeed As Boolean

        Public Sub New(ByVal payload As String, ByVal succeed As Boolean)
            Me.payload = payload
            Me.succeed = succeed
        End Sub

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return New event_comb(Function() As Boolean
                                      eva(r, payload)
                                      Return succeed AndAlso goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub block_dev_T_adapter_checks_underlying_end_result()
        Dim failing As New block_dev_T_adapter(Of Int32)(New stub_block(bytes_serializer.to_bytes(42), False))
        Dim o1 As New ref(Of Int32)(99)
        assertion.is_false(async_sync(failing.receive(o1)))
        assertion.equal(+o1, 99)

        Dim ok As New block_dev_T_adapter(Of Int32)(New stub_block(bytes_serializer.to_bytes(42), True))
        Dim o2 As New ref(Of Int32)()
        assertion.is_true(async_sync(ok.receive(o2)))
        assertion.equal(+o2, 42)
    End Sub

    <test>
    Private Shared Sub block_dev_T_adapter_roundtrips_zero_byte_payload_over_flow_block_adapter()
        Dim a As New mock_block()
        Dim b As mock_block = a.the_other_end()
        Dim sender As New block_dev_T_adapter(Of String)(New flow_block_adapter(New block_flow_adapter(a)))
        Dim receiver As New block_dev_T_adapter(Of String)(New flow_block_adapter(New block_flow_adapter(b)))

        assertion.is_true(async_sync(sender.send("")))
        Dim received As New ref(Of String)("stale")
        assertion.is_true(async_sync(receiver.receive(received)))
        assertion.equal(+received, "")

        Dim empty_str_stub As New block_dev_T_adapter(Of String)(New stub_block(Nothing, True))
        Dim stub_out As New ref(Of String)("stale")
        assertion.is_true(async_sync(empty_str_stub.receive(stub_out)))
        assertion.equal(+stub_out, "")

        Dim empty_int_stub As New block_dev_T_adapter(Of Int32)(New stub_block(Nothing, True))
        Dim int_out As New ref(Of Int32)(7)
        assertion.is_false(async_sync(empty_int_stub.receive(int_out)))
        assertion.equal(+int_out, 7)
    End Sub

    <test>
    Private Shared Sub block_piece_dev_adapter_roundtrips_blank_and_empty_piece_over_flow_block_adapter()
        Dim a As New mock_block()
        Dim b As mock_block = a.the_other_end()
        Dim sender As piece_dev = block_piece_dev_adapter.[New](New flow_block_adapter(New block_flow_adapter(a)))
        Dim receiver As piece_dev = block_piece_dev_adapter.[New](New flow_block_adapter(New block_flow_adapter(b)))

        assertion.is_true(async_sync(sender.send(piece.blank)))
        Dim p1 As New ref(Of piece)()
        assertion.is_true(async_sync(receiver.receive(p1)))
        If assertion.is_not_null(+p1) Then
            assertion.is_true((+p1).empty())
        End If

        assertion.is_true(async_sync(sender.send(New piece(New Byte() {}))))
        Dim p2 As New ref(Of piece)()
        assertion.is_true(async_sync(receiver.receive(p2)))
        If assertion.is_not_null(+p2) Then
            assertion.is_true((+p2).empty())
        End If

        assertion.is_true(async_sync(sender.send(New piece(New Byte() {1, 2, 3}))))
        Dim p3 As New ref(Of piece)()
        assertion.is_true(async_sync(receiver.receive(p3)))
        If assertion.is_not_null(+p3) Then
            assertion.array_equal((+p3).export(), New Byte() {1, 2, 3})
        End If

        Dim ok_stub As piece_dev = block_piece_dev_adapter.[New](New stub_block(Nothing, True))
        Dim p4 As New ref(Of piece)()
        assertion.is_true(async_sync(ok_stub.receive(p4)))
        If assertion.is_not_null(+p4) Then
            assertion.is_true((+p4).empty())
        End If

        Dim fail_stub As piece_dev = block_piece_dev_adapter.[New](New stub_block(Nothing, False))
        Dim p5 As New ref(Of piece)()
        assertion.is_false(async_sync(fail_stub.receive(p5)))
        assertion.is_null(+p5)
    End Sub

    <test>
    Private Shared Sub text_pump_receive_T_checks_underlying_end_result()
        Dim failing As text_pump = New stub_text_pump("42", False)
        Dim o1 As New ref(Of Int32)(99)
        assertion.is_false(async_sync(_pump.receive(Of Int32)(failing, o1)))
        assertion.equal(+o1, 99)

        Dim ok As text_pump = New stub_text_pump("42", True)
        Dim o2 As New ref(Of Int32)()
        assertion.is_true(async_sync(_pump.receive(Of Int32)(ok, o2)))
        assertion.equal(+o2, 42)
    End Sub

    Private NotInheritable Class stream_str_payload
        Public ReadOnly text As String
        Public ReadOnly should_succeed As Boolean

        Shared Sub New()
            string_serializer.register(Function(ByVal i As stream_str_payload, ByVal o As StringWriter) As Boolean
                                           If i Is Nothing OrElse Not i.should_succeed Then
                                               Return False
                                           End If
                                           o.Write(i.text)
                                           Return True
                                       End Function)
        End Sub

        Public Sub New(ByVal text As String, ByVal should_succeed As Boolean)
            Me.text = text
            Me.should_succeed = should_succeed
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_stream_text
        Implements stream_text

        Shared Sub New()
            type_attribute.of(Of stub_stream_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_calls As Int32
        Public last_stream As Stream
        Public last_text As String
        Public next_ec As Func(Of event_comb)

        Public Function send(ByVal s As Stream, ByVal len As UInt32) As event_comb Implements stream_injector.send
            send_calls += 1
            last_stream = s
            Dim buf(CInt(len) - 1) As Byte
            Dim n As Int32 = s.Read(buf, 0, CInt(len))
            last_text = default_encoding.GetString(buf, 0, n)
            Return next_ec()
        End Function

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub stream_text_dev_T_adapter_send_handles_serializer_failure_and_disposes_stream()
        Dim st As New stub_stream_text()
        st.next_ec = Function() As event_comb
                         Return event_comb.succeeded()
                     End Function
        Dim adapter As New stream_text_dev_T_adapter(Of stream_str_payload)(st)

        assertion.is_false(async_sync(adapter.send(New stream_str_payload("bad", False))))
        assertion.equal(st.send_calls, 0)

        st.next_ec = Function() As event_comb
                         Return Nothing
                     End Function
        assertion.is_false(async_sync(adapter.send(New stream_str_payload("null_ec", True))))
        assertion.equal(st.send_calls, 1)
        If assertion.is_not_null(st.last_stream) Then
            assertion.is_false(st.last_stream.CanRead())
            assertion.is_false(st.last_stream.CanWrite())
        End If

        Dim ended As event_comb = event_comb.succeeded()
        assertion.is_true(async_sync(ended))
        st.next_ec = Function() As event_comb
                         Return ended
                     End Function
        assertion.is_false(async_sync(adapter.send(New stream_str_payload("ended_ec", True))))
        assertion.equal(st.send_calls, 2)
        If assertion.is_not_null(st.last_stream) Then
            assertion.is_false(st.last_stream.CanRead())
            assertion.is_false(st.last_stream.CanWrite())
        End If

        st.next_ec = Function() As event_comb
                         Return event_comb.succeeded()
                     End Function
        assertion.is_true(async_sync(adapter.send(New stream_str_payload("ok_stream", True))))
        assertion.equal(st.send_calls, 3)
        assertion.equal(st.last_text, "ok_stream")
        If assertion.is_not_null(st.last_stream) Then
            assertion.is_false(st.last_stream.CanRead())
        End If
    End Sub

    Private NotInheritable Class text_str_payload
        Public ReadOnly text As String
        Public ReadOnly should_succeed As Boolean

        Shared Sub New()
            string_serializer.register(Function(ByVal i As text_str_payload, ByVal o As StringWriter) As Boolean
                                           If i Is Nothing OrElse Not i.should_succeed Then
                                               Return False
                                           End If
                                           o.Write(i.text)
                                           Return True
                                       End Function)
        End Sub

        Public Sub New(ByVal text As String, ByVal should_succeed As Boolean)
            Me.text = text
            Me.should_succeed = should_succeed
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_text
        Implements text

        Shared Sub New()
            type_attribute.of(Of stub_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_calls As Int32
        Public last_text As String

        Public Function send(ByVal s As String,
                             ByVal offset As UInt32,
                             ByVal len As UInt32) As event_comb Implements text_injector.send
            send_calls += 1
            last_text = s.Substring(CInt(offset), CInt(len))
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub text_dev_T_adapter_send_returns_false_on_serializer_failure()
        Dim t As New stub_text()
        Dim adapter As New text_dev_T_adapter(Of text_str_payload)(t)

        assertion.is_false(async_sync(adapter.send(New text_str_payload("bad", False))))
        assertion.equal(t.send_calls, 0)

        assertion.is_true(async_sync(adapter.send(New text_str_payload("ok_text", True))))
        assertion.equal(t.send_calls, 1)
        assertion.equal(t.last_text, "ok_text")
    End Sub

    Private NotInheritable Class block_bytes_payload
        Public ReadOnly data() As Byte
        Public ReadOnly should_succeed As Boolean

        Shared Sub New()
            bytes_serializer.fixed.register(
                Function(ByVal i As block_bytes_payload, ByVal o As MemoryStream) As Boolean
                    If i Is Nothing OrElse Not i.should_succeed Then
                        Return False
                    End If
                    o.Write(i.data, 0, i.data.Length())
                    Return True
                End Function,
                Function(ByVal i As MemoryStream, ByRef o As block_bytes_payload) As Boolean
                    Return False
                End Function)
        End Sub

        Public Sub New(ByVal data() As Byte, ByVal should_succeed As Boolean)
            Me.data = data
            Me.should_succeed = should_succeed
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class recording_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of recording_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_calls As Int32
        Public last_bytes() As Byte

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            send_calls += 1
            Dim copy_buf(CInt(count) - 1) As Byte
            System.Array.Copy(buff, CInt(offset), copy_buf, 0, CInt(count))
            last_bytes = copy_buf
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub block_dev_T_adapter_send_returns_false_on_serializer_failure()
        Dim b As New recording_block()
        Dim adapter As New block_dev_T_adapter(Of block_bytes_payload)(b)

        assertion.is_false(async_sync(adapter.send(New block_bytes_payload({1, 2}, False))))
        assertion.equal(b.send_calls, 0)

        assertion.is_true(async_sync(adapter.send(New block_bytes_payload({3, 4, 5}, True))))
        assertion.equal(b.send_calls, 1)
        assertion.array_equal(b.last_bytes, New Byte() {3, 4, 5})
    End Sub

    Private NotInheritable Class controllable_receivers
        Implements T_receiver(Of Int32), block_receiver, flow_receiver, text_receiver

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public fail_receive As Boolean

        Private Function run_receive(Of RT)(ByVal r As ref(Of RT), ByVal v As RT) As event_comb
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim f As Boolean = fail_receive
            Dim nested As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      nested = New event_comb(Function() As Boolean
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
                                      Return waitfor(nested) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return nested.end_result() AndAlso goto_end()
                                  End Function)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  eva(pending, True)
                              End Sub)
        End Function

        Public Function receive_int(ByVal o As ref(Of Int32)) As event_comb Implements T_pump(Of Int32).receive
            Return run_receive(o, 42)
        End Function

        Public Function receive_block(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return run_receive(result, New Byte() {7, 8})
        End Function

        Public Function receive_flow(ByVal buff() As Byte,
                                     ByVal offset As UInt32,
                                     ByVal count As UInt32,
                                     ByVal result As ref(Of UInt32)) As event_comb Implements flow_pump.receive
            Return run_receive(result, 3UI)
        End Function

        Public Function receive_text(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return run_receive(r, "hello")
        End Function
    End Class

    <test>
    Private Shared Sub wait_and_receive_helpers_stage_output_refs_on_failure_and_cancel()
        Dim ctrl As New controllable_receivers()
        Dim check As Action(Of Func(Of event_comb), Action, Action, Action) =
            Sub(ByVal invoke As Func(Of event_comb),
                ByVal reset_sentinel As Action,
                ByVal assert_sentinel As Action,
                ByVal assert_committed As Action)
                ctrl.started = Nothing
                ctrl.gate = Nothing
                ctrl.done = Nothing
                ctrl.fail_receive = True
                reset_sentinel()
                assertion.is_false(async_sync(invoke()))
                assert_sentinel()

                Dim s As New signal_event()
                Dim g As New signal_event()
                Dim d As New signal_event()
                ctrl.started = s
                ctrl.gate = g
                ctrl.done = d
                ctrl.fail_receive = False
                reset_sentinel()
                Dim ec As event_comb = invoke()
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(seconds_to_milliseconds(5)))
                    ec.cancel()
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                    assertion.is_false(ec.end_result())
                    assert_sentinel()
                Finally
                    g.mark()
                    assertion.is_true(d.wait(seconds_to_milliseconds(5)))
                End Try
                sleep(20)
                assert_sentinel()

                ctrl.started = Nothing
                ctrl.gate = Nothing
                ctrl.done = Nothing
                ctrl.fail_receive = False
                reset_sentinel()
                assertion.is_true(async_sync(invoke()))
                assert_committed()
            End Sub

        Dim ir As New ref(Of Int32)()
        check(Function() _dev_T.wait_and_receive(Of Int32, controllable_receivers)(ctrl, 1000, ir),
              Sub() ir.set(99),
              Sub() assertion.equal(+ir, 99),
              Sub() assertion.equal(+ir, 42))

        Dim sentinel_bytes() As Byte = {1, 2}
        Dim br As New ref(Of Byte())()
        check(Function() _block.wait_and_receive(ctrl, 1000, br),
              Sub() br.set(sentinel_bytes),
              Sub() assertion.reference_equal(+br, sentinel_bytes),
              Sub() assertion.array_equal(+br, New Byte() {7, 8}))

        Dim buf(3) As Byte
        Dim fr As New ref(Of UInt32)()
        check(Function() _flow.wait_and_receive(ctrl, 1000, buf, 0UI, 4UI, fr),
              Sub() fr.set(88UI),
              Sub() assertion.equal(+fr, 88UI),
              Sub() assertion.equal(+fr, 3UI))

        Dim tr As New ref(Of String)()
        check(Function() _text.wait_and_receive(ctrl, 1000, tr),
              Sub() tr.set("keep"),
              Sub() assertion.equal(+tr, "keep"),
              Sub() assertion.equal(+tr, "hello"))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class sensor_sense_cancel_test
    Private NotInheritable Class blocking_sensor
        Implements sensor

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(pending, True)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function
    End Class

    <test>
    Private Shared Sub sense_extension_forwards_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim s As New blocking_sensor()
            Dim ec As event_comb = _sensor.sense(s, 60000)
            Try
                assert_begin(ec)
                assertion.is_true(s.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+s.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() (+s.inner_ec).end(), 1, 2000))
                assertion.is_false((+s.inner_ec).end_result())
            Finally
                s.gate.mark()
                If Not (+s.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+s.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim s_inf As New blocking_sensor()
            Dim ec_inf As event_comb = _sensor.sense(s_inf)
            Try
                assert_begin(ec_inf)
                assertion.is_true(s_inf.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+s_inf.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_inf.cancellation_control.timeout(30)
                Else
                    ec_inf.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec_inf.end(), 1, 2000))
                assertion.is_false(ec_inf.end_result())
                assertion.is_true(sleep_wait_until(Function() (+s_inf.inner_ec).end(), 1, 2000))
                assertion.is_false((+s_inf.inner_ec).end_result())
            Finally
                s_inf.gate.mark()
                If Not (+s_inf.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+s_inf.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class wait_and_receive_cancel_test
    Private NotInheritable Class blocking_receivers
        Implements T_receiver(Of Int32), block_receiver, flow_receiver, text_receiver

        Private ReadOnly block_in_receive As Boolean
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Sub New(ByVal block_in_receive As Boolean)
            Me.block_in_receive = block_in_receive
        End Sub

        Private Function make_block(Of RT)(ByVal r As ref(Of RT), ByVal v As RT) As event_comb
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(r, v)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            If block_in_receive Then
                Return sync_async(Sub() eva(pending, True))
            End If
            Return make_block(pending, True)
        End Function

        Public Function receive_int(ByVal o As ref(Of Int32)) As event_comb Implements T_pump(Of Int32).receive
            Return make_block(o, 42)
        End Function

        Public Function receive_block(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return make_block(result, New Byte() {7, 8})
        End Function

        Public Function receive_flow(ByVal buff() As Byte,
                                     ByVal offset As UInt32,
                                     ByVal count As UInt32,
                                     ByVal result As ref(Of UInt32)) As event_comb Implements flow_pump.receive
            Return make_block(result, 3UI)
        End Function

        Public Function receive_text(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return make_block(r, "hello")
        End Function
    End Class

    Private Shared Sub verify_cancel(ByVal block_in_receive As Boolean,
                                     ByVal use_timeout As Boolean,
                                     ByVal invoke As Func(Of blocking_receivers, event_comb),
                                     ByVal assert_sentinel As Action)
        Dim recv As New blocking_receivers(block_in_receive)
        Dim ec As event_comb = invoke(recv)
        Try
            assert_begin(ec)
            assertion.is_true(recv.started.wait(2000))
            assertion.is_true(sleep_wait_until(Function() (+recv.inner_ec).pending(), 1, 2000))
            If use_timeout Then
                ec.cancellation_control.timeout(30)
            Else
                ec.cancel()
            End If
            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
            assertion.is_false(ec.end_result())
            assertion.is_true(sleep_wait_until(Function() (+recv.inner_ec).end(), 1, 2000))
            assertion.is_false((+recv.inner_ec).end_result())
            assert_sentinel()
        Finally
            recv.gate.mark()
            If Not (+recv.inner_ec) Is Nothing Then
                sleep_wait_until(Function() (+recv.inner_ec).end(), 1, 2000)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub all_wait_and_receive_helpers_forward_cancel_and_timeout_in_sense_and_receive()
        For Each block_in_receive As Boolean In New Boolean() {False, True}
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim ir As New ref(Of Int32)(99)
                verify_cancel(block_in_receive,
                              use_timeout,
                              Function(ByVal r As blocking_receivers) As event_comb
                                  Return _dev_T.wait_and_receive(Of Int32, blocking_receivers)(r, 60000, ir)
                              End Function,
                              Sub() assertion.equal(+ir, 99))

                Dim sentinel_bytes() As Byte = {1, 2}
                Dim br As New ref(Of Byte())(sentinel_bytes)
                verify_cancel(block_in_receive,
                              use_timeout,
                              Function(ByVal r As blocking_receivers) As event_comb
                                  Return _block.wait_and_receive(r, 60000, br)
                              End Function,
                              Sub() assertion.reference_equal(+br, sentinel_bytes))

                Dim buf(3) As Byte
                Dim fr As New ref(Of UInt32)(88UI)
                verify_cancel(block_in_receive,
                              use_timeout,
                              Function(ByVal r As blocking_receivers) As event_comb
                                  Return _flow.wait_and_receive(r, 60000, buf, 0UI, 4UI, fr)
                              End Function,
                              Sub() assertion.equal(+fr, 88UI))

                Dim tr As New ref(Of String)("keep")
                verify_cancel(block_in_receive,
                              use_timeout,
                              Function(ByVal r As blocking_receivers) As event_comb
                                  Return _text.wait_and_receive(r, 60000, tr)
                              End Function,
                              Sub() assertion.equal(+tr, "keep"))
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class block_dev_T_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of blocking_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(result, bytes_serializer.to_bytes(42))
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim b_send As New blocking_block()
            Dim ec_send As event_comb = (New block_dev_T_adapter(Of Int32)(b_send)).send(42)
            Try
                assert_begin(ec_send)
                assertion.is_true(b_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+b_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+b_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+b_send.inner_ec).end_result())
                End If
            Finally
                b_send.gate.mark()
                If Not (+b_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+b_send.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim b_recv As New blocking_block()
            Dim out_val As New ref(Of Int32)(99)
            Dim ec_recv As event_comb = (New block_dev_T_adapter(Of Int32)(b_recv)).receive(out_val)
            Try
                assert_begin(ec_recv)
                assertion.is_true(b_recv.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+b_recv.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_recv.cancellation_control.timeout(30)
                Else
                    ec_recv.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_recv.end(), 1, 2000)) Then
                    assertion.is_false(ec_recv.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+b_recv.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+b_recv.inner_ec).end_result())
                End If
                assertion.equal(+out_val, 99)
            Finally
                b_recv.gate.mark()
                If Not (+b_recv.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+b_recv.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class block_piece_dev_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of blocking_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(result, New Byte() {1, 2, 3})
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim b_send As New blocking_block()
            Dim ec_send As event_comb = block_piece_dev_adapter.[New](b_send).send(New piece(New Byte() {1, 2, 3}))
            Try
                assert_begin(ec_send)
                assertion.is_true(b_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+b_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+b_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+b_send.inner_ec).end_result())
                End If
            Finally
                b_send.gate.mark()
                If Not (+b_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+b_send.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim b_recv As New blocking_block()
            Dim sentinel As New piece(New Byte() {9, 9})
            Dim out_piece As New ref(Of piece)(sentinel)
            Dim ec_recv As event_comb = block_piece_dev_adapter.[New](b_recv).receive(out_piece)
            Try
                assert_begin(ec_recv)
                assertion.is_true(b_recv.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+b_recv.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_recv.cancellation_control.timeout(30)
                Else
                    ec_recv.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_recv.end(), 1, 2000)) Then
                    assertion.is_false(ec_recv.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+b_recv.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+b_recv.inner_ec).end_result())
                End If
                assertion.reference_equal(+out_piece, sentinel)
            Finally
                b_recv.gate.mark()
                If Not (+b_recv.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+b_recv.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class flow_block_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class scripted_flow
        Implements flow

        Shared Sub New()
            type_attribute.of(Of scripted_flow)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Private ReadOnly header_bytes() As Byte
        Private recv_calls As Int32
        Public ReadOnly captured As New MemoryStream()
        Public ReadOnly record_send As Boolean
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Sub New(Optional ByVal header_bytes() As Byte = Nothing,
                       Optional ByVal record_send As Boolean = False)
            Me.header_bytes = header_bytes
            Me.record_send = record_send
        End Sub

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow_injector.send
            If record_send Then
                Return sync_async(Sub()
                                      captured.Write(buff, CInt(offset), CInt(count))
                                      eva(sent, count)
                                  End Sub)
            End If
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(sent, count)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal buff() As Byte,
                                ByVal offset As UInt32,
                                ByVal count As UInt32,
                                ByVal result As ref(Of UInt32)) As event_comb Implements flow_pump.receive
            recv_calls += 1
            If Not header_bytes Is Nothing AndAlso recv_calls = 1 Then
                Return sync_async(Sub()
                                      System.Array.Copy(header_bytes, 0, buff, CInt(offset), CInt(count))
                                      eva(result, count)
                                  End Sub)
            End If
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(result, count)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub receive_header_body_and_send_forward_cancel_and_timeout_and_preserve_sentinel()
        Dim rec As New scripted_flow(record_send:=True)
        assertion.is_true(async_sync(flow_block_adapter.[New](rec).send(New Byte() {1, 2, 3, 4}, 0UI, 4UI)))
        Dim wire() As Byte = rec.captured.ToArray()
        Dim sentinel() As Byte = {9, 9}

        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' Receive cancelled during header step.
            Dim f_head As New scripted_flow()
            Dim res_head As New ref(Of Byte())(sentinel)
            Dim ec_head As event_comb = flow_block_adapter.[New](f_head).receive(res_head)
            Try
                assert_begin(ec_head)
                assertion.is_true(f_head.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+f_head.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_head.cancellation_control.timeout(30)
                Else
                    ec_head.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_head.end(), 1, 2000)) Then
                    assertion.is_false(ec_head.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+f_head.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+f_head.inner_ec).end_result())
                End If
                assertion.reference_equal(+res_head, sentinel)
            Finally
                f_head.gate.mark()
                If Not (+f_head.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+f_head.inner_ec).end(), 1, 2000)
                End If
            End Try

            ' Receive cancelled during body step.
            Dim f_body As New scripted_flow(header_bytes:=wire)
            Dim res_body As New ref(Of Byte())(sentinel)
            Dim ec_body As event_comb = flow_block_adapter.[New](f_body).receive(res_body)
            Try
                assert_begin(ec_body)
                assertion.is_true(f_body.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+f_body.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_body.cancellation_control.timeout(30)
                Else
                    ec_body.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_body.end(), 1, 2000)) Then
                    assertion.is_false(ec_body.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+f_body.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+f_body.inner_ec).end_result())
                End If
                assertion.reference_equal(+res_body, sentinel)
            Finally
                f_body.gate.mark()
                If Not (+f_body.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+f_body.inner_ec).end(), 1, 2000)
                End If
            End Try

            ' Send cancelled.
            Dim f_send As New scripted_flow()
            Dim ec_send As event_comb = flow_block_adapter.[New](f_send).send(New Byte() {1, 2, 3, 4}, 0UI, 4UI)
            Try
                assert_begin(ec_send)
                assertion.is_true(f_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+f_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+f_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+f_send.inner_ec).end_result())
                End If
            Finally
                f_send.gate.mark()
                If Not (+f_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+f_send.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class flow_piece_dev_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_flow
        Implements flow

        Shared Sub New()
            type_attribute.of(Of blocking_flow)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow_injector.send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(sent, count)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal buff() As Byte,
                                ByVal offset As UInt32,
                                ByVal count As UInt32,
                                ByVal result As ref(Of UInt32)) As event_comb Implements flow_pump.receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(result, 1UI)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim f_send As New blocking_flow()
            Dim ec_send As event_comb = flow_piece_dev_adapter.[New](f_send, 16UI).send(New piece(New Byte() {1, 2, 3}))
            Try
                assert_begin(ec_send)
                assertion.is_true(f_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+f_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+f_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+f_send.inner_ec).end_result())
                End If
            Finally
                f_send.gate.mark()
                If Not (+f_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+f_send.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim f_recv As New blocking_flow()
            Dim sentinel As New piece(New Byte() {9, 9})
            Dim out_piece As New ref(Of piece)(sentinel)
            Dim ec_recv As event_comb = flow_piece_dev_adapter.[New](f_recv, 16UI).receive(out_piece)
            Try
                assert_begin(ec_recv)
                assertion.is_true(f_recv.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+f_recv.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_recv.cancellation_control.timeout(30)
                Else
                    ec_recv.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_recv.end(), 1, 2000)) Then
                    assertion.is_false(ec_recv.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+f_recv.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+f_recv.inner_ec).end_result())
                End If
                assertion.reference_equal(+out_piece, sentinel)
            Finally
                f_recv.gate.mark()
                If Not (+f_recv.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+f_recv.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class piece_dev_block_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_piece_dev
        Implements piece_dev

        Shared Sub New()
            type_attribute.of(Of blocking_piece_dev)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal i As piece) As event_comb Implements T_injector(Of piece).send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal o As ref(Of piece)) As event_comb Implements T_pump(Of piece).receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(o, New piece(New Byte() {7, 8}))
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim p_send As New blocking_piece_dev()
            Dim ec_send As event_comb = piece_dev_block_adapter.[New](p_send).send(New Byte() {1, 2, 3}, 0UI, 3UI)
            Try
                assert_begin(ec_send)
                assertion.is_true(p_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+p_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+p_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+p_send.inner_ec).end_result())
                End If
            Finally
                p_send.gate.mark()
                If Not (+p_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+p_send.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim p_recv As New blocking_piece_dev()
            Dim sentinel() As Byte = {9, 9}
            Dim res As New ref(Of Byte())(sentinel)
            Dim ec_recv As event_comb = piece_dev_block_adapter.[New](p_recv).receive(res)
            Try
                assert_begin(ec_recv)
                assertion.is_true(p_recv.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+p_recv.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_recv.cancellation_control.timeout(30)
                Else
                    ec_recv.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_recv.end(), 1, 2000)) Then
                    assertion.is_false(ec_recv.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+p_recv.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+p_recv.inner_ec).end_result())
                End If
                assertion.reference_equal(+res, sentinel)
            Finally
                p_recv.gate.mark()
                If Not (+p_recv.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+p_recv.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class stream_text_dev_T_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_stream_text
        Implements stream_text

        Shared Sub New()
            type_attribute.of(Of blocking_stream_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly throw_on_send As Boolean
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public last_stream As Stream

        Public Sub New(Optional ByVal throw_on_send As Boolean = False)
            Me.throw_on_send = throw_on_send
        End Sub

        Public Function send(ByVal s As Stream, ByVal len As UInt32) As event_comb Implements stream_injector.send
            last_stream = s
            If throw_on_send Then
                Throw New InvalidOperationException("injected_stream_text_send_error")
            End If
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_forwards_cancel_and_timeout_and_disposes_stream_on_cancel_and_throw()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim st As New blocking_stream_text()
            Dim ec As event_comb = (New stream_text_dev_T_adapter(Of String)(st)).send("payload")
            Try
                assert_begin(ec)
                assertion.is_true(st.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+st.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+st.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+st.inner_ec).end_result())
                End If
                If assertion.is_not_null(st.last_stream) Then
                    assertion.is_false(st.last_stream.CanRead())
                    assertion.is_false(st.last_stream.CanWrite())
                End If
            Finally
                st.gate.mark()
                If Not (+st.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+st.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next

        Dim throwing As New blocking_stream_text(throw_on_send:=True)
        Dim throw_ec As event_comb = (New stream_text_dev_T_adapter(Of String)(throwing)).send("boom")
        assert_begin(throw_ec)
        If assertion.is_true(sleep_wait_until(Function() throw_ec.end(), 1, 2000)) Then
            assertion.is_false(throw_ec.end_result())
        End If
        If assertion.is_not_null(throwing.last_stream) Then
            assertion.is_false(throwing.last_stream.CanRead())
            assertion.is_false(throwing.last_stream.CanWrite())
        End If
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class text_dev_T_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_text
        Implements text

        Shared Sub New()
            type_attribute.of(Of blocking_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal s As String,
                             ByVal offset As UInt32,
                             ByVal len As UInt32) As event_comb Implements text_injector.send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_forwards_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim t As New blocking_text()
            Dim ec As event_comb = (New text_dev_T_adapter(Of String)(t)).send("payload")
            Try
                assert_begin(ec)
                assertion.is_true(t.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+t.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+t.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+t.inner_ec).end_result())
                End If
            Finally
                t.gate.mark()
                If Not (+t.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+t.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class text_pump_receive_cancel_test
    Private NotInheritable Class blocking_text_pump
        Implements text_pump

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(r, "42")
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function
    End Class

    <test>
    Private Shared Sub receive_T_forwards_cancel_and_timeout_and_preserves_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim tp As New blocking_text_pump()
            Dim out_val As New ref(Of Int32)(99)
            Dim ec As event_comb = _pump.receive(Of Int32)(tp, out_val)
            Try
                assert_begin(ec)
                assertion.is_true(tp.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+tp.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+tp.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+tp.inner_ec).end_result())
                End If
                assertion.equal(+out_val, 99)
            Finally
                tp.gate.mark()
                If Not (+tp.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+tp.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
