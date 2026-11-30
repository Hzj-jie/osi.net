
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.root.formation
Imports osi.root.utils
Imports osi.service.math

Public Class expression_test
    Inherits [case]

    Private Shared Function run_cases(ByVal e As int_expression,
                                      ByVal cases(,) As String,
                                      ByVal has_error As Boolean,
                                      ByVal has_result As Boolean) As Boolean
        assert(Not e Is Nothing)
        assert(Not isemptyarray(cases))
        For i As Int32 = 0 To array_size(cases) - 1
            Dim r As expression_result(Of Int32) = e.execute(cases(i, 0))
            assertion.equal(r.has_error(), has_error, cases(i, 0))
            assertion.equal(r.has_result(), has_result, cases(i, 0))
            assertion.equal(r.str(), cases(i, 1), cases(i, 0))
        Next
        Return True
    End Function

    Private Shared Function run_success_cases(ByVal e As int_expression, ByVal cases(,) As String) As Boolean
        Return run_cases(e, cases, False, True)
    End Function

    Private Shared Function run_failure_cases(ByVal e As int_expression, ByVal cases(,) As String) As Boolean
        Return run_cases(e, cases, True, False)
    End Function

    Private Shared Function predefined_case(ByVal e As int_expression) As Boolean
        Return run_success_cases(e, math_expression.predefined_cases) AndAlso
               run_success_cases(e, math_expression.predefined_cases2)
    End Function

    Private Shared Function failure_case(ByVal e As int_expression) As Boolean
        Return run_failure_cases(e, math_expression.failure_cases3)
    End Function

    Public Overrides Function run() As Boolean
        Dim e As New int_expression()
        Return predefined_case(e) AndAlso
               failure_case(e)
    End Function
End Class

<test>
Public NotInheritable Class binary_calculator_test
    <test>
    Private Shared Sub uint_comparisons_do_not_overflow()
        Dim u As UInt32 = 5UI
        assertion.is_false(uint_binary_calculator.instance.equal(u, 5UI).has_error())
        assertion.equal(u, 1UI)
        u = 5UI
        assertion.is_false(uint_binary_calculator.instance.equal(u, 6UI).has_error())
        assertion.equal(u, 0UI)

        u = 5UI
        assertion.is_false(uint_binary_calculator.instance.not_equal(u, 6UI).has_error())
        assertion.equal(u, 1UI)
        u = 5UI
        assertion.is_false(uint_binary_calculator.instance.not_equal(u, 5UI).has_error())
        assertion.equal(u, 0UI)

        u = 1UI
        assertion.is_false(uint_binary_calculator.instance.less(u, 2UI).has_error())
        assertion.equal(u, 1UI)
        u = 2UI
        assertion.is_false(uint_binary_calculator.instance.less(u, 1UI).has_error())
        assertion.equal(u, 0UI)

        u = 2UI
        assertion.is_false(uint_binary_calculator.instance.less_or_equal(u, 2UI).has_error())
        assertion.equal(u, 1UI)
        u = 3UI
        assertion.is_false(uint_binary_calculator.instance.less_or_equal(u, 2UI).has_error())
        assertion.equal(u, 0UI)

        u = 2UI
        assertion.is_false(uint_binary_calculator.instance.more(u, 1UI).has_error())
        assertion.equal(u, 1UI)
        u = 1UI
        assertion.is_false(uint_binary_calculator.instance.more(u, 2UI).has_error())
        assertion.equal(u, 0UI)

        u = 2UI
        assertion.is_false(uint_binary_calculator.instance.more_or_equal(u, 2UI).has_error())
        assertion.equal(u, 1UI)
        u = 1UI
        assertion.is_false(uint_binary_calculator.instance.more_or_equal(u, 2UI).has_error())
        assertion.equal(u, 0UI)
    End Sub

    <test>
    Private Shared Sub int_min_divide_and_mod_negative_one_overflow()
        Dim v As Int32 = min_int32
        Dim rem_v As Int32 = 0
        assertion.equal(int_binary_calculator.instance.divide(v, -1, rem_v),
                        calculator_error.overflow_error)

        v = min_int32
        assertion.equal(int_binary_calculator.instance.mod(v, -1),
                        calculator_error.overflow_error)
    End Sub

    <test>
    Private Shared Sub int_extract_negative_odd_roots()
        Dim v As Int32 = -8
        Dim rem_v As Int32 = 0
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, rem_v).has_error())
        assertion.equal(v, -2)
        assertion.equal(rem_v, 0)

        v = -27
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, rem_v).has_error())
        assertion.equal(v, -3)
        assertion.equal(rem_v, 0)

        v = -10
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, rem_v).has_error())
        assertion.equal(v, -2)
        assertion.equal(rem_v, -2)

        v = min_int32
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, rem_v).has_error())
        assertion.equal(v, -1290)
        assertion.equal(rem_v, -794648)

        v = -8
        assertion.equal(int_binary_calculator.instance.extract(v, 2, rem_v),
                        calculator_error.imaginary_number_error)

        v = 8
        assertion.equal(int_binary_calculator.instance.extract(v, 0, rem_v),
                        calculator_error.divide_by_zero_error)

        Dim expr As New int_expression()
        Dim r1 As expression_result(Of Int32) = expr.execute("-8/_3")
        assertion.is_false(r1.has_error())
        assertion.equal(r1.str(), "-2")
        Dim r2 As expression_result(Of Int32) = expr.execute("-27/_3")
        assertion.is_false(r2.has_error())
        assertion.equal(r2.str(), "-3")
    End Sub

    Private Sub New()
    End Sub
End Class
