
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.selector

Public Class async_thread_safe_lazier_test
    Inherits rinne_case_wrapper

    Private Const procedure_count As Int16 = 32

    Public Sub New()
        MyBase.New(multi_procedure(New async_thread_safe_lazier_case(), procedure_count), 65536)
    End Sub

    Public Overrides Function reserved_processors() As Int16
        Return procedure_count
    End Function

    Private Class async_thread_safe_lazier_case
        Inherits event_comb_case

        Private l As async_thread_safe_lazier(Of String)
        Private lock As slimlock.monitorlock
        Private f As String

        Public Overrides Function prepare() As Boolean
            l = New async_thread_safe_lazier(Of String)(Function(r As ref(Of String)) As event_comb
                                                            Return sync_async(Sub()
                                                                                  eva(r, guid_str())
                                                                              End Sub)
                                                        End Function)
            f = Nothing
            Return MyBase.prepare()
        End Function

        Public Overrides Function create() As event_comb
            assert(Not l Is Nothing)
            Dim s As ref(Of String) = Nothing
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      s = New ref(Of String)()
                                      ec = l.get(s)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      assertion.is_true(ec.end_result())
                                      assertion.is_not_null(+s)
                                      lock.locked(Sub()
                                                      If f Is Nothing Then
                                                          f = +s
                                                      End If
                                                  End Sub)
                                      assertion.equal(+s, f)
                                      Return goto_end()
                                  End Function)
        End Function
    End Class
End Class

<test>
Public NotInheritable Class async_thread_safe_lazier_behavior_test
    Private NotInheritable Class custom_prepare_lazier
        Inherits async_thread_safe_lazier(Of String)

        Public Sub New()
            MyBase.New(Function(ByVal r As ref(Of String)) As event_comb
                           Return sync_async(Sub()
                                                 eva(r, "from-d")
                                             End Sub)
                       End Function)
        End Sub

        Protected Overrides Function prepare(ByVal r As ref(Of String)) As event_comb
            Return sync_async(Sub()
                                  eva(r, "from-prepare")
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub failed_initialization_fails_concurrent_and_subsequent_gets()
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim l As New async_thread_safe_lazier(Of String)(
            Function(ByVal r As ref(Of String)) As event_comb
                Return New event_comb(Function() As Boolean
                                          started.mark()
                                          Return waitfor(gate) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return False
                                      End Function)
            End Function)
        Dim r1 As New ref(Of String)()
        Dim r2 As New ref(Of String)()
        Dim ec1 As event_comb = l.get(r1)
        Dim ec2 As event_comb = l.get(r2)
        assert_begin(ec1)
        assertion.is_true(started.wait(seconds_to_milliseconds(10)))
        assert_begin(ec2)
        assertion.is_true(sleep_wait_until(Function() ec2.pending(), 1, seconds_to_milliseconds(10)))
        gate.mark()
        If assertion.is_true(sleep_wait_until(Function() ec1.end() AndAlso ec2.end(),
                                              1,
                                              seconds_to_milliseconds(10))) Then
            assertion.is_false(ec1.end_result())
            assertion.is_false(ec2.end_result())
        End If
        assertion.is_true(r1.empty())
        assertion.is_true(r2.empty())
        assertion.equal(l.alive(), ternary.false)

        Dim r3 As New ref(Of String)()
        assertion.is_false(async_sync(l.get(r3)))
        assertion.is_true(r3.empty())
    End Sub

    <test>
    Private Shared Sub get_calls_overridden_prepare()
        Dim l As New custom_prepare_lazier()
        Dim r As New ref(Of String)()
        assertion.is_true(async_sync(l.get(r)))
        assertion.equal(+r, "from-prepare")
    End Sub

    Private NotInheritable Class payload
        Public a As Int32
        Public b As Int32
        Public c As Int32

        Public Sub New(ByVal base_value As Int32)
            a = base_value
            b = base_value + 1
            c = base_value + 2
        End Sub
    End Class

    <test>
    Private Shared Sub concurrent_fast_path_publication_observes_initialized_payload()
        For iter As Int32 = 1 To 200
            Dim expected As Int32 = iter
            Dim l As New async_thread_safe_lazier(Of payload)(
                Function(ByVal r As ref(Of payload)) As event_comb
                    Return sync_async(Sub()
                                          eva(r, New payload(expected))
                                      End Sub)
                End Function)
            Dim go As New ManualResetEvent(False)
            Dim threads(3) As Thread
            For t As Int32 = 0 To threads.Length - 1
                threads(t) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            Dim p As payload = Nothing
                                            While Not l.get(p)
                                                sleep(0)
                                            End While
                                            assertion.is_not_null(p)
                                            assertion.equal(p.a, expected)
                                            assertion.equal(p.b, expected + 1)
                                            assertion.equal(p.c, expected + 2)
                                        End Sub)
                threads(t).Start()
            Next
            assert(go.Set())
            For t As Int32 = 0 To threads.Length - 1
                threads(t).Join()
            Next
            go.Close()
        Next
    End Sub

    <test>
    Private Shared Sub repeated_get_while_initializing_starts_single_initialization()
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim init_calls As New atomic_int()
        Dim l As New async_thread_safe_lazier(Of String)(
            Function(ByVal r As ref(Of String)) As event_comb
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
        For i As Int32 = 0 To 1999
            assertion.is_false(l.get(v))
            assertion.is_not_null(l.initialized_wait_handle())
        Next
        assertion.equal(+init_calls, 1)
        gate.mark()
        l.wait_until_initialized()
        assertion.is_true(l.get(v))
        assertion.equal(v, "initialized")
        assertion.equal(+init_calls, 1)
    End Sub

    <test>
    Private Shared Sub null_or_unwaitable_initializer_fails_without_deadlocking()
        Using assertion.timelimited_operation(0, 2000)
            Dim l_null As New async_thread_safe_lazier(Of String)(
                Function(ByVal p As ref(Of String)) As event_comb
                    Return Nothing
                End Function)
            Dim r As New ref(Of String)()
            assertion.is_false(async_sync(l_null.get(r)))
            l_null.wait_until_initialized()
            assertion.equal(l_null.alive(), ternary.false)
            Dim v As String = Nothing
            assertion.is_false(l_null.get(v))

            Dim l_wait As New async_thread_safe_lazier(Of String)(
                Function(ByVal p As ref(Of String)) As event_comb
                    Return Nothing
                End Function)
            l_wait.wait_until_initialized()
            assertion.equal(l_wait.alive(), ternary.false)
            assertion.is_false(async_sync(l_wait.get(r)))

            Dim ended As New event_comb(Function() As Boolean
                                            Return goto_end()
                                        End Function)
            assertion.is_true(async_sync(ended))
            Dim l_ended As New async_thread_safe_lazier(Of String)(
                Function(ByVal p As ref(Of String)) As event_comb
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
        Dim l_fail As New async_thread_safe_lazier(Of String)(
            Function(ByVal p As ref(Of String)) As event_comb
                Return event_comb.failed()
            End Function)
        assertion.is_false(async_sync(l_fail.get(r)))
        assertion.equal(+r, "keep")

        r.set("keep")
        Dim l_partial As New async_thread_safe_lazier(Of String)(
            Function(ByVal p As ref(Of String)) As event_comb
                Return sync_async(Function() As Boolean
                                      eva(p, "partial")
                                      Return False
                                  End Function)
            End Function)
        assertion.is_false(async_sync(l_partial.get(r)))
        assertion.equal(+r, "keep")

        r.set("keep")
        Dim l_null As New async_thread_safe_lazier(Of String)(
            Function(ByVal p As ref(Of String)) As event_comb
                Return Nothing
            End Function)
        assertion.is_false(async_sync(l_null.get(r)))
        assertion.equal(+r, "keep")

        Dim ended As New event_comb(Function() As Boolean
                                        Return goto_end()
                                    End Function)
        assertion.is_true(async_sync(ended))
        r.set("keep")
        Dim l_ended As New async_thread_safe_lazier(Of String)(
            Function(ByVal p As ref(Of String)) As event_comb
                Return ended
            End Function)
        assertion.is_false(async_sync(l_ended.get(r)))
        assertion.equal(+r, "keep")
    End Sub

    <test>
    Private Shared Sub timed_out_first_get_preserves_caller_ref_when_init_completes()
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim l As New async_thread_safe_lazier(Of String)(
            Function(ByVal r As ref(Of String)) As event_comb
                Return New event_comb(Function() As Boolean
                                          started.mark()
                                          Return waitfor(gate) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          eva(r, "initialized")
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

<test>
Public NotInheritable Class async_thread_safe_lazier_throw_test
    <test>
    Private Shared Sub throwing_initializer_marks_failed_and_wakes_waiters()
        Using assertion.timelimited_operation(0, 5000)
            Using entered As New ManualResetEvent(False),
                  release As New ManualResetEvent(False)
                Dim calls As New atomic_int()
                Dim l As New async_thread_safe_lazier(Of String)(
                    Function(ByVal p As ref(Of String)) As event_comb
                        calls.increment()
                        entered.Set()
                        release.WaitOne(2000)
                        Throw New InvalidOperationException("injected_ts_lazier_error")
                    End Function)
                Dim r1 As New ref(Of String)("s1")
                Dim r2 As New ref(Of String)("s2")
                Dim ec1 As event_comb = l.get(r1)
                Dim ec2 As event_comb = l.get(r2)
                Try
                    assert_begin(ec1)
                    assertion.is_true(entered.WaitOne(2000))
                    assert_begin(ec2)
                    assertion.is_true(sleep_wait_until(Function() ec2.pending(), 1, 2000))
                Finally
                    release.Set()
                End Try
                assertion.is_true(sleep_wait_until(Function() ec1.end() AndAlso ec2.end(), 1, 2000))
                assertion.is_false(ec1.end_result())
                assertion.is_false(ec2.end_result())
                assertion.is_true(l.initialized_wait_handle().WaitOne(2000))
                l.wait_until_initialized()
                assertion.equal(l.alive(), ternary.false)
                assertion.equal(+r1, "s1")
                assertion.equal(+r2, "s2")
                Dim r3 As New ref(Of String)("s3")
                assertion.is_false(async_sync(l.get(r3)))
                assertion.equal(+r3, "s3")
                Dim v As String = "keep"
                assertion.is_false(l.get(v))
                assertion.equal(v, "keep")
                assertion.equal(+calls, 1)
            End Using

            Dim l_wait As New async_thread_safe_lazier(Of String)(
                Function(ByVal p As ref(Of String)) As event_comb
                    Throw New InvalidOperationException("injected_ts_lazier_error")
                End Function)
            assertion.is_true(l_wait.initialized_wait_handle().WaitOne(2000))
            l_wait.wait_until_initialized()
            assertion.equal(l_wait.alive(), ternary.false)
            Dim rw As New ref(Of String)("sw")
            assertion.is_false(async_sync(l_wait.get(rw)))
            assertion.equal(+rw, "sw")
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class async_lazier_cancel_test
    Private Shared Sub verify_lazier_cancel(Of THREAD_SAFE As osi.root.template._boolean)(ByVal use_timeout As Boolean)
        Dim gate As New signal_event()
        Dim started As New signal_event()
        Dim l As New async_lazier(Of String, THREAD_SAFE)(
            Function(ByVal r As ref(Of String)) As event_comb
                Return New event_comb(Function() As Boolean
                                          started.mark()
                                          Return waitfor(gate) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          eva(r, "initialized")
                                          Return goto_end()
                                      End Function)
            End Function)
        Dim r1 As New ref(Of String)("sentinel1")
        Dim r2 As New ref(Of String)("sentinel2")
        Dim ec1 As event_comb = l.get(r1)
        Dim ec2 As event_comb = l.get(r2)
        Try
            assert_begin(ec1)
            assertion.is_true(started.wait(2000))
            assert_begin(ec2)
            assertion.is_true(sleep_wait_until(Function() ec2.pending(), 1, 2000))
            If use_timeout Then
                ec1.cancellation_control.timeout(30)
                ec2.cancellation_control.timeout(30)
            Else
                ec1.cancel()
                ec2.cancel()
            End If
            assertion.is_true(sleep_wait_until(Function() ec1.end() AndAlso ec2.end(), 1, 2000))
            assertion.is_false(ec1.end_result())
            assertion.is_false(ec2.end_result())
            assertion.equal(+r1, "sentinel1")
            assertion.equal(+r2, "sentinel2")
        Finally
            gate.mark()
        End Try
        l.wait_until_initialized()
        assertion.equal(l.alive(), ternary.true)
        sleep(20)
        assertion.equal(+r1, "sentinel1")
        assertion.equal(+r2, "sentinel2")

        Dim r3 As New ref(Of String)()
        assertion.is_true(async_sync(l.get(r3)))
        assertion.equal(+r3, "initialized")
        assertion.equal(+r1, "sentinel1")
        assertion.equal(+r2, "sentinel2")
    End Sub

    <test>
    Private Shared Sub thread_safe_and_unsafe_wrappers_preserve_sentinels_on_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            verify_lazier_cancel(Of osi.root.template._true)(use_timeout)
            verify_lazier_cancel(Of osi.root.template._false)(use_timeout)
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
