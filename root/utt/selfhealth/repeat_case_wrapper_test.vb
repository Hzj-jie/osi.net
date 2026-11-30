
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

    Private Sub New()
    End Sub
End Class
