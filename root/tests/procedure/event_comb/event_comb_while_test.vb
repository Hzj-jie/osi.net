
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt

Public NotInheritable Class event_comb_while_test
    Inherits [case]

    Private Shared Function case1_true() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_true(async_sync(event_comb.while(
            Function(last_ec As event_comb, error_break As ref(Of Boolean)) As event_comb
                Return sync_async(Function() As Boolean
                                      If i > 0 Then
                                          If assertion.is_not_null(last_ec) Then
                                              assertion.is_true(last_ec.end_result())
                                          End If
                                      Else
                                          assertion.is_null(last_ec)
                                      End If
                                      assertion.is_not_null(error_break)
                                      assertion.is_false(+error_break)
                                      i += 1
                                      Return i < round
                                  End Function)
            End Function,
            Function() As event_comb
                Return sync_async(Sub()
                                      j += 1
                                  End Sub)
            End Function)))
        assertion.equal(i, j + 1)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case1_false() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_false(async_sync(event_comb.while(
            Function(last_ec As event_comb, error_break As ref(Of Boolean)) As event_comb
                Return sync_async(Function() As Boolean
                                      If i > 0 Then
                                          If assertion.is_not_null(last_ec) Then
                                              assertion.is_true(last_ec.end_result())
                                          End If
                                      Else
                                          assertion.is_null(last_ec)
                                      End If
                                      i += 1
                                      assertion.is_not_null(error_break)
                                      assertion.is_false(+error_break)
                                      eva(error_break, i = round)
                                      Return True
                                  End Function)
            End Function,
            Function() As event_comb
                Return sync_async(Sub()
                                      j += 1
                                  End Sub)
            End Function)))
        assertion.equal(i, j + 1)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case1() As Boolean
        Return case1_true() AndAlso
               case1_false()
    End Function

    Private Shared Function case2_true() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_true(async_sync(event_comb.while(Function() As event_comb
                                                          Return sync_async(Sub()
                                                                                j += 1
                                                                            End Sub)
                                                      End Function,
                                                      Function(last_ec As event_comb,
                                                               error_break As ref(Of Boolean)) As event_comb
                                                          Return sync_async(
                                                              Function() As Boolean
                                                                  If assertion.is_not_null(last_ec) Then
                                                                      assertion.is_true(last_ec.end_result())
                                                                  End If
                                                                  assertion.is_not_null(error_break)
                                                                  assertion.is_false(+error_break)
                                                                  i += 1
                                                                  Return i < round
                                                              End Function)
                                                      End Function)))
        assertion.equal(i, j)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case2_false() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_false(async_sync(event_comb.while(Function() As event_comb
                                                           Return sync_async(Sub()
                                                                                 j += 1
                                                                             End Sub)
                                                       End Function,
                                                       Function(last_ec As event_comb,
                                                                error_break As ref(Of Boolean)) As event_comb
                                                           Return sync_async(
                                                               Function() As Boolean
                                                                   If assertion.is_not_null(last_ec) Then
                                                                       assertion.is_true(last_ec.end_result())
                                                                   End If
                                                                   assertion.is_not_null(error_break)
                                                                   assertion.is_false(+error_break)
                                                                   i += 1
                                                                   eva(error_break, i = round)
                                                                   Return True
                                                               End Function)
                                                       End Function)))
        assertion.equal(i, j)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case2() As Boolean
        Return case2_true() AndAlso
               case2_false()
    End Function

    Private Shared Function case3_true() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_true(async_sync(event_comb.while(Function(last_ec As event_comb,
                                                               ByRef error_break As Boolean) As Boolean
                                                          If i > 0 Then
                                                              If assertion.is_not_null(last_ec) Then
                                                                  assertion.is_true(last_ec.end_result())
                                                              End If
                                                          Else
                                                              assertion.is_null(last_ec)
                                                          End If
                                                          assertion.is_false(error_break)
                                                          i += 1
                                                          Return i < round
                                                      End Function,
                                                      Function() As event_comb
                                                          Return sync_async(Sub()
                                                                                j += 1
                                                                            End Sub)
                                                      End Function)))
        assertion.equal(i, j + 1)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case3_false() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_false(async_sync(event_comb.while(Function(last_ec As event_comb,
                                                                ByRef error_break As Boolean) As Boolean
                                                           If i > 0 Then
                                                               If assertion.is_not_null(last_ec) Then
                                                                   assertion.is_true(last_ec.end_result())
                                                               End If
                                                           Else
                                                               assertion.is_null(last_ec)
                                                           End If
                                                           i += 1
                                                           assertion.is_false(error_break)
                                                           error_break = (i = round)
                                                           Return True
                                                       End Function,
                                                       Function() As event_comb
                                                           Return sync_async(Sub()
                                                                                 j += 1
                                                                             End Sub)
                                                       End Function)))
        assertion.equal(i, j + 1)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case3_false_return_false() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_false(async_sync(event_comb.while(Function(last_ec As event_comb,
                                                                ByRef error_break As Boolean) As Boolean
                                                           If i > 0 Then
                                                               If assertion.is_not_null(last_ec) Then
                                                                   assertion.is_true(last_ec.end_result())
                                                               End If
                                                           Else
                                                               assertion.is_null(last_ec)
                                                           End If
                                                           i += 1
                                                           assertion.is_false(error_break)
                                                           If i = round Then
                                                               error_break = True
                                                               Return False
                                                           End If
                                                           Return True
                                                       End Function,
                                                       Function() As event_comb
                                                           Return sync_async(Sub()
                                                                                 j += 1
                                                                             End Sub)
                                                       End Function)))
        assertion.equal(i, j + 1)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case3() As Boolean
        Return case3_true() AndAlso
               case3_false() AndAlso
               case3_false_return_false()
    End Function

    Private Shared Function case4_true() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_true(async_sync(event_comb.while(Function() As event_comb
                                                          Return sync_async(Sub()
                                                                                j += 1
                                                                            End Sub)
                                                      End Function,
                                                      Function(last_ec As event_comb,
                                                               ByRef error_break As Boolean) As Boolean
                                                          If assertion.is_not_null(last_ec) Then
                                                              assertion.is_true(last_ec.end_result())
                                                          End If
                                                          assertion.is_false(error_break)
                                                          i += 1
                                                          Return i < round
                                                      End Function)))
        assertion.equal(i, j)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case4_false() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_false(async_sync(event_comb.while(Function() As event_comb
                                                           Return sync_async(Sub()
                                                                                 j += 1
                                                                             End Sub)
                                                       End Function,
                                                       Function(last_ec As event_comb,
                                                                ByRef error_break As Boolean) As Boolean
                                                           If assertion.is_not_null(last_ec) Then
                                                               assertion.is_true(last_ec.end_result())
                                                           End If
                                                           assertion.is_false(error_break)
                                                           i += 1
                                                           error_break = (i = round)
                                                           Return True
                                                       End Function)))
        assertion.equal(i, j)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case4_false_return_false() As Boolean
        Const round As Int32 = 100
        Dim i As Int32 = 0
        Dim j As Int32 = 0
        assertion.is_false(async_sync(event_comb.while(Function() As event_comb
                                                           Return sync_async(Sub()
                                                                                 j += 1
                                                                             End Sub)
                                                       End Function,
                                                       Function(last_ec As event_comb,
                                                                ByRef error_break As Boolean) As Boolean
                                                           If assertion.is_not_null(last_ec) Then
                                                               assertion.is_true(last_ec.end_result())
                                                           End If
                                                           assertion.is_false(error_break)
                                                           i += 1
                                                           If i = round Then
                                                               error_break = True
                                                               Return False
                                                           End If
                                                           Return True
                                                       End Function)))
        assertion.equal(i, j)
        assertion.equal(i, round)
        Return True
    End Function

    Private Shared Function case4() As Boolean
        Return case4_true() AndAlso
               case4_false() AndAlso
               case4_false_return_false()
    End Function

    Private Shared Function null_execution_case() As Boolean
        For Each fail_at As Int32 In {1, 2}
            Dim cond_first_calls As Int32 = 0
            assertion.is_false(async_sync(event_comb.while(
                Function(ByVal last_ec As event_comb, ByVal error_break As ref(Of Boolean)) As event_comb
                    Return event_comb.succeeded()
                End Function,
                Function() As event_comb
                    cond_first_calls += 1
                    Return If(cond_first_calls = fail_at, Nothing, event_comb.succeeded())
                End Function)),
                fail_at)
            assertion.equal(cond_first_calls, fail_at)

            Dim exec_first_calls As Int32 = 0
            assertion.is_false(async_sync(event_comb.while(
                Function() As event_comb
                    exec_first_calls += 1
                    Return If(exec_first_calls = fail_at, Nothing, event_comb.succeeded())
                End Function,
                Function(ByVal last_ec As event_comb, ByVal error_break As ref(Of Boolean)) As event_comb
                    Return event_comb.succeeded()
                End Function)),
                fail_at)
            assertion.equal(exec_first_calls, fail_at)

            Dim default_cond_calls As Int32 = 0
            assertion.is_false(async_sync(event_comb.while(
                Function() As event_comb
                    default_cond_calls += 1
                    Return If(default_cond_calls = fail_at, Nothing, event_comb.succeeded())
                End Function,
                DirectCast(Nothing, Func(Of event_comb, ref(Of Boolean), event_comb)))),
                fail_at)
            assertion.equal(default_cond_calls, fail_at)
        Next
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return case1() AndAlso
               case2() AndAlso
               case3() AndAlso
               case4() AndAlso
               null_execution_case()
    End Function
End Class

<attributes.test>
Public NotInheritable Class event_comb_while_cancel_test
    Private Shared Sub trigger_and_assert(ByVal outer As event_comb,
                                          ByVal started As osi.root.event.signal_event,
                                          ByVal inner As ref(Of event_comb),
                                          ByVal use_timeout As Boolean)
        assert_begin(outer)
        assertion.is_true(started.wait(2000))
        assertion.is_true(sleep_wait_until(Function() Not (+inner) Is Nothing AndAlso (+inner).pending(), 1, 2000))
        If use_timeout Then
            outer.cancellation_control.timeout(30)
        Else
            outer.cancel()
        End If
        assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
        assertion.is_false(outer.end_result())
        assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
        assertion.is_false((+inner).end_result())
    End Sub

    Private Shared Function blocking_ec(ByVal started As osi.root.event.signal_event,
                                        ByVal gate As osi.root.event.signal_event) As event_comb
        Return New event_comb(Function() As Boolean
                                  started.mark()
                                  Return waitfor(gate) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return goto_end()
                              End Function)
    End Function

    <attributes.test>
    Private Shared Sub cancel_and_timeout_propagate_to_active_condition_and_execution()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim gate1 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim cond_calls As New osi.root.lock.atomic_int()
                Dim exec_calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.while(
                    Function(ByVal last_ec As event_comb, ByVal error_break As ref(Of Boolean)) As event_comb
                        cond_calls.increment()
                        Dim ec As event_comb = blocking_ec(started, gate1)
                        inner.set(ec)
                        Return ec
                    End Function,
                    Function() As event_comb
                        exec_calls.increment()
                        Return event_comb.succeeded()
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+cond_calls, 1)
                assertion.equal(+exec_calls, 0)
            Finally
                gate1.mark()
            End Try

            Dim gate2 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim cond_calls As New osi.root.lock.atomic_int()
                Dim exec_calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.while(
                    Function(ByVal last_ec As event_comb, ByVal error_break As ref(Of Boolean)) As event_comb
                        cond_calls.increment()
                        Return event_comb.succeeded()
                    End Function,
                    Function() As event_comb
                        If exec_calls.increment() = 1 Then
                            Return event_comb.succeeded()
                        End If
                        Dim ec As event_comb = blocking_ec(started, gate2)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+cond_calls, 2)
                assertion.equal(+exec_calls, 2)
            Finally
                gate2.mark()
            End Try

            Dim gate3 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim exec_calls As New osi.root.lock.atomic_int()
                Dim cond_calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.while(
                    Function() As event_comb
                        exec_calls.increment()
                        Dim ec As event_comb = blocking_ec(started, gate3)
                        inner.set(ec)
                        Return ec
                    End Function,
                    Function(ByVal last_ec As event_comb, ByVal error_break As ref(Of Boolean)) As event_comb
                        cond_calls.increment()
                        Return event_comb.succeeded()
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+exec_calls, 1)
                assertion.equal(+cond_calls, 0)
            Finally
                gate3.mark()
            End Try

            Dim gate4 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim exec_calls As New osi.root.lock.atomic_int()
                Dim cond_calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.while(
                    Function() As event_comb
                        exec_calls.increment()
                        Return event_comb.succeeded()
                    End Function,
                    Function(ByVal last_ec As event_comb, ByVal error_break As ref(Of Boolean)) As event_comb
                        cond_calls.increment()
                        Dim ec As event_comb = blocking_ec(started, gate4)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+exec_calls, 1)
                assertion.equal(+cond_calls, 1)
            Finally
                gate4.mark()
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
