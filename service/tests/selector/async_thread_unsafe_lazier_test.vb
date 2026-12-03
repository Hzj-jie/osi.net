
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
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

    <test>
    Private Shared Sub null_or_unwaitable_initializer_fails_without_deadlocking()
        Using assertion.timelimited_operation(0, 2000)
            Dim l_null As async_thread_unsafe_lazier(Of String) =
                async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                     Return Nothing
                                                 End Function)
            Dim r As New ref(Of String)()
            assertion.is_false(async_sync(l_null.get(r)))
            l_null.wait_until_initialized()
            assertion.equal(l_null.alive(), ternary.false)
            Dim v As String = Nothing
            assertion.is_false(l_null.get(v))

            Dim l_wait As async_thread_unsafe_lazier(Of String) =
                async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                     Return Nothing
                                                 End Function)
            l_wait.wait_until_initialized()
            assertion.equal(l_wait.alive(), ternary.false)
            assertion.is_false(async_sync(l_wait.get(r)))

            Dim ended As New event_comb(Function() As Boolean
                                            Return goto_end()
                                        End Function)
            assertion.is_true(async_sync(ended))
            Dim l_ended As async_thread_unsafe_lazier(Of String) =
                async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                     Return ended
                                                 End Function)
            assertion.is_false(async_sync(l_ended.get(r)))
            l_ended.wait_until_initialized()
            assertion.equal(l_ended.alive(), ternary.false)
        End Using
    End Sub

    <test>
    Private Shared Sub failed_and_unwaitable_initialization_preserves_caller_ref()
        Dim r As New ref(Of String)("keep")
        Dim l_fail As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                 Return event_comb.failed()
                                             End Function)
        assertion.is_false(async_sync(l_fail.get(r)))
        assertion.equal(+r, "keep")

        r.set("keep")
        Dim l_partial As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                 Return sync_async(Function() As Boolean
                                                                       p.set("partial")
                                                                       Return False
                                                                   End Function)
                                             End Function)
        assertion.is_false(async_sync(l_partial.get(r)))
        assertion.equal(+r, "keep")

        r.set("keep")
        Dim l_null As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                 Return Nothing
                                             End Function)
        assertion.is_false(async_sync(l_null.get(r)))
        assertion.equal(+r, "keep")

        Dim ended As New event_comb(Function() As Boolean
                                        Return goto_end()
                                    End Function)
        assertion.is_true(async_sync(ended))
        r.set("keep")
        Dim l_ended As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal p As ref(Of String)) As event_comb
                                                 Return ended
                                             End Function)
        assertion.is_false(async_sync(l_ended.get(r)))
        assertion.equal(+r, "keep")
    End Sub

    <test>
    Private Shared Sub timed_out_first_get_preserves_caller_ref_when_init_completes()
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim l As async_thread_unsafe_lazier(Of String) =
            async_thread_unsafe_lazier.[New](Function(ByVal r As ref(Of String)) As event_comb
                                                 Return New event_comb(Function() As Boolean
                                                                           started.mark()
                                                                           Return waitfor(gate) AndAlso
                                                                                  goto_next()
                                                                       End Function,
                                                                       Function() As Boolean
                                                                           r.set("initialized")
                                                                           Return goto_end()
                                                                       End Function)
                                             End Function)
        Dim r1 As New ref(Of String)("sentinel")
        Dim ec1 As event_comb = l.get(r1)
        assert_begin(ec1)
        assertion.is_true(started.wait(seconds_to_milliseconds(10)))
        ec1.cancellation_control.timeout(50)
        If assertion.is_true(sleep_wait_until(Function() ec1.end(), 1, seconds_to_milliseconds(10))) Then
            assertion.is_false(ec1.end_result())
        End If
        assertion.equal(+r1, "sentinel")

        gate.mark()
        l.wait_until_initialized()
        assertion.equal(l.alive(), ternary.true)
        assertion.equal(+r1, "sentinel")

        Dim r2 As New ref(Of String)()
        assertion.is_true(async_sync(l.get(r2)))
        assertion.equal(+r2, "initialized")
        assertion.equal(+r1, "sentinel")
    End Sub

    Private Sub New()
    End Sub
End Class
