
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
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

    <test>
    Private Shared Sub try_decrement_releases_lock_before_invoking_callbacks()
        Dim c As New count_event(uint32_1)
        Dim worker_ran As New atomic_int()
        assertion.is_true(c.attach(Sub()
                                       Dim th As New Thread(Sub()
                                                                assertion.is_true(c.marked())
                                                                c.set_if_zero(uint32_1)
                                                                worker_ran.increment()
                                                            End Sub)
                                       th.Start()
                                       th.Join()
                                   End Sub))
        Using assertion.timelimited_operation(0, 2000)
            assertion.equal(c.decrement(), uint32_0)
        End Using
        assertion.equal(+worker_ran, 1)
        assertion.is_false(c.marked())
        assertion.equal(c.decrement(), uint32_0)
        assertion.is_true(c.marked())

        Dim se As New signal_event(False)
        Dim se_worker_ran As New atomic_int()
        assertion.is_true(se.attach(Sub()
                                        Dim th As New Thread(Sub()
                                                                 assertion.is_true(se.marked())
                                                                 se.unmark()
                                                                 se_worker_ran.increment()
                                                             End Sub)
                                        th.Start()
                                        th.Join()
                                    End Sub))
        Using assertion.timelimited_operation(0, 2000)
            se.mark()
        End Using
        assertion.equal(+se_worker_ran, 1)
        assertion.is_false(se.marked())
    End Sub

    <test>
    Private Shared Sub reentrant_callback_preserves_decrement_value_and_isolates_new_listeners()
        Dim c As New count_event(uint32_1)
        Dim first_fired As New atomic_int()
        Dim second_fired As New atomic_int()
        assertion.is_true(c.attach(Sub()
                                       first_fired.increment()
                                       c.set_if_zero(uint32_1)
                                       assertion.is_true(c.attach(Sub()
                                                                      second_fired.increment()
                                                                  End Sub))
                                   End Sub))
        assertion.equal(c.decrement(), uint32_0)
        assertion.equal(+first_fired, 1)
        assertion.equal(+second_fired, 0)
        assertion.is_false(c.marked())
        assertion.equal(c.attached_count(), 1)

        assertion.equal(c.decrement(), uint32_0)
        assertion.equal(+second_fired, 1)
        assertion.is_true(c.marked())
        assertion.equal(c.attached_count(), 0)
    End Sub

    <test>
    Private Shared Sub attached_and_clear_account_for_inflight_raise_queue()
        Dim se As New signal_event(False)
        Dim seen As New vector(Of Int32)()
        assertion.is_true(se.attach(Sub()
                                        assertion.is_true(se.attached())
                                        assertion.equal(se.attached_count(), 2)
                                        seen.emplace_back(1)
                                    End Sub))
        assertion.is_true(se.attach(Sub()
                                        assertion.is_true(se.attached())
                                        assertion.equal(se.attached_count(), 1)
                                        seen.emplace_back(2)
                                    End Sub))
        assertion.is_true(se.attach(Sub()
                                        assertion.is_false(se.attached())
                                        assertion.equal(se.attached_count(), 0)
                                        seen.emplace_back(3)
                                    End Sub))
        se.mark()
        assertion.equal(seen.size(), CUInt(3))
        assertion.equal(seen(0), 1)
        assertion.equal(seen(1), 2)
        assertion.equal(seen(2), 3)
        assertion.is_false(se.attached())
        assertion.equal(se.attached_count(), 0)

        Dim se2 As New signal_event(False)
        Dim canceled_ran As New atomic_int()
        assertion.is_true(se2.attach(Sub()
                                         assertion.is_true(se2.attached())
                                         assertion.equal(se2.attached_count(), 1)
                                         se2.clear()
                                         assertion.is_false(se2.attached())
                                         assertion.equal(se2.attached_count(), 0)
                                     End Sub))
        assertion.is_true(se2.attach(Sub()
                                         canceled_ran.increment()
                                     End Sub))
        se2.mark()
        assertion.equal(+canceled_ran, 0)
        assertion.is_false(se2.attached())
    End Sub

    <test>
    Private Shared Sub concurrent_attach_during_raise_is_serialized_and_respects_unmark()
        Dim se As New signal_event(False)
        Dim order As New vector(Of Int32)()
        Dim third_ran As New atomic_int()
        assertion.is_true(se.attach(Sub()
                                        order.emplace_back(1)
                                        Dim th As New Thread(Sub()
                                                                 assertion.is_true(se.attach(Sub()
                                                                                                 third_ran.increment()
                                                                                                 assertion.is_true(se.marked())
                                                                                                 assertion.is_false(se.attached())
                                                                                                 assertion.equal(se.attached_count(), 0)
                                                                                                 order.emplace_back(3)
                                                                                             End Sub))
                                                             End Sub)
                                        th.Start()
                                        th.Join()
                                        assertion.equal(+third_ran, 0)
                                        assertion.is_true(se.attached())
                                        assertion.equal(se.attached_count(), 2)
                                    End Sub))
        assertion.is_true(se.attach(Sub()
                                        assertion.is_true(se.marked())
                                        assertion.is_true(se.attached())
                                        assertion.equal(se.attached_count(), 1)
                                        order.emplace_back(2)
                                    End Sub))
        Using assertion.timelimited_operation(0, 2000)
            se.mark()
        End Using
        assertion.equal(+third_ran, 1)
        assertion.equal(order.size(), CUInt(3))
        assertion.equal(order(0), 1)
        assertion.equal(order(1), 2)
        assertion.equal(order(2), 3)
        assertion.is_false(se.attached())

        Dim se2 As New signal_event(False)
        Dim late_ran As New atomic_int()
        assertion.is_true(se2.attach(Sub()
                                         assertion.is_false(se2.attached())
                                         Dim th As New Thread(Sub()
                                                                  assertion.is_true(se2.attach(Sub()
                                                                                                   late_ran.increment()
                                                                                               End Sub))
                                                              End Sub)
                                         th.Start()
                                         th.Join()
                                         assertion.equal(+late_ran, 0)
                                         se2.unmark()
                                     End Sub))
        Using assertion.timelimited_operation(0, 2000)
            se2.mark()
        End Using
        assertion.equal(+late_ran, 0)
        assertion.is_false(se2.marked())
        assertion.is_true(se2.attached())
        assertion.equal(se2.attached_count(), 1)

        se2.mark()
        assertion.equal(+late_ran, 1)
        assertion.is_true(se2.marked())
        assertion.is_false(se2.attached())
    End Sub

    Private Sub New()
    End Sub
End Class
