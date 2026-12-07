
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Numerics
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

Public NotInheritable Class big_int_test
    Inherits chained_case_wrapper

    Public Sub New()
        'the following tests depend on the previous ones
        MyBase.New(big_int_add_sub_multiply_case.create_case(),
                   big_int_shift_case.create_case(),
                   big_int_left_shift_multiply_case.create_case(),
                   big_int_right_shift_divide_case.create_case(),
                   big_int_divide_multiply_case.create_case(),
                   big_int_power_divide_case.create_case(),
                   big_int_power_extract_case.create_case(),
                   big_int_str_case.create_case(),
                   big_int_bytes_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_add_sub_multiply_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_add_sub_multiply_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_shift_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_shift_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_left_shift_multiply_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_left_shift_multiply_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_right_shift_divide_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_right_shift_divide_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_divide_multiply_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_divide_multiply_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_power_divide_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_power_divide_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_power_extract_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_power_extract_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_str_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_str_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_int_bytes_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_int_bytes_case.create_case())
    End Sub
End Class

<test>
Public NotInheritable Class big_int_other_tests
    <test>
    Private Shared Sub power_1()
        Dim i As big_int = big_int.random()
        assertion.equal(i ^ 1, i)
    End Sub

    <command_line_specified>
    <test>
    Private Shared Sub power_7_7()
        Dim i As New big_int(7)
        For j As Int32 = 0 To 7 - 1
            i = i ^ 7
        Next
    End Sub

    <command_line_specified>
    <test>
    Private Shared Sub BigInteger_power_7_7()
        Dim i As New BigInteger(7)
        For j As Int32 = 0 To 7 - 1
            i = BigInteger.Pow(i, 7)
        Next
    End Sub

    <test>
    Private Shared Sub divide()
        Dim a As big_int = Nothing
        Dim b As big_int = Nothing
        a = New big_int(100)
        a.multiply(New big_uint(max_uint32))
        b = New big_int(3)
        b.multiply(New big_uint(max_uint32))
        assertion.equal(a \ b, New big_int(33))
        assertion.equal(a Mod b, New big_int(1).multiply(New big_uint(max_uint32)))
    End Sub

    <test>
    Private Shared Sub as_int32_boundaries()
        Dim overflow As Boolean = False

        Dim min_i32 As New big_int(min_int32)
        assertion.equal(min_i32.as_int32(overflow), min_int32)
        assertion.is_false(overflow)

        Dim below_min As big_int = New big_int(min_int32) - New big_int(1)
        below_min.as_int32(overflow)
        assertion.is_true(overflow)

        Dim min_plus_one As New big_int(min_int32 + 1)
        assertion.equal(min_plus_one.as_int32(overflow), min_int32 + 1)
        assertion.is_false(overflow)

        Dim zero_val As New big_int(0)
        assertion.equal(zero_val.as_int32(overflow), 0)
        assertion.is_false(overflow)

        Dim max_i32 As New big_int(max_int32)
        assertion.equal(max_i32.as_int32(overflow), max_int32)
        assertion.is_false(overflow)

        Dim above_max As big_int = New big_int(max_int32) + New big_int(1)
        above_max.as_int32(overflow)
        assertion.is_true(overflow)

        Dim large_neg As New big_int(min_int64)
        large_neg.as_int32(overflow)
        assertion.is_true(overflow)
    End Sub

    Private Shared Sub assert_valid_zero(ByVal x As big_int)
        assertion.is_true(x.is_zero())
        assertion.equal(x.str(), "0")
        assertion.is_true(x.equal(big_int.zero()))
        assertion.equal(x.compare(big_int.zero()), 0)
    End Sub

    <test>
    Private Shared Sub negative_shift_to_zero_normalizes_sign()
        assert_valid_zero(New big_int(-1) >> 1)
        assert_valid_zero((New big_int(-1)).right_shift(1))
        assert_valid_zero((New big_int(-1)).right_shift(uint64_1))
        assert_valid_zero((New big_int(-1)).left_shift(-1))
        assert_valid_zero((New big_int(-12345)).left_shift(min_int32))
        assert_valid_zero((New big_int(-12345)).right_shift(New big_uint(100)))
    End Sub

    <test>
    Private Shared Sub shift_overflow_handles_stale_flag_negative_and_huge_counts()
        Dim overflow As Boolean = True
        Dim x As New big_int(5)
        x.left_shift(CType(Nothing, big_int), overflow)
        assertion.is_false(overflow)
        assertion.equal(x, New big_int(5))

        overflow = True
        x.left_shift(CType(Nothing, big_uint), overflow)
        assertion.is_false(overflow)

        overflow = True
        x.left_shift(big_int.zero(), overflow)
        assertion.is_false(overflow)

        overflow = True
        x.right_shift(CType(Nothing, big_int), overflow)
        assertion.is_false(overflow)

        overflow = True
        x.right_shift(CType(Nothing, big_uint), overflow)
        assertion.is_false(overflow)

        overflow = True
        x.right_shift(big_int.zero(), overflow)
        assertion.is_false(overflow)

        Dim pow64_u As New big_uint(max_uint64)
        pow64_u.add(uint32_1)
        Dim pow64_i As New big_int(pow64_u)

        overflow = True
        Dim z1 As big_int = big_int.zero()
        z1.left_shift(New big_int(1UL << 37), overflow)
        assertion.is_false(overflow)
        assert_valid_zero(z1)

        overflow = True
        Dim z2 As big_int = big_int.zero()
        z2.left_shift(pow64_i, overflow)
        assertion.is_false(overflow)
        assert_valid_zero(z2)

        overflow = False
        Dim pos1 As New big_int(1)
        pos1.left_shift(New big_int(1UL << 37), overflow)
        assertion.is_true(overflow)
        assertion.equal(pos1, New big_int(1))

        overflow = False
        Dim neg1 As New big_int(-1)
        neg1.left_shift(New big_uint(1UL << 36), overflow)
        assertion.is_true(overflow)
        assertion.equal(neg1, New big_int(-1))

        overflow = False
        Dim neg_shift_l As New big_int(5)
        neg_shift_l.left_shift(New big_int(-1), overflow)
        assertion.is_true(overflow)
        assertion.equal(neg_shift_l, New big_int(5))

        overflow = False
        Dim neg_shift_r As New big_int(5)
        neg_shift_r.right_shift(New big_int(-1), overflow)
        assertion.is_true(overflow)
        assertion.equal(neg_shift_r, New big_int(5))

        overflow = True
        Dim neg5_a As New big_int(-5)
        neg5_a.right_shift(New big_int(10), overflow)
        assertion.is_false(overflow)
        assert_valid_zero(neg5_a)

        overflow = True
        Dim neg5_b As New big_int(-5)
        neg5_b.right_shift(New big_uint(10), overflow)
        assertion.is_false(overflow)
        assert_valid_zero(neg5_b)
    End Sub

    <test>
    Private Shared Sub parse_sign_and_whitespace()
        Dim r As big_int = Nothing
        assertion.is_true(big_int.parse(" -5", r))
        assertion.equal(r, New big_int(-5))
        assertion.is_true(big_int.parse(" +5 ", r))
        assertion.equal(r, New big_int(5))
        assertion.is_true(big_int.parse("-0", r))
        assert_valid_zero(r)
        assertion.is_true(big_int.parse("+0", r))
        assert_valid_zero(r)
        assertion.is_true(big_int.parse("", r))
        assert_valid_zero(r)
        assertion.is_true(big_int.parse("   ", r))
        assert_valid_zero(r)
        assertion.is_true(big_int.parse(Nothing, r))
        assert_valid_zero(r)

        Dim sentinel As New big_int(42)
        r = sentinel
        For Each bad As String In {"-", "+", " - ", "-   ", "+   ", "- 5", "+ 5", " - 5 ", "--5", "+-5"}
            assertion.is_false(big_int.parse(bad, r), bad)
            assertion.reference_equal(r, sentinel, bad)
            assertion.equal(r, New big_int(42), bad)
        Next
    End Sub

    <test>
    Private Shared Sub object_equals_and_compare_are_type_exact_and_symmetric()
        Dim five As New big_int(5)
        Dim five2 As New big_int(5L)
        Dim six As New big_int(6)

        assertion.is_true(five.Equals(CObj(five2)))
        assertion.is_true(five2.Equals(CObj(five)))
        assertion.equal(five.CompareTo(CObj(five2)), 0)
        assertion.is_false(five.Equals(CObj(six)))
        assertion.less(five.CompareTo(CObj(six)), 0)
        assertion.is_false(five.Equals(Nothing))
        assertion.more(five.CompareTo(CObj(Nothing)), 0)

        For Each other As Object In New Object() {5, 5L, 5UI, 5UL, New big_uint(5UI), New big_udec(5UI), New big_dec(5), "5"}
            assertion.is_false(five.Equals(other))
            assertion.is_false(other.Equals(CObj(five)))
            assertion.more(five.CompareTo(other), 0)
        Next

        assertion.equal(five.CompareTo(New big_uint(5UI)), 0)
        assertion.less(five.CompareTo(New big_uint(6UI)), 0)
    End Sub

    <test>
    Private Shared Sub replace_by_boolean_and_ctype_match_vb_semantics()
        For Each seed As Int32 In New Int32() {12345, -12345, 0}
            Dim t As New big_int(seed)
            t.replace_by(True)
            assertion.is_true(t.is_negative_one())
            assertion.equal(t, New big_int(-1))
            assertion.equal(t.str(), "-1")

            Dim f As New big_int(seed)
            f.replace_by(False)
            assert_valid_zero(f)
        Next

        Dim ct As big_int = CType(True, big_int)
        assertion.is_true(ct.is_negative_one())
        assertion.equal(ct, New big_int(-1))
        assertion.equal(ct.str(), "-1")

        Dim cf As big_int = CType(False, big_int)
        assert_valid_zero(cf)
    End Sub

    <test>
    Private Shared Sub str_returns_nothing_for_unsupported_bases()
        For Each b As Byte In New Byte() {CByte(0), CByte(1), CByte(63), CByte(255)}
            For Each v As big_int In New big_int() {New big_int(5), New big_int(-5), New big_int(0)}
                assertion.is_null(v.str(b))
                assertion.is_null(v.str(b, True))
            Next
        Next
        assertion.is_null(int_outputter.instance.output(-5, CByte(0)))
        assertion.is_null(big_int_outputter.instance.output(New big_int(-5), CByte(0)))
        assertion.equal((New big_int(5)).str(10, True), "+5")
        assertion.equal((New big_int(0)).str(10, True), "+0")
        assertion.equal((New big_int(-5)).str(10, True), "-5")
    End Sub

    <test>
    Private Shared Sub power_zero_to_negative_reports_divide_by_zero()
        Dim dbz As Boolean = False
        Dim z1 As New big_int(0)
        z1.power(New big_int(-1), dbz)
        assertion.is_true(dbz)
        assert_valid_zero(z1)

        dbz = False
        Dim z2 As New big_int(0)
        z2.power(New big_int(-2), dbz)
        assertion.is_true(dbz)
        assert_valid_zero(z2)

        dbz = True
        Dim z0 As New big_int(0)
        z0.power(New big_int(0), dbz)
        assertion.is_false(dbz)
        assertion.equal(z0, New big_int(1))

        dbz = True
        Dim zn As New big_int(0)
        zn.power(CType(Nothing, big_int), dbz)
        assertion.is_false(dbz)
        assertion.equal(zn, New big_int(1))

        dbz = True
        Dim z3 As New big_int(0)
        z3.power(New big_int(3), dbz)
        assertion.is_false(dbz)
        assert_valid_zero(z3)

        dbz = True
        Dim neg2 As New big_int(-2)
        neg2.power(New big_int(-1), dbz)
        assertion.is_false(dbz)
        assert_valid_zero(neg2)

        dbz = True
        Dim neg1_even As New big_int(-1)
        neg1_even.power(New big_int(-2), dbz)
        assertion.is_false(dbz)
        assertion.equal(neg1_even, New big_int(1))

        dbz = True
        Dim neg1_odd As New big_int(-1)
        neg1_odd.power(New big_int(-3), dbz)
        assertion.is_false(dbz)
        assertion.equal(neg1_odd, New big_int(-1))

        assertion.is_not_null(assertion.catch_thrown(Of DivideByZeroException)(
            Sub()
                Dim unused As big_int = New big_int(0) ^ New big_int(-1)
            End Sub))
        assertion.is_true(assertion.death(Sub()
                                              big_int.zero().assert_power(New big_int(-1))
                                          End Sub))
        assertion.equal((New big_int(2)).assert_power(New big_int(3)), New big_int(8))
    End Sub

    Private Sub New()
    End Sub
End Class
