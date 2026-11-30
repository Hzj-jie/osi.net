
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

Public NotInheritable Class big_uint_test
    Inherits chained_case_wrapper

    Public Sub New()
        'the following tests depend on the previous ones
        MyBase.New(New big_uint_predefined_case(),
                   big_uint_add_sub_multiply_case.create_case(),
                   big_uint_shift_case.create_case(),
                   big_uint_left_shift_multiply_case.create_case(),
                   big_uint_right_shift_divide_case.create_case(),
                   big_uint_divide_multiply_case.create_case(),
                   big_uint_power_divide_case.create_case(),
                   big_uint_power_extract_case.create_case(),
                   big_uint_str_case.create_case(),
                   big_uint_bytes_case.create_case(),
                   big_uint_factorial_divide_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_add_sub_multiply_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_add_sub_multiply_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_shift_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_shift_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_left_shift_multiply_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_left_shift_multiply_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_divide_multiply_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_divide_multiply_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_right_shift_divide_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_right_shift_divide_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_power_divide_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_power_divide_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_power_extract_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_power_extract_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_str_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_str_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_bytes_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_bytes_case.create_case())
    End Sub
End Class

Public NotInheritable Class big_uint_add_sub_multiply_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_add_sub_multiply_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_shift_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_shift_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_left_shift_multiply_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_left_shift_multiply_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_divide_multiply_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_divide_multiply_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_right_shift_divide_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_right_shift_divide_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_power_divide_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_power_divide_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_power_extract_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_power_extract_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_str_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_str_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_bytes_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_bytes_case.create_case(100))
    End Sub
End Class

Public NotInheritable Class big_uint_predefined_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(New big_uint_predefined_case())
    End Sub
End Class

Public NotInheritable Class big_uint_factorial_divide_specific_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(big_uint_factorial_divide_case.create_case(100))
    End Sub
End Class

<test>
Public NotInheritable Class big_uint_cast_test
    <test>
    Private Shared Sub fit_and_as_int64()
        Dim overflow As Boolean = False

        Dim z As big_uint = big_uint.zero()
        assertion.is_true(z.fit_int64())
        assertion.equal(z.as_int64(overflow), 0L)
        assertion.is_false(overflow)

        Dim one_limb As New big_uint(max_uint32)
        assertion.is_true(one_limb.fit_int64())
        assertion.equal(one_limb.as_int64(overflow), CLng(max_uint32))
        assertion.is_false(overflow)

        Dim shrunk As New big_uint(CULng(max_int64) + 2UL)
        assertion.is_false(shrunk.fit_int64())
        shrunk.sub(New big_uint(CULng(max_int64) + 1UL))
        assertion.is_true(shrunk.fit_int64())
        assertion.equal(shrunk.as_int64(overflow), 1L)
        assertion.is_false(overflow)

        Dim max_i64 As New big_uint(CULng(max_int64))
        assertion.is_true(max_i64.fit_int64())
        assertion.equal(max_i64.as_int64(overflow), max_int64)
        assertion.is_false(overflow)

        Dim over_i64 As New big_uint(CULng(max_int64) + 1UL)
        assertion.is_false(over_i64.fit_int64())
        over_i64.as_int64(overflow)
        assertion.is_true(overflow)

        Dim max_u64 As New big_uint(max_uint64)
        assertion.is_false(max_u64.fit_int64())
        max_u64.as_int64(overflow)
        assertion.is_true(overflow)

        Dim three_limbs As New big_uint(max_uint64)
        three_limbs.add(uint32_1)
        assertion.is_false(three_limbs.fit_int64())
        three_limbs.as_int64(overflow)
        assertion.is_true(overflow)
    End Sub

    <test>
    Private Shared Sub shift_min_int32_does_not_overflow()
        Dim a As New big_uint(12345)
        a.left_shift(min_int32)
        assertion.is_true(a.is_zero())

        Dim b As New big_uint(0)
        b.right_shift(min_int32)
        assertion.is_true(b.is_zero())

        Dim c As New big_int(12345)
        c.left_shift(min_int32)
        assertion.is_true(c.is_zero())

        Dim d As New big_int(0)
        d.right_shift(min_int32)
        assertion.is_true(d.is_zero())
    End Sub

    <test>
    Private Shared Sub self_aliasing_multiply()
        Dim u1 As New big_uint(12345)
        u1.multiply(u1)
        assertion.equal(u1, New big_uint(12345UL * 12345UL))

        Dim u2 As New big_uint(max_uint64)
        Dim u2_expected As big_uint = u2.CloneT().multiply(u2.CloneT())
        u2.multiply(u2)
        assertion.equal(u2, u2_expected)

        Dim i1 As New big_int(12345)
        i1.multiply(i1)
        assertion.equal(i1, New big_int(12345L * 12345L))

        Dim i2 As New big_int(-12345)
        i2.multiply(i2)
        assertion.equal(i2, New big_int(12345L * 12345L))

        Dim i3 As New big_int(-100000000000L)
        Dim i3_expected As big_int = i3.CloneT().multiply(i3.CloneT())
        i3.multiply(i3)
        assertion.equal(i3, i3_expected)

        Dim q As big_udec = big_udec.fraction(3, 2)
        q.power_2()
        assertion.equal(q, big_udec.fraction(9, 4))
    End Sub

    Private Sub New()
    End Sub
End Class
