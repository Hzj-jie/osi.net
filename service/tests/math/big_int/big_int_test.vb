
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

    Private Sub New()
    End Sub
End Class
