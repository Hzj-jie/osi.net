
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.selector

<test>
Public NotInheritable Class async_thread_unsafe_lazier_test
    <test>
    Private Shared Sub get_and_wait_while_initializing_invoke_initializer_once()
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim init_calls As New atomic_int()
        Dim l As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal r As ref(Of String)) As event_comb
                                                 Return New event_comb(Function() As Boolean
                                                                           init_calls.increment()
                                                                           started.mark()
                                                                           Return waitfor(gate) AndAlso
                                                                                  goto_next()
                                                                       End Function,
                                                                       Function() As Boolean
                                                                           assert(Not r Is Nothing)
                                                                           r.set("initialized")
                                                                           Return goto_end()
                                                                       End Function)
                                             End Function)

        Dim v As String = Nothing
        assertion.is_false(l.get(v))
        assertion.is_true(started.wait(seconds_to_milliseconds(10)))
        assertion.equal(+init_calls, 1)

        ' Calling get(ByRef), initialized_wait_handle(), and get(ref) while initialization is in flight
        ' must not launch a second initialize call.
        assertion.is_false(l.get(v))
        Dim wh As Threading.WaitHandle = l.initialized_wait_handle()
        assertion.is_not_null(wh)
        Dim async_r As New ref(Of String)()
        Dim ec As event_comb = l.get(async_r)
        assert_begin(ec)

        gate.mark()
        l.wait_until_initialized()
        If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(10))) Then
            assertion.is_true(ec.end_result())
            assertion.equal(+async_r, "initialized")
        End If

        assertion.is_true(l.get(v))
        assertion.equal(v, "initialized")
        assertion.equal(+init_calls, 1)
    End Sub

    <test>
    Private Shared Sub failed_initialization_runs_once_and_propagates_failure()
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim init_calls As New atomic_int()
        Dim l As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal r As ref(Of String)) As event_comb
                                                 Return New event_comb(Function() As Boolean
                                                                           init_calls.increment()
                                                                           started.mark()
                                                                           Return waitfor(gate) AndAlso
                                                                                  goto_next()
                                                                       End Function,
                                                                       Function() As Boolean
                                                                           Return False
                                                                       End Function)
                                             End Function)

        Dim v As String = Nothing
        assertion.is_false(l.get(v))
        assertion.is_true(started.wait(seconds_to_milliseconds(10)))
        assertion.equal(+init_calls, 1)

        Dim async_r As New ref(Of String)()
        Dim ec As event_comb = l.get(async_r)
        assert_begin(ec)

        gate.mark()
        l.wait_until_initialized()
        If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(10))) Then
            assertion.is_false(ec.end_result())
        End If
        assertion.is_false(l.get(v))
        assertion.is_false(async_sync(l.get(async_r)))
        assertion.equal(+init_calls, 1)
    End Sub

    Private Sub New()
    End Sub
End Class
