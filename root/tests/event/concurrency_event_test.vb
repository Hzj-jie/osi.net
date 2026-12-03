
Imports System.Threading
Imports osi.root.template
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.utils
Imports osi.root.connector
Imports osi.root.delegates
Imports osi.root.utt

Public Class concurrency_event_test
    Inherits multithreading_case_wrapper

    Private Const repeat_count As Int32 = 32
    Private Const thread_count As Int32 = 16

    Public Sub New()
        MyBase.New(repeat(New concurrency_event_case(), repeat_count), thread_count)
    End Sub

    Private Class concurrency_event_case
        Inherits [case]

        Private Const concurrency_count As UInt32 = 4
        Private ReadOnly e As concurrency_event(Of _true)
        Private ReadOnly i As atomic_int
        Private ReadOnly c As atomic_int

        Public Sub New()
            e = New concurrency_event(Of _true)(concurrency_count)
            i = New atomic_int()
            c = New atomic_int()
            assert(e.concurrency < thread_count)
        End Sub

        Public Overrides Function run() As Boolean
            assertion.is_true(e.attach(Sub()
                                           c.increment()
                                           i.increment()
                                           assertion.more_or_equal(+i, 1)
                                           assertion.less_or_equal(CUInt(+i), concurrency_count)
                                           i.decrement()
                                       End Sub))
            Return True
        End Function

        Public Overrides Function prepare() As Boolean
            c.set(0)
            i.set(0)
            Return MyBase.prepare()
        End Function

        Public Overrides Function finish() As Boolean
            assertion.equal(i.get(), 0)
            assertion.equal(c.get(), repeat_count * thread_count)
            Return MyBase.finish()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class manual_reset_concurrency_event_test
    Private NotInheritable Class toggle_action
        Implements iaction

        Public is_valid As Boolean = True
        Public ran_count As Int32 = 0

        Public Function valid() As Boolean Implements iaction.valid
            Return is_valid
        End Function

        Public Sub run() Implements iaction.run
            ran_count += 1
        End Sub
    End Class

    <attributes.test>
    Private Shared Sub invalidated_queued_action_releases_slot()
        Dim e As New manual_reset_concurrency_event(1)
        Dim a1 As New toggle_action()
        Dim a2 As New toggle_action()
        Dim a3 As New toggle_action()
        Dim a4 As New toggle_action()

        assertion.is_true(e.attach(a1))
        assertion.equal(a1.ran_count, 1)

        assertion.is_true(e.attach(a2))
        assertion.is_true(e.attach(a3))
        assertion.equal(a2.ran_count, 0)
        assertion.equal(a3.ran_count, 0)

        a2.is_valid = False
        e.release()

        assertion.equal(a2.ran_count, 0)
        assertion.equal(a3.ran_count, 1)

        e.release()
        assertion.is_true(e.attach(a4))
        assertion.equal(a4.ran_count, 1)

        e.release()
        assertion.is_false(e.attached())
    End Sub

    <attributes.test>
    Private Shared Sub multiple_invalidated_queued_actions_all_release_slot()
        Dim e As New manual_reset_concurrency_event(1)
        Dim a1 As New toggle_action()
        Dim a2 As New toggle_action()
        Dim a3 As New toggle_action()
        Dim a4 As New toggle_action()

        assertion.is_true(e.attach(a1))
        assertion.equal(a1.ran_count, 1)

        assertion.is_true(e.attach(a2))
        assertion.is_true(e.attach(a3))
        assertion.is_true(e.attach(a4))

        a2.is_valid = False
        a3.is_valid = False
        e.release()

        assertion.equal(a2.ran_count, 0)
        assertion.equal(a3.ran_count, 0)
        assertion.equal(a4.ran_count, 1)

        e.release()
        assertion.is_false(e.attached())
    End Sub

    <attributes.test>
    Private Shared Sub auto_reset_concurrency_1_high_contention_never_strands_actions()
        Const thread_count As Int32 = 4
        Const per_thread As Int32 = 500
        Const total As Int32 = thread_count * per_thread

        Dim e As New auto_reset_concurrency_event(1)
        Dim active As New atomic_int()
        Dim executed As New atomic_int()
        Using done As New ManualResetEvent(False)
            Using go As New ManualResetEvent(False)
                Dim threads(thread_count - 1) As Thread
                For t As Int32 = 0 To thread_count - 1
                    threads(t) = New Thread(Sub()
                                                assert(go.WaitOne())
                                                For k As Int32 = 0 To per_thread - 1
                                                    assertion.is_true(e.attach(Sub()
                                                                                   Dim cur As Int32 = active.increment()
                                                                                   assertion.equal(cur, 1)
                                                                                   active.decrement()
                                                                                   If executed.increment() = total Then
                                                                                       done.Set()
                                                                                   End If
                                                                               End Sub))
                                                Next
                                            End Sub)
                    threads(t).Start()
                Next
                assert(go.Set())
                For t As Int32 = 0 To thread_count - 1
                    threads(t).Join()
                Next
                assertion.is_true(done.WaitOne(10000))
                assertion.equal(+executed, total)
                assertion.equal(+active, 0)
                assertion.is_false(e.attached())
                assertion.equal(e.attach_count(), 0UI)
            End Using
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub manual_reset_concurrency_1_high_contention_never_strands_actions()
        Const thread_count As Int32 = 4
        Const per_thread As Int32 = 300
        Const total As Int32 = thread_count * per_thread

        Dim e As New manual_reset_concurrency_event(1)
        Dim active As New atomic_int()
        Dim executed As New atomic_int()
        Dim releasers_pending As New atomic_int()
        Using done As New ManualResetEvent(False)
            Using go As New ManualResetEvent(False)
                Dim threads(thread_count - 1) As Thread
                For t As Int32 = 0 To thread_count - 1
                    threads(t) = New Thread(Sub()
                                                assert(go.WaitOne())
                                                For k As Int32 = 0 To per_thread - 1
                                                    assertion.is_true(e.attach(Sub()
                                                                                   Dim cur As Int32 = active.increment()
                                                                                   assertion.equal(cur, 1)
                                                                                   releasers_pending.increment()
                                                                                   managed_thread_pool.push(Sub()
                                                                                                                active.decrement()
                                                                                                                Dim n As Int32 = executed.increment()
                                                                                                                e.release()
                                                                                                                releasers_pending.decrement()
                                                                                                                If n = total Then
                                                                                                                    done.Set()
                                                                                                                End If
                                                                                                            End Sub)
                                                                               End Sub))
                                                Next
                                            End Sub)
                    threads(t).Start()
                Next
                assert(go.Set())
                For t As Int32 = 0 To thread_count - 1
                    threads(t).Join()
                Next
                assertion.is_true(done.WaitOne(10000))
                assertion.is_true(sleep_wait_until(Function() As Boolean
                                                       Return +releasers_pending = 0
                                                   End Function,
                                                   1,
                                                   5000))
                assertion.equal(+executed, total)
                assertion.equal(+active, 0)
                assertion.is_false(e.attached())
                assertion.equal(e.attach_count(), 0UI)
            End Using
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub auto_reset_throwing_action_releases_slot()
        Dim e As New auto_reset_concurrency_event(1)
        Dim ran_after_inline As Boolean = False
        assertion.thrown(Of InvalidOperationException)(
            Sub()
                e.attach(Sub()
                             Throw New InvalidOperationException("first failed")
                         End Sub)
            End Sub)
        assertion.is_true(e.attach(Sub()
                                       ran_after_inline = True
                                   End Sub))
        assertion.is_true(ran_after_inline)
        assertion.is_false(e.attached())

        Using entered As New ManualResetEvent(False),
              release_first As New ManualResetEvent(False),
              second_ran As New ManualResetEvent(False)
            Dim t As New Thread(Sub()
                                    assertion.thrown(Of InvalidOperationException)(
                                        Sub()
                                            e.attach(Sub()
                                                         assert(entered.Set())
                                                         assert(release_first.WaitOne(5000))
                                                         Throw New InvalidOperationException("blocking failed")
                                                     End Sub)
                                        End Sub)
                                End Sub)
            t.Start()
            assertion.is_true(entered.WaitOne(5000))
            assertion.is_true(e.attach(Sub()
                                           assert(second_ran.Set())
                                       End Sub))
            assertion.is_false(second_ran.WaitOne(20))
            assert(release_first.Set())
            assertion.is_true(second_ran.WaitOne(5000))
            assertion.is_true(t.Join(5000))
            assertion.is_false(e.attached())
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
