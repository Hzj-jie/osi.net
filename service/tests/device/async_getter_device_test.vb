
Imports System.Threading
Imports osi.root.connector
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

    Public Overrides Function run() As Boolean
        Return eventually_closed() AndAlso
               valid_before_initialized() AndAlso
               concurrent_adapter_convert_runs_once()
    End Function
End Class
