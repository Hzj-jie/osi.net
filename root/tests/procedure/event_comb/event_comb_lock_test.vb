
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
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
