
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.procedure
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class count_event_comb_case_test
    Private NotInheritable Class delegate_count_case
        Inherits count_event_comb_case

        Private ReadOnly creator As Func(Of event_comb)

        Public Sub New(ByVal creator As Func(Of event_comb))
            MyBase.New(compare:=False)
            Me.creator = creator
        End Sub

        Protected Overrides Function create_case() As event_comb
            Return creator()
        End Function
    End Class

    <test>
    Private Shared Sub null_and_unwaitable_create_case_increment_finish_without_hanging()
        Dim null_case As New delegate_count_case(Function() As event_comb
                                                     Return Nothing
                                                 End Function)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(null_case.prepare())
            assertion.is_false(async_sync(null_case.create()))
            assertion.is_true(null_case.finish())
        End Using
        assertion.equal(null_case.run_times(), 1)
        assertion.equal(null_case.finish_times(), 1)

        Dim ended As New event_comb(Function() As Boolean
                                        Return goto_end()
                                    End Function)
        assertion.is_true(async_sync(ended))
        Dim ended_case As New delegate_count_case(Function() As event_comb
                                                      Return ended
                                                  End Function)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(ended_case.prepare())
            assertion.is_false(async_sync(ended_case.create()))
            assertion.is_true(ended_case.finish())
        End Using
        assertion.equal(ended_case.run_times(), 1)
        assertion.equal(ended_case.finish_times(), 1)
    End Sub

    Private NotInheritable Class simple_count_case
        Inherits count_case

        Protected Overrides Function run_case() As Boolean
            trigger()
            Return True
        End Function
    End Class

    Private NotInheritable Class triggered_count_event_comb_case
        Inherits count_event_comb_case

        Protected Overrides Function create_case() As event_comb
            Return sync_async(Sub()
                                  trigger()
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub prepare_resets_counters_across_repeats()
        Dim cc As New simple_count_case()
        For i As Int32 = 0 To 1
            assertion.is_true(cc.prepare())
            assertion.equal(cc.run_times(), 0)
            assertion.equal(cc.finish_times(), 0)
            assertion.equal(cc.trigger_times(), 0)
            assertion.is_true(cc.run())
            assertion.is_true(cc.finish())
            assertion.equal(cc.run_times(), 1)
            assertion.equal(cc.finish_times(), 1)
            assertion.equal(cc.trigger_times(), 1)
        Next

        Dim cc_rinne As New simple_count_case()
        Dim cc_wrapped As rinne_case_wrapper = rinne(cc_rinne, 2)
        assertion.is_true(cc_wrapped.prepare())
        assertion.is_true(cc_wrapped.run())
        assertion.is_true(cc_wrapped.finish())
        assertion.equal(cc_rinne.run_times(), 1)
        assertion.equal(cc_rinne.finish_times(), 1)
        assertion.equal(cc_rinne.trigger_times(), 1)

        Dim ec_case As New triggered_count_event_comb_case()
        For i As Int32 = 0 To 1
            assertion.is_true(ec_case.prepare())
            assertion.equal(ec_case.run_times(), 0)
            assertion.equal(ec_case.finish_times(), 0)
            assertion.equal(ec_case.trigger_times(), 0)
            assertion.is_true(async_sync(ec_case.create()))
            assertion.is_true(ec_case.finish())
            assertion.equal(ec_case.run_times(), 1)
            assertion.equal(ec_case.finish_times(), 1)
            assertion.equal(ec_case.trigger_times(), 1)
        Next

        Dim ec_rinne As New triggered_count_event_comb_case()
        Dim ec_wrapped As rinne_case_wrapper = rinne(ec_rinne, 2)
        assertion.is_true(ec_wrapped.prepare())
        assertion.is_true(ec_wrapped.run())
        assertion.is_true(ec_wrapped.finish())
        assertion.equal(ec_rinne.run_times(), 1)
        assertion.equal(ec_rinne.finish_times(), 1)
        assertion.equal(ec_rinne.trigger_times(), 1)
    End Sub

    Private Sub New()
    End Sub
End Class
