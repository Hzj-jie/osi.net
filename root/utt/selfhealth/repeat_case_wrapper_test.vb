
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants

<attributes.test>
Public NotInheritable Class repeat_case_wrapper_test
    <attributes.test>
    Private Shared Sub nested_repeat_preserves_outer_current_and_round()
        Dim outer As repeat_case_wrapper = Nothing
        Dim inner As repeat_case_wrapper = Nothing
        Dim outer_rounds As UInt64 = uint64_0
        Dim inner_rounds As UInt64 = uint64_0

        inner = New repeat_case_wrapper(New delegate_case(Sub()
                                                              assertion.reference_equal(repeat_case_wrapper.current(),
                                                                                        inner)
                                                              assertion.equal(repeat_case_wrapper.current_round(),
                                                                              inner_rounds Mod CULng(3))
                                                              inner_rounds += uint64_1
                                                          End Sub),
                                        CULng(3))

        outer = New repeat_case_wrapper(New delegate_case(Sub()
                                                              assertion.reference_equal(repeat_case_wrapper.current(),
                                                                                        outer)
                                                              assertion.equal(repeat_case_wrapper.current_round(),
                                                                              outer_rounds)
                                                              assertion.is_true(inner.run())
                                                              assertion.reference_equal(repeat_case_wrapper.current(),
                                                                                        outer)
                                                              assertion.equal(repeat_case_wrapper.current_round(),
                                                                              outer_rounds)
                                                              outer_rounds += uint64_1
                                                          End Sub),
                                        CULng(4))

        assertion.is_true(outer.run())
        assertion.equal(outer_rounds, CULng(4))
        assertion.equal(inner_rounds, CULng(12))
    End Sub

    Private NotInheritable Class tracked_case
        Inherits [case]

        Public prepare_result As Boolean = True
        Public run_result As Boolean = True
        Public finish_result As Boolean = True
        Public throw_in_prepare As Boolean
        Public throw_in_run As Boolean
        Public prepares As Int32
        Public runs As Int32
        Public finishes As Int32

        Public Overrides Function prepare() As Boolean
            prepares += 1
            If throw_in_prepare Then
                Throw New InvalidOperationException("prepare failed")
            End If
            Return prepare_result
        End Function

        Public Overrides Function run() As Boolean
            runs += 1
            If throw_in_run Then
                Throw New InvalidOperationException("run failed")
            End If
            Return run_result
        End Function

        Public Overrides Function finish() As Boolean
            finishes += 1
            Return finish_result
        End Function
    End Class

    <attributes.test>
    Private Shared Sub rinne_calls_finish_when_run_fails_and_skips_when_prepare_fails()
        Dim run_fail As New tracked_case() With {.run_result = False}
        assertion.is_false((New rinne_case_wrapper(run_fail, 3)).run())
        assertion.equal(run_fail.prepares, 1)
        assertion.equal(run_fail.runs, 1)
        assertion.equal(run_fail.finishes, 1)

        Dim prepare_fail As New tracked_case() With {.prepare_result = False}
        assertion.is_false((New rinne_case_wrapper(prepare_fail, 3)).run())
        assertion.equal(prepare_fail.prepares, 1)
        assertion.equal(prepare_fail.runs, 0)
        assertion.equal(prepare_fail.finishes, 0)

        Dim finish_fail As New tracked_case() With {.finish_result = False}
        assertion.is_false((New rinne_case_wrapper(finish_fail, 3)).run())
        assertion.equal(finish_fail.prepares, 1)
        assertion.equal(finish_fail.runs, 1)
        assertion.equal(finish_fail.finishes, 1)

        Dim all_ok As New tracked_case()
        assertion.is_true((New rinne_case_wrapper(all_ok, 3)).run())
        assertion.equal(all_ok.prepares, 3)
        assertion.equal(all_ok.runs, 3)
        assertion.equal(all_ok.finishes, 3)
    End Sub

    <attributes.test>
    Private Shared Sub rinne_calls_finish_when_run_throws_and_skips_when_prepare_throws()
        Dim run_throw As New tracked_case() With {.throw_in_run = True}
        Dim run_threw As Boolean = False
        Try
            Call (New rinne_case_wrapper(run_throw, 3)).run()
        Catch ex As InvalidOperationException
            run_threw = True
        End Try
        assertion.is_true(run_threw)
        assertion.equal(run_throw.prepares, 1)
        assertion.equal(run_throw.runs, 1)
        assertion.equal(run_throw.finishes, 1)

        Dim prepare_throw As New tracked_case() With {.throw_in_prepare = True}
        Dim prepare_threw As Boolean = False
        Try
            Call (New rinne_case_wrapper(prepare_throw, 3)).run()
        Catch ex As InvalidOperationException
            prepare_threw = True
        End Try
        assertion.is_true(prepare_threw)
        assertion.equal(prepare_throw.prepares, 1)
        assertion.equal(prepare_throw.runs, 0)
        assertion.equal(prepare_throw.finishes, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
