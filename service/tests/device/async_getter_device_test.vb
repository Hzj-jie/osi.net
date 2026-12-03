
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
