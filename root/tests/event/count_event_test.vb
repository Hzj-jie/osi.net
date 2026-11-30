
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class count_event_test
    <test>
    Private Shared Sub basic_count_and_set_if_zero()
        Dim c As New count_event(2)
        assertion.is_false(c.marked())
        Dim fired As New atomic_int()
        assertion.is_true(c.attach(Sub()
                                       fired.increment()
                                   End Sub))
        assertion.equal(+fired, 0)
        assertion.equal(c.decrement(), uint32_1)
        assertion.is_false(c.marked())
        assertion.equal(+fired, 0)
        assertion.equal(c.decrement(), uint32_0)
        assertion.is_true(c.marked())
        assertion.equal(+fired, 1)
        assertion.is_false(c.try_decrement())

        c.set_if_zero(uint32_1)
        assertion.is_false(c.marked())
        ' set_if_zero must be a no-op when already non-zero.
        c.set_if_zero(CUInt(5))
        assertion.equal(c.decrement(), uint32_0)
        assertion.is_true(c.marked())
    End Sub

    <test>
    Private Shared Sub signal_event_concurrent_unmark_never_spuriously_marks()
        Dim se As New signal_event(False)
        Dim done As New zero_reset_event(4)
        For t As Int32 = 0 To 3
            managed_thread_pool.push(Sub()
                                         For i As Int32 = 0 To 5000 - 1
                                             se.unmark()
                                             assertion.is_false(se.marked())
                                         Next
                                         done.decrease()
                                     End Sub)
        Next
        done.wait_and_dispose()
        assertion.is_false(se.marked())
    End Sub

    <test>
    Private Shared Sub action_event_concurrent_raise_and_clear()
        Dim ae As New action_event(Of _true)()
        Dim done As New zero_reset_event(3)
        managed_thread_pool.push(Sub()
                                     For i As Int32 = 0 To 2000 - 1
                                         ae.attach(Sub()
                                                   End Sub)
                                     Next
                                     done.decrease()
                                 End Sub)
        managed_thread_pool.push(Sub()
                                     For i As Int32 = 0 To 2000 - 1
                                         ae.raise()
                                     Next
                                     done.decrease()
                                 End Sub)
        managed_thread_pool.push(Sub()
                                     For i As Int32 = 0 To 2000 - 1
                                         ae.clear()
                                     Next
                                     done.decrease()
                                 End Sub)
        done.wait_and_dispose()
    End Sub

    Private Sub New()
    End Sub
End Class
