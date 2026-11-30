
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class reference_count_event_comb_1_events_test
    <test>
    Private Shared Sub before_init_and_after_final_complete_within_bind_and_release()
        Dim active As New atomic_int()
        Dim before_init_count As New atomic_int()
        Dim after_final_count As New atomic_int()
        Dim r As reference_count_event_comb_1 =
            reference_count_event_comb_1.ctor(Function() As event_comb
                                                  Return sync_async(Sub()
                                                                        assertion.equal(+active, 1)
                                                                    End Sub)
                                              End Function,
                                              Function() As event_comb
                                                  Return sync_async(Sub()
                                                                        assertion.equal(+active, 1)
                                                                    End Sub)
                                              End Function,
                                              Function() As event_comb
                                                  Return sync_async(Sub()
                                                                        assertion.equal(+active, 1)
                                                                    End Sub)
                                              End Function)
        AddHandler r.before_init, Sub()
                                      before_init_count.increment()
                                      assertion.equal(active.increment(), 1)
                                  End Sub
        AddHandler r.after_final, Sub()
                                      after_final_count.increment()
                                      assertion.equal(active.decrement(), 0)
                                  End Sub

        For i As Int32 = 0 To 999
            assertion.is_true(r.bind())
            assertion.equal(+active, 1)
            assertion.is_false(r.bind())
            assertion.equal(+active, 1)
            assertion.is_false(r.release())
            assertion.equal(+active, 1)
            assertion.is_true(r.release())
            assertion.equal(+active, 0)
        Next
        assertion.equal(+before_init_count, 1000)
        assertion.equal(+after_final_count, 1000)
    End Sub

    Private Sub New()
    End Sub
End Class
