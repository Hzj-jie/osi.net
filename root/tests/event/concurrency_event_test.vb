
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

    Private Sub New()
    End Sub
End Class
