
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

    <test>
    Private Shared Sub extract_truncates_and_handles_negative_and_exact_roots()
        Dim u As UInt32 = 8UI
        Dim urem As UInt32 = 0UI
        assertion.is_false(uint_binary_calculator.instance.extract(u, 2UI, urem).has_error())
        assertion.equal(u, 2UI)
        assertion.equal(urem, 4UI)

        u = 3UI
        assertion.is_false(uint_binary_calculator.instance.extract(u, 2UI, urem).has_error())
        assertion.equal(u, 1UI)
        assertion.equal(urem, 2UI)

        u = 7UI
        assertion.is_false(uint_binary_calculator.instance.extract(u, 2UI, urem).has_error())
        assertion.equal(u, 2UI)
        assertion.equal(urem, 3UI)

        u = 64UI
        assertion.is_false(uint_binary_calculator.instance.extract(u, 3UI, urem).has_error())
        assertion.equal(u, 4UI)
        assertion.equal(urem, 0UI)

        u = 1000UI
        assertion.is_false(uint_binary_calculator.instance.extract(u, 3UI, urem).has_error())
        assertion.equal(u, 10UI)
        assertion.equal(urem, 0UI)

        u = max_uint32
        assertion.is_false(uint_binary_calculator.instance.extract(u, 2UI, urem).has_error())
        assertion.equal(u, 65535UI)
        assertion.equal(urem, 131070UI)

        u = 5UI
        assertion.equal(uint_binary_calculator.instance.extract(u, 0UI, urem),
                        calculator_error.divide_by_zero_error)

        Dim v As Int32 = 8
        Dim irem As Int32 = 0
        assertion.is_false(int_binary_calculator.instance.extract(v, 2, irem).has_error())
        assertion.equal(v, 2)
        assertion.equal(irem, 4)

        v = 3
        assertion.is_false(int_binary_calculator.instance.extract(v, 2, irem).has_error())
        assertion.equal(v, 1)
        assertion.equal(irem, 2)

        v = 64
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, irem).has_error())
        assertion.equal(v, 4)
        assertion.equal(irem, 0)

        v = 1000
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, irem).has_error())
        assertion.equal(v, 10)
        assertion.equal(irem, 0)

        v = -20
        assertion.is_false(int_binary_calculator.instance.extract(v, 3, irem).has_error())
        assertion.equal(v, -2)
        assertion.equal(irem, -12)

        v = min_int32
        assertion.is_false(int_binary_calculator.instance.extract(v, 1, irem).has_error())
        assertion.equal(v, min_int32)
        assertion.equal(irem, 0)

        v = 2
        assertion.is_false(int_binary_calculator.instance.extract(v, -1, irem).has_error())
        assertion.equal(v, 0)
        assertion.equal(irem, 2)

        v = -2
        assertion.is_false(int_binary_calculator.instance.extract(v, -3, irem).has_error())
        assertion.equal(v, 0)
        assertion.equal(irem, -2)

        v = 0
        assertion.is_false(int_binary_calculator.instance.extract(v, -1, irem).has_error())
        assertion.equal(v, 0)
        assertion.equal(irem, 0)

        v = 1
        assertion.is_false(int_binary_calculator.instance.extract(v, -2, irem).has_error())
        assertion.equal(v, 1)
        assertion.equal(irem, 0)

        v = -1
        assertion.is_false(int_binary_calculator.instance.extract(v, -3, irem).has_error())
        assertion.equal(v, -1)
        assertion.equal(irem, 0)

        v = -1
        assertion.equal(int_binary_calculator.instance.extract(v, -2, irem),
                        calculator_error.imaginary_number_error)

        v = -4
        assertion.equal(int_binary_calculator.instance.extract(v, 2, irem),
                        calculator_error.imaginary_number_error)

        v = 5
        assertion.equal(int_binary_calculator.instance.extract(v, 0, irem),
                        calculator_error.divide_by_zero_error)
    End Sub

    <test>
    Private Shared Sub power_zero_to_negative_returns_divide_by_zero()
        Dim v As Int32 = 0
        assertion.equal(int_binary_calculator.instance.power(v, -1),
                        calculator_error.divide_by_zero_error)
        assertion.equal(v, 0)

        v = 0
        assertion.equal(int_binary_calculator.instance.power(v, -2),
                        calculator_error.divide_by_zero_error)
        assertion.equal(v, 0)

        Dim r As expression_result(Of Int32) = (New int_expression()).execute("0^-1")
        assertion.is_true(r.has_error())
        assertion.is_false(r.has_result())
        assertion.equal(r.str(), math_expression.error_defination.divide_by_zero)

        v = 0
        assertion.is_false(int_binary_calculator.instance.power(v, 0).has_error())
        assertion.equal(v, 1)

        v = 0
        assertion.is_false(int_binary_calculator.instance.power(v, 3).has_error())
        assertion.equal(v, 0)

        v = 2
        assertion.is_false(int_binary_calculator.instance.power(v, -1).has_error())
        assertion.equal(v, 0)

        v = -1
        assertion.is_false(int_binary_calculator.instance.power(v, -2).has_error())
        assertion.equal(v, 1)

        v = -1
        assertion.is_false(int_binary_calculator.instance.power(v, -3).has_error())
        assertion.equal(v, -1)

        v = 2
        assertion.equal(int_binary_calculator.instance.power(v, 31),
                        calculator_error.overflow_error)

        v = -2
        assertion.is_false(int_binary_calculator.instance.power(v, 31).has_error())
        assertion.equal(v, min_int32)

        Dim u As UInt32 = 0UI
        assertion.is_false(uint_binary_calculator.instance.power(u, 0UI).has_error())
        assertion.equal(u, 1UI)

        u = 2UI
        assertion.equal(uint_binary_calculator.instance.power(u, 32UI),
                        calculator_error.overflow_error)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class expression_output_base_test
    Private Shared Sub assert_output_bases(Of T)(ByVal e As expression(Of T))
        For Each invalid As String In {"1+1.|0", "1+1.|1", "1+1.|63", "1+1.|99", "1+1.|255"}
            Dim r As expression_result(Of T) = e.execute(invalid)
            assertion.is_true(r.has_error(), invalid)
            assertion.is_true(r.parse_error, invalid)
            assertion.is_false(r.has_result(), invalid)
            assertion.equal(r.str(), "expression parsing error", invalid)
        Next

        Dim r2 As expression_result(Of T) = e.execute("10+5.|2")
        assertion.is_false(r2.has_error())
        assertion.is_true(r2.has_result())
        assertion.equal(r2.str(), "1111")

        Dim r16 As expression_result(Of T) = e.execute("10+5.|16")
        assertion.is_false(r16.has_error())
        assertion.is_true(r16.has_result())
        assertion.equal(r16.str(), "F")

        Dim r62 As expression_result(Of T) = e.execute("10+51.|62")
        assertion.is_false(r62.has_error())
        assertion.is_true(r62.has_result())
        assertion.equal(r62.str(), "z")
    End Sub

    <test>
    Private Shared Sub unsupported_output_base_returns_parse_error()
        assert_output_bases(New int_expression())
        assert_output_bases(New uint_expression())
        assert_output_bases(New big_int_expression())
        assert_output_bases(New big_uint_expression())
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class big_int_expression_test
    Private Shared Sub assert_cases(ByVal e As big_int_expression,
                                    ByVal cases(,) As String,
                                    ByVal has_error As Boolean,
                                    ByVal has_result As Boolean)
        For i As Int32 = 0 To array_size(cases) - 1
            Dim r As expression_result(Of big_int) = e.execute(cases(i, 0))
            assertion.equal(r.has_error(), has_error, cases(i, 0))
            assertion.equal(r.has_result(), has_result, cases(i, 0))
            assertion.equal(r.str(), cases(i, 1), cases(i, 0))
        Next
    End Sub

    <test>
    Private Shared Sub predefined_comparisons_and_large_integers()
        Dim e As New big_int_expression()
        assert_cases(e, math_expression.predefined_cases, False, True)
        assert_cases(e, math_expression.predefined_cases2, False, True)
        assert_cases(e, math_expression.failure_cases3, True, False)

        Dim extra(,) As String = {
            {"2 > 1", "-1"},
            {"2 >= 1", "-1"},
            {"1 >= 1", "-1"},
            {"1 <= 1", "-1"},
            {"2 < 1", "0"},
            {"2 <= 1", "0"},
            {"1 != 1", "0"},
            {"1 <> 1", "0"},
            {"100000000000000000000 + 23", "100000000000000000023"},
            {"100000000000000000000 < 100000000000000000001", "-1"},
            {"100000000000000000001 < 100000000000000000000", "0"},
            {"100000000000000000000 == 100000000000000000000", "-1"},
            {"100000000000000000000 != 100000000000000000001", "-1"},
            {"-100000000000000000001 < -100000000000000000000", "-1"}
        }
        assert_cases(e, extra, False, True)
    End Sub

    <test>
    Private Shared Sub power_zero_to_negative_returns_divide_by_zero()
        Dim b As New big_int(0)
        assertion.equal(big_int_binary_calculator.instance.power(b, New big_int(-1)),
                        calculator_error.divide_by_zero_error)
        assertion.equal(b, New big_int(0))

        b = New big_int(0)
        assertion.equal(big_int_binary_calculator.instance.power(b, New big_int(-2)),
                        calculator_error.divide_by_zero_error)
        assertion.equal(b, New big_int(0))

        b = New big_int(0)
        assertion.is_false(big_int_binary_calculator.instance.power(b, New big_int(0)).has_error())
        assertion.equal(b, New big_int(1))

        b = New big_int(0)
        assertion.is_false(big_int_binary_calculator.instance.power(b, New big_int(3)).has_error())
        assertion.equal(b, New big_int(0))

        Dim r As expression_result(Of big_int) = (New big_int_expression()).execute("0^-1")
        assertion.is_true(r.has_error())
        assertion.is_false(r.has_result())
        assertion.equal(r.str(), math_expression.error_defination.divide_by_zero)
    End Sub

    Private Sub New()
    End Sub
End Class
