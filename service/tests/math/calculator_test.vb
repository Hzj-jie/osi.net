
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.math

Public Class calculator_test
    Inherits [case]

    Private Shared Function run_cases(ByVal e As int_basic_expression,
                                      ByVal cases() As pair(Of String(), String),
                                      ByVal has_error As Boolean,
                                      ByVal has_result As Boolean) As Boolean
        assert(Not e Is Nothing)
        assert(Not isemptyarray(cases))
        For i As Int32 = 0 To array_size(cases) - 1
            assert(Not cases(i) Is Nothing)
            Dim r As expression_result(Of Int32) = e.execute(cases(i).first)
            assertion.equal(r.has_error(), has_error, strcat(cases(i).first))
            assertion.equal(r.has_result(), has_result, strcat(cases(i).first))
            assertion.equal(r.str(), cases(i).second, strcat(cases(i).first))
        Next
        Return True
    End Function

    Private Shared Function run_cases(ByVal e As int_basic_expression,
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

    Private Shared Function run_success_cases(ByVal e As int_basic_expression, ByVal cases(,) As String) As Boolean
        Return run_cases(e, cases, False, True)
    End Function

    Private Shared Function run_failure_cases(ByVal e As int_basic_expression, ByVal cases(,) As String) As Boolean
        Return run_cases(e, cases, True, False)
    End Function

    Private Shared Function run_failure_cases(ByVal e As int_basic_expression,
                                              ByVal cases() As pair(Of String(), String)) As Boolean
        Return run_cases(e, cases, True, False)
    End Function

    Private Shared Function predefined_case(ByVal e As int_basic_expression) As Boolean
        Return run_success_cases(e, math_expression.predefined_cases) AndAlso
               run_success_cases(e, {{"    200 +   300        ", "500"}})
    End Function

    Private Shared Function failure_case(ByVal e As int_basic_expression) As Boolean
        Return run_failure_cases(e, math_expression.failure_cases) AndAlso
               run_failure_cases(e, math_expression.failure_cases2) AndAlso
               run_failure_cases(e, {{"", math_expression.error_defination.parse_error},
                                     {"()", math_expression.error_defination.operand_mismatch},
                                     {"+", math_expression.error_defination.operand_mismatch},
                                     {"1 2", math_expression.error_defination.operand_mismatch},
                                     {"1 2 + 3", math_expression.error_defination.operand_mismatch},
                                     {"1 + 0 / + 3", math_expression.error_defination.operand_mismatch},
                                     {"1 + 0 /", math_expression.error_defination.operand_mismatch},
                                     {"1 + 0 / * 2", math_expression.error_defination.operand_mismatch},
                                     {"1 + 1 / 0", math_expression.error_defination.divide_by_zero},
                                     {"(1+)2", math_expression.error_defination.operand_mismatch},
                                     {"1(+2)", math_expression.error_defination.operand_mismatch},
                                     {"(1+)2*3", math_expression.error_defination.operand_mismatch},
                                     {"1+(2*)3", math_expression.error_defination.operand_mismatch},
                                     {"()1+2", math_expression.error_defination.operand_mismatch},
                                     {"1+()2", math_expression.error_defination.operand_mismatch},
                                     {"1+2()", math_expression.error_defination.operand_mismatch},
                                     {"1()", math_expression.error_defination.operand_mismatch},
                                     {"(1)2", math_expression.error_defination.operand_mismatch},
                                     {"1(2)", math_expression.error_defination.operand_mismatch},
                                     {"(1+1/0", math_expression.error_defination.bracket_mismatch}})
    End Function

    Private Shared Function empty_stack_case() As Boolean
        Dim c As New calculator(Of Int32)(int_binary_calculator.instance)
        Dim err As calculator_error = Nothing

        c.execute(err)
        assertion.equal(err, calculator_error.operand_mismatch_error)

        err = Nothing
        c.emplace(calculator(Of Int32).bracket.left, err)
        assertion.is_false(err.has_error())
        c.emplace(calculator(Of Int32).bracket.right, err)
        assertion.equal(err, calculator_error.operand_mismatch_error)
        c.execute(err)
        assertion.equal(err, calculator_error.operand_mismatch_error)

        err = Nothing
        c.emplace(calculator(Of Int32).operator.increment, err)
        assertion.equal(err, calculator_error.operand_mismatch_error)
        c.execute(err)
        assertion.equal(err, calculator_error.operand_mismatch_error)

        err = Nothing
        c.emplace(3, err)
        assertion.is_false(err.has_error())
        c.emplace(calculator(Of Int32).operator.increment, err)
        assertion.is_false(err.has_error())
        c.emplace(4, err)
        assertion.is_false(err.has_error())
        assertion.equal(c.execute(err), 7)
        assertion.is_false(err.has_error())
        Return True
    End Function

    Private Shared Function parser_overflow_preserves_output_case() As Boolean
        Dim iv As Int32 = 12345
        assertion.is_false(int_parser.instance.parse("2147483648", 10, iv))
        assertion.equal(iv, 12345)
        assertion.is_false(int_parser.instance.parse("-2147483649", 10, iv))
        assertion.equal(iv, 12345)
        assertion.is_false(int_parser.instance.parse("notanumber", 10, iv))
        assertion.equal(iv, 12345)
        assertion.is_true(int_parser.instance.parse("2147483647", 10, iv))
        assertion.equal(iv, Int32.MaxValue)
        assertion.is_true(int_parser.instance.parse("-2147483648", 10, iv))
        assertion.equal(iv, Int32.MinValue)

        Dim uv As UInt32 = 54321
        assertion.is_false(uint_parser.instance.parse("4294967296", 10, uv))
        assertion.equal(uv, CUInt(54321))
        assertion.is_false(uint_parser.instance.parse("-1", 10, uv))
        assertion.equal(uv, CUInt(54321))
        assertion.is_false(uint_parser.instance.parse("notanumber", 10, uv))
        assertion.equal(uv, CUInt(54321))
        assertion.is_true(uint_parser.instance.parse("0", 10, uv))
        assertion.equal(uv, CUInt(0))
        assertion.is_true(uint_parser.instance.parse("4294967295", 10, uv))
        assertion.equal(uv, UInt32.MaxValue)
        Return True
    End Function

    Private Shared Function emplace_clears_stale_error_case() As Boolean
        Dim c As New calculator(Of Int32)(int_binary_calculator.instance)
        Dim err As calculator_error = calculator_error.bracket_mismatch_error
        c.emplace(calculator(Of Int32).bracket.left, err)
        assertion.is_null(err)

        err = calculator_error.operand_mismatch_error
        c.emplace(2, err)
        assertion.is_null(err)

        ' Operator without triggering reduction
        err = calculator_error.bracket_mismatch_error
        c.emplace(calculator(Of Int32).operator.increment, err)
        assertion.is_null(err)

        err = calculator_error.operand_mismatch_error
        c.emplace(3, err)
        assertion.is_null(err)

        ' Operator triggering reduction (2 + 3 before +)
        err = calculator_error.bracket_mismatch_error
        c.emplace(calculator(Of Int32).operator.increment, err)
        assertion.is_null(err)

        err = calculator_error.operand_mismatch_error
        c.emplace(4, err)
        assertion.is_null(err)

        err = calculator_error.operand_mismatch_error
        c.emplace(calculator(Of Int32).bracket.right, err)
        assertion.is_null(err)

        err = calculator_error.operand_mismatch_error
        assertion.equal(c.execute(err), 9)
        assertion.is_null(err)
        Return True
    End Function

    Private Shared Function token_array_whitespace_and_immutability_case(ByVal e As int_basic_expression) As Boolean
        Dim ws_only() As String = {"   "}
        Dim r1 As expression_result(Of Int32) = e.execute(ws_only)
        assertion.is_true(r1.has_error())
        assertion.equal(r1.str(), math_expression.error_defination.parse_error)
        assertion.array_equal(ws_only, New String() {"   "})

        Dim ws_operand() As String = {"1", "+", "   "}
        Dim r2 As expression_result(Of Int32) = e.execute(ws_operand)
        assertion.is_true(r2.has_error())
        assertion.equal(r2.str(), math_expression.error_defination.parse_error)
        assertion.array_equal(ws_operand, New String() {"1", "+", "   "})

        Dim padded() As String = {"  1  ", "  +  ", "  2  "}
        Dim r3 As expression_result(Of Int32) = e.execute(padded)
        assertion.is_false(r3.has_error())
        assertion.is_true(r3.has_result())
        assertion.equal(r3.str(), "3")
        assertion.array_equal(padded, New String() {"  1  ", "  +  ", "  2  "})
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Dim e As New int_basic_expression()
        Return predefined_case(e) AndAlso
               failure_case(e) AndAlso
               empty_stack_case() AndAlso
               parser_overflow_preserves_output_case() AndAlso
               emplace_clears_stale_error_case() AndAlso
               token_array_whitespace_and_immutability_case(e)
    End Function
End Class
