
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

    Private Sub New()
    End Sub
End Class
