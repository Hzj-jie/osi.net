
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt

<attributes.test>
Public NotInheritable Class event_comb_lock_release_test
    <attributes.test>
    Private Shared Sub locked_releases_when_delegate_returns_nothing()
        Dim l As New ref(Of event_comb_lock)()
        assertion.is_false(async_sync(l.locked(Function() As event_comb
                                                   Return Nothing
                                               End Function)))
        Dim ran As Boolean = False
        assertion.is_true(async_sync(l.locked(Sub()
                                                  ran = True
                                              End Sub)))
        assertion.is_true(ran)
    End Sub

    <attributes.test>
    Private Shared Sub wait_pending_orders_strictly_before_subsequent_waiters()
        Dim l As New ref(Of event_comb_lock)()
        For iter As Int32 = 0 To 199
            Using entered As New ManualResetEventSlim(False)
                Dim release_hold As New signal_event()
                Dim order As New vector(Of Int32)()
                Dim ec_hold As event_comb = l.locked(Function() As event_comb
                                                         entered.Set()
                                                         Return New event_comb(Function() As Boolean
                                                                                   Return waitfor(release_hold) AndAlso
                                                                                          goto_end()
                                                                               End Function)
                                                     End Function)
                Dim ec1 As event_comb = l.locked(Sub()
                                                     order.emplace_back(1)
                                                 End Sub)
                Dim ec2 As event_comb = l.locked(Sub()
                                                     order.emplace_back(2)
                                                 End Sub)
                assert_begin(ec_hold)
                assertion.is_true(entered.Wait(5000))
                assert_begin(ec1)
                assertion.is_true(sleep_wait_until(Function() ec1.pending(), 1, seconds_to_milliseconds(5)))
                assert_begin(ec2)
                assertion.is_true(sleep_wait_until(Function() ec2.pending(), 1, seconds_to_milliseconds(5)))
                release_hold.mark()
                If assertion.is_true(sleep_wait_until(Function() ec_hold.end() AndAlso
                                                                 ec1.end() AndAlso
                                                                 ec2.end(),
                                                      1,
                                                      seconds_to_milliseconds(5))) Then
                    assertion.is_true(ec_hold.end_result())
                    assertion.is_true(ec1.end_result())
                    assertion.is_true(ec2.end_result())
                End If
                If assertion.equal(order.size(), uint32_2) Then
                    assertion.equal(order(0), 1)
                    assertion.equal(order(1), 2)
                End If
            End Using
        Next
    End Sub

    <attributes.test>
    Private Shared Sub unlimited_event_comb_lock_concurrent_first_wait_never_loses_waiters()
        Const waiter_count As Int32 = 12
        For iter As Int32 = 0 To 99
            Dim u As New ref(Of unlimited_event_comb_lock)()
            Dim active As Int32 = 0
            Dim completed As Int32 = 0
            Dim ecs(waiter_count - 1) As event_comb
            Using go As New ManualResetEventSlim(False)
                For w As Int32 = 0 To waiter_count - 1
                    ecs(w) = New event_comb(Function() As Boolean
                                                u.p.wait()
                                                Return goto_next()
                                            End Function,
                                            Function() As Boolean
                                                assertion.equal(Interlocked.Increment(active), 1)
                                                Interlocked.Increment(completed)
                                                Interlocked.Decrement(active)
                                                u.p.release()
                                                Return goto_end()
                                            End Function)
                Next
                Dim threads(waiter_count - 1) As Thread
                For w As Int32 = 0 To waiter_count - 1
                    Dim idx As Int32 = w
                    threads(w) = New Thread(Sub()
                                                go.Wait()
                                                assert_begin(ecs(idx))
                                            End Sub)
                    threads(w).Start()
                Next
                go.Set()
                For w As Int32 = 0 To waiter_count - 1
                    assertion.is_true(threads(w).Join(5000))
                Next
                assertion.is_true(sleep_wait_until(Function() As Boolean
                                                       For w As Int32 = 0 To waiter_count - 1
                                                           If Not ecs(w).end() Then
                                                               Return False
                                                           End If
                                                       Next
                                                       Return True
                                                   End Function,
                                                   1,
                                                   seconds_to_milliseconds(5)))
                For w As Int32 = 0 To waiter_count - 1
                    If ecs(w).end() Then
                        assertion.is_true(ecs(w).end_result())
                    End If
                Next
                assertion.equal(completed, waiter_count)
                assertion.equal(active, 0)
            End Using
        Next
    End Sub

    <attributes.test>
    Private Shared Sub locked_cancelling_queued_waiter_skips_delegate_and_unblocks_next()
        Dim l As New ref(Of event_comb_lock)()
        Using entered As New ManualResetEventSlim(False)
            Dim release_hold As New signal_event()
            Dim ec_hold As event_comb = l.locked(Function() As event_comb
                                                     entered.Set()
                                                     Return New event_comb(Function() As Boolean
                                                                               Return waitfor(release_hold) AndAlso
                                                                                      goto_end()
                                                                           End Function)
                                                 End Function)
            Dim skipped_async As Boolean = False
            Dim skipped_bool As Boolean = False
            Dim skipped_action As Boolean = False
            Dim next_ran As Boolean = False

            Dim ec_cancel_async As event_comb = l.locked(Function() As event_comb
                                                             skipped_async = True
                                                             Return event_comb.succeeded()
                                                         End Function)
            Dim ec_cancel_bool As event_comb = l.locked(Function() As Boolean
                                                            skipped_bool = True
                                                            Return True
                                                        End Function)
            Dim ec_cancel_action As event_comb = l.locked(Sub()
                                                              skipped_action = True
                                                          End Sub)
            Dim ec_next As event_comb = l.locked(Sub()
                                                     next_ran = True
                                                 End Sub)

            assert_begin(ec_hold)
            assertion.is_true(entered.Wait(5000))

            assert_begin(ec_cancel_async)
            assertion.is_true(sleep_wait_until(Function() ec_cancel_async.pending(), 1, 5000))
            assert_begin(ec_cancel_bool)
            assertion.is_true(sleep_wait_until(Function() ec_cancel_bool.pending(), 1, 5000))
            assert_begin(ec_cancel_action)
            assertion.is_true(sleep_wait_until(Function() ec_cancel_action.pending(), 1, 5000))
            assert_begin(ec_next)
            assertion.is_true(sleep_wait_until(Function() ec_next.pending(), 1, 5000))

            ec_cancel_async.cancel()
            ec_cancel_bool.cancel()
            ec_cancel_action.cancel()
            assertion.is_true(sleep_wait_until(Function() ec_cancel_async.end() AndAlso
                                                          ec_cancel_bool.end() AndAlso
                                                          ec_cancel_action.end(),
                                               1,
                                               5000))
            assertion.is_false(ec_cancel_async.end_result())
            assertion.is_false(ec_cancel_bool.end_result())
            assertion.is_false(ec_cancel_action.end_result())

            release_hold.mark()
            If assertion.is_true(sleep_wait_until(Function() ec_hold.end() AndAlso ec_next.end(), 1, 5000)) Then
                assertion.is_true(ec_hold.end_result())
                assertion.is_true(ec_next.end_result())
            End If
            assertion.is_false(skipped_async)
            assertion.is_false(skipped_bool)
            assertion.is_false(skipped_action)
            assertion.is_true(next_ran)
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub locked_cancelling_inflight_event_comb_preserves_exclusion_and_releases()
        Dim l As New ref(Of event_comb_lock)()
        Using entered As New ManualResetEventSlim(False),
              next_entered As New ManualResetEventSlim(False)
            Dim release_inner As New signal_event()
            Dim ec_first As event_comb = l.locked(Function() As event_comb
                                                      entered.Set()
                                                      Return New event_comb(Function() As Boolean
                                                                                Return waitfor(release_inner) AndAlso
                                                                                       goto_end()
                                                                            End Function)
                                                  End Function)
            Dim ec_second As event_comb = l.locked(Sub()
                                                       next_entered.Set()
                                                   End Sub)
            assert_begin(ec_first)
            assertion.is_true(entered.Wait(5000))
            assert_begin(ec_second)
            assertion.is_true(sleep_wait_until(Function() ec_second.pending(), 1, 5000))

            ec_first.cancel()
            If assertion.is_true(sleep_wait_until(Function() ec_first.end(), 1, 5000)) Then
                assertion.is_false(ec_first.end_result())
            End If
            assertion.is_false(next_entered.Wait(40))
            assertion.is_false(ec_second.end())

            release_inner.mark()
            assertion.is_true(next_entered.Wait(5000))
            If assertion.is_true(sleep_wait_until(Function() ec_second.end(), 1, 5000)) Then
                assertion.is_true(ec_second.end_result())
            End If
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub multilock_locked_cancelling_queued_skips_delegate_and_commit_and_keeps_other_keys_concurrent()
        Dim ml As New multilock(Of event_comb_lock)()
        Using entered As New ManualResetEventSlim(False),
              other_entered As New ManualResetEventSlim(False)
            Dim release_hold As New signal_event()
            Dim skipped_delegate As Boolean = False
            Dim skipped_commit As Boolean = False
            Dim next_ran As Boolean = False
            Dim next_committed As Boolean = False
            Dim ec_hold As event_comb = ml.locked("k1",
                                                  Function() As event_comb
                                                      entered.Set()
                                                      Return New event_comb(Function() As Boolean
                                                                                Return waitfor(release_hold) AndAlso
                                                                                       goto_end()
                                                                            End Function)
                                                  End Function)
            Dim ec_cancel As event_comb = ml.locked("k1",
                                                    Function() As event_comb
                                                        skipped_delegate = True
                                                        Return event_comb.succeeded()
                                                    End Function,
                                                    Sub()
                                                        skipped_commit = True
                                                    End Sub)
            Dim ec_next As event_comb = ml.locked("k1",
                                                  Function() As event_comb
                                                      next_ran = True
                                                      Return event_comb.succeeded()
                                                  End Function,
                                                  Sub()
                                                      next_committed = True
                                                  End Sub)
            Dim ec_other As event_comb = ml.locked("k2",
                                                   Function() As event_comb
                                                       other_entered.Set()
                                                       Return event_comb.succeeded()
                                                   End Function)
            Try
                assert_begin(ec_hold)
                assertion.is_true(entered.Wait(5000))

                assert_begin(ec_other)
                assertion.is_true(other_entered.Wait(5000))
                assertion.is_true(sleep_wait_until(Function() ec_other.end(), 1, 5000))
                assertion.is_true(ec_other.end_result())

                assert_begin(ec_cancel)
                assertion.is_true(sleep_wait_until(Function() ec_cancel.pending(), 1, 5000))
                assert_begin(ec_next)
                assertion.is_true(sleep_wait_until(Function() ec_next.pending(), 1, 5000))

                ec_cancel.cancel()
                assertion.is_true(sleep_wait_until(Function() ec_cancel.end(), 1, 5000))
                assertion.is_false(ec_cancel.end_result())
            Finally
                release_hold.mark()
            End Try

            If assertion.is_true(sleep_wait_until(Function() ec_hold.end() AndAlso ec_next.end(), 1, 5000)) Then
                assertion.is_true(ec_hold.end_result())
                assertion.is_true(ec_next.end_result())
            End If
            assertion.is_false(skipped_delegate)
            assertion.is_false(skipped_commit)
            assertion.is_true(next_ran)
            assertion.is_true(next_committed)
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub multilock_locked_cancelling_inflight_preserves_exclusion_skips_commit_and_releases()
        Dim ml As New multilock(Of event_comb_lock)()
        Using entered As New ManualResetEventSlim(False),
              next_entered As New ManualResetEventSlim(False)
            Dim release_inner As New signal_event()
            Dim committed As Boolean = False
            Dim next_committed As Boolean = False
            Dim ec_first As event_comb = ml.locked("k1",
                                                   Function() As event_comb
                                                       entered.Set()
                                                       Return New event_comb(Function() As Boolean
                                                                                 Return waitfor(release_inner) AndAlso
                                                                                        goto_end()
                                                                             End Function)
                                                   End Function,
                                                   Sub()
                                                       committed = True
                                                   End Sub)
            Dim ec_second As event_comb = ml.locked("k1",
                                                    Function() As event_comb
                                                        next_entered.Set()
                                                        Return event_comb.succeeded()
                                                    End Function,
                                                    Sub()
                                                        next_committed = True
                                                    End Sub)
            Try
                assert_begin(ec_first)
                assertion.is_true(entered.Wait(5000))
                assert_begin(ec_second)
                assertion.is_true(sleep_wait_until(Function() ec_second.pending(), 1, 5000))

                ec_first.cancel()
                If assertion.is_true(sleep_wait_until(Function() ec_first.end(), 1, 5000)) Then
                    assertion.is_false(ec_first.end_result())
                End If
                assertion.is_false(next_entered.Wait(40))
                assertion.is_false(ec_second.end())
            Finally
                release_inner.mark()
            End Try

            assertion.is_true(next_entered.Wait(5000))
            If assertion.is_true(sleep_wait_until(Function() ec_second.end(), 1, 5000)) Then
                assertion.is_true(ec_second.end_result())
            End If
            assertion.is_false(committed)
            assertion.is_true(next_committed)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

Public NotInheritable Class event_comb_lock_test
    Inherits multi_procedure_case_wrapper

    Private Shared ReadOnly pc As Int32
    Private Shared ReadOnly rc As Int64

    Shared Sub New()
        pc = 8 * If(isreleasebuild(), 2, 1)
        rc = 1024 * If(isreleasebuild(), 2, 1)
    End Sub

    Public Sub New()
        MyBase.New(repeat(New event_comb_lock_case(), rc), pc)
    End Sub

    Private NotInheritable Class event_comb_lock_case
        Inherits utt.event_comb_case

        Private ReadOnly l As ref(Of event_comb_lock)
        Private started As Boolean
        Private i As Int64

        Public Sub New()
            l = New ref(Of event_comb_lock)()
            i = 0
            started = False
        End Sub

        Public Overrides Function prepare() As Boolean
            If Not MyBase.prepare() Then
                Return False
            End If
            i = 0
            started = False
            Return True
        End Function

        Public Overrides Function create() As event_comb
            started = True
            Return New event_comb(Function() As Boolean
                                      Return waitfor(l) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      i += 1
                                      l.release()
                                      Return goto_end()
                                  End Function)
        End Function

        Public Overrides Function finish() As Boolean
            If started Then
                assertion.equal(i, pc * rc)
            End If
            Return MyBase.finish()
        End Function
    End Class
End Class
