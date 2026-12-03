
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
        assertion.equal(over_i64.as_int64(overflow), 0L)
        assertion.is_true(overflow)

        Dim max_u64 As New big_uint(max_uint64)
        assertion.is_false(max_u64.fit_int64())
        assertion.equal(max_u64.as_int64(overflow), max_int64)
        assertion.is_true(overflow)

        Dim three_limbs As New big_uint(max_uint64)
        three_limbs.add(uint32_1)
        assertion.is_false(three_limbs.fit_int64())
        assertion.equal(three_limbs.as_int64(overflow), 0L)
        assertion.is_true(overflow)

        Dim three_limbs_plus_5 As New big_uint(three_limbs)
        three_limbs_plus_5.add(5UI)
        assertion.is_false(three_limbs_plus_5.fit_int64())
        assertion.equal(three_limbs_plus_5.as_int64(overflow), 5L)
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

    <test>
    Private Shared Sub self_aliasing_divide_and_modulus()
        Dim dbz As Boolean = False
        Dim rem_u As big_uint = Nothing

        Dim u0 As New big_uint(0)
        u0.divide(u0, dbz, rem_u)
        assertion.is_true(dbz)
        u0.modulus(u0, dbz)
        assertion.is_true(dbz)

        Dim u1 As New big_uint(max_uint64)
        u1.divide(u1, dbz, rem_u)
        assertion.is_false(dbz)
        assertion.equal(u1, big_uint.one())
        assertion.equal(rem_u, big_uint.zero())

        Dim u2 As New big_uint(&H123456789ABCDEFUL)
        u2.modulus(u2, dbz)
        assertion.is_false(dbz)
        assertion.equal(u2, big_uint.zero())

        Dim u3 As New big_uint(&H123456789ABCDEFUL)
        u3.divide(u3, dbz, rem_u)
        assertion.is_false(dbz)
        assertion.equal(u3, big_uint.one())
        assertion.equal(rem_u, big_uint.zero())

        Dim rem_i As big_int = Nothing
        Dim i1 As New big_int(100000000000L)
        i1.divide(i1, dbz, rem_i)
        assertion.is_false(dbz)
        assertion.equal(i1, New big_int(1))
        assertion.equal(rem_i, New big_int(0))

        Dim i2 As New big_int(-100000000000L)
        i2.divide(i2, dbz, rem_i)
        assertion.is_false(dbz)
        assertion.equal(i2, New big_int(1))
        assertion.equal(rem_i, New big_int(0))

        Dim i3 As New big_int(100000000000L)
        i3.modulus(i3, dbz)
        assertion.is_false(dbz)
        assertion.equal(i3, New big_int(0))

        Dim i4 As New big_int(-100000000000L)
        i4.modulus(i4, dbz)
        assertion.is_false(dbz)
        assertion.equal(i4, New big_int(0))
    End Sub

    <test>
    Private Shared Sub replace_by_bytes_clears_last_limb()
        Dim check As Action(Of big_uint, Byte(), UInt64) =
            Sub(ByVal initial As big_uint, ByVal bytes() As Byte, ByVal expected As UInt64)
                Dim x As big_uint = initial.CloneT()
                x.replace_by(bytes)
                assertion.equal(x, New big_uint(expected))
            End Sub

        Dim single_limb As New big_uint(&H12345678UI)
        Dim multi_limb As New big_uint(&H123456789ABCDEF0UL)

        For Each initial As big_uint In {single_limb, multi_limb}
            check(initial, {&H0}, 0UL)
            check(initial, {&H1}, &H1UL)
            check(initial, {&H1, &H2}, &H201UL)
            check(initial, {&H1, &H2, &H3}, &H30201UL)
            check(initial, {&H1, &H2, &H3, &H4, &H5}, &H504030201UL)
            check(initial, {&H1, &H2, &H3, &H4, &H5, &H6}, &H60504030201UL)
            check(initial, {&H1, &H2, &H3, &H4, &H5, &H6, &H7}, &H7060504030201UL)
        Next
    End Sub

    <test>
    Private Shared Sub getbit_and_setbit_use_msb_indexing()
        Dim one As New big_uint(1)
        assertion.equal(one.bit_count(), 1UL)
        assertion.is_true(one.getbit(0))
        one.setbit(0, False)
        assertion.is_true(one.is_zero())
        assertion.equal(one.bit_count(), 0UL)

        Dim five As New big_uint(5)
        assertion.equal(five.bit_count(), 3UL)
        assertion.is_true(five.getbit(0))
        assertion.is_false(five.getbit(1))
        assertion.is_true(five.getbit(2))
        five.setbit(1, True)
        assertion.equal(five, New big_uint(7))
        five.setbit(0, False)
        assertion.equal(five, New big_uint(3))
        assertion.equal(five.bit_count(), 2UL)
        assertion.is_true(five.getbit(0))

        Dim multi As New big_uint((1UL << 35) + 5UL)
        assertion.equal(multi.bit_count(), 36UL)
        assertion.is_true(multi.getbit(0))
        assertion.is_false(multi.getbit(1))
        assertion.is_false(multi.getbit(32))
        assertion.is_true(multi.getbit(33))
        assertion.is_false(multi.getbit(34))
        assertion.is_true(multi.getbit(35))
        multi.setbit(34, True)
        assertion.equal(multi, New big_uint((1UL << 35) + 7UL))
        multi.setbit(0, False)
        assertion.equal(multi, New big_uint(7))
        assertion.equal(multi.bit_count(), 3UL)
        assertion.is_true(multi.getbit(0))

        Dim aligned As New big_uint(&H80000005UI)
        assertion.equal(aligned.bit_count(), 32UL)
        assertion.is_true(aligned.getbit(0))
        assertion.is_false(aligned.getbit(1))
        assertion.is_true(aligned.getbit(29))
        assertion.is_false(aligned.getbit(30))
        assertion.is_true(aligned.getbit(31))
        aligned.setbit(0, False)
        assertion.equal(aligned, New big_uint(5))
        assertion.equal(aligned.bit_count(), 3UL)
    End Sub

    <test>
    Private Shared Sub shift_overflow_clears_stale_flag_and_bounds_limbs()
        Dim overflow As Boolean = True
        Dim a As New big_uint(5)
        a.left_shift(Nothing, overflow)
        assertion.is_false(overflow)
        assertion.equal(a, New big_uint(5))

        overflow = True
        a.left_shift(big_uint.zero(), overflow)
        assertion.is_false(overflow)
        assertion.equal(a, New big_uint(5))

        overflow = True
        a.right_shift(Nothing, overflow)
        assertion.is_false(overflow)
        assertion.equal(a, New big_uint(5))

        overflow = True
        a.right_shift(big_uint.zero(), overflow)
        assertion.is_false(overflow)
        assertion.equal(a, New big_uint(5))

        Dim pow64 As New big_uint(max_uint64)
        pow64.add(uint32_1)

        overflow = True
        Dim z1 As big_uint = big_uint.zero()
        z1.left_shift(New big_uint(1UL << 37), overflow)
        assertion.is_false(overflow)
        assertion.is_true(z1.is_zero())

        overflow = True
        Dim z2 As big_uint = big_uint.zero()
        z2.left_shift(pow64, overflow)
        assertion.is_false(overflow)
        assertion.is_true(z2.is_zero())

        overflow = False
        Dim one1 As New big_uint(1)
        one1.left_shift(New big_uint(1UL << 37), overflow)
        assertion.is_true(overflow)
        assertion.equal(one1, big_uint.one())

        overflow = False
        Dim one2 As New big_uint(1)
        one2.left_shift(New big_uint(1UL << 36), overflow)
        assertion.is_true(overflow)
        assertion.equal(one2, big_uint.one())

        overflow = False
        Dim one3 As New big_uint(1)
        one3.left_shift(pow64, overflow)
        assertion.is_true(overflow)
        assertion.equal(one3, big_uint.one())

        overflow = False
        Dim five1 As New big_uint(5)
        five1.right_shift(pow64, overflow)
        assertion.is_true(overflow)
        assertion.equal(five1, New big_uint(5))

        overflow = True
        Dim five2 As New big_uint(5)
        five2.right_shift(New big_uint(1UL << 37), overflow)
        assertion.is_false(overflow)
        assertion.is_true(five2.is_zero())
    End Sub

    <test>
    Private Shared Sub parse_preserves_output_on_failure()
        Dim sentinel As New big_uint(42)
        Dim r As big_uint = sentinel

        For Each bad As String In {"123x", "1234567890123x", "12345678901234567890x", "abc"}
            assertion.is_false(big_uint.parse(bad, r), bad)
            assertion.reference_equal(r, sentinel, bad)
            assertion.equal(r, New big_uint(42), bad)
        Next

        assertion.is_false(big_uint.parse("10101010102", r, 2))
        assertion.reference_equal(r, sentinel)
        assertion.equal(r, New big_uint(42))

        assertion.is_false(big_uint.parse("123", r, 1))
        assertion.reference_equal(r, sentinel)
        assertion.is_false(big_uint.parse("123", r, max_uint8))
        assertion.reference_equal(r, sentinel)
        assertion.equal(r, New big_uint(42))

        assertion.is_true(big_uint.parse("12345678901234567890", r))
        assertion.equal(r.str(), "12345678901234567890")
    End Sub

    Private Shared Function from_limbs(ByVal ParamArray limbs() As UInt32) As big_uint
        Dim r As New big_uint()
        For i As Int32 = limbs.Length() - 1 To 0 Step -1
            r.left_shift(CUInt(32))
            r.add(limbs(i))
        Next
        Return r
    End Function

    <test>
    Private Shared Sub divide_and_modulus_compare_with_offset()
        Dim verify As Action(Of UInt32(), UInt32(), UInt32(), UInt32()) =
            Sub(ByVal a_limbs() As UInt32,
                ByVal b_limbs() As UInt32,
                ByVal expected_q_limbs() As UInt32,
                ByVal expected_r_limbs() As UInt32)
                Dim a As big_uint = from_limbs(a_limbs)
                Dim b As big_uint = from_limbs(b_limbs)
                Dim expected_q As big_uint = from_limbs(expected_q_limbs)
                Dim expected_r As big_uint = from_limbs(expected_r_limbs)

                Dim q As New big_uint(a)
                Dim rem_out As big_uint = Nothing
                assertion.reference_equal(q.divide(b, rem_out), q)
                assertion.equal(q, expected_q)
                assertion.equal(rem_out, expected_r)

                Dim reconstructed As New big_uint(q)
                reconstructed.multiply(b)
                reconstructed.add(rem_out)
                assertion.equal(reconstructed, a)

                Dim m As New big_uint(a)
                Dim div_zero As Boolean = True
                assertion.reference_equal(m.modulus(b, div_zero), m)
                assertion.is_false(div_zero)
                assertion.equal(m, expected_r)
            End Sub

        verify({100UI, 9UI, 5UI, 1UI}, {10UI, 5UI, 1UI}, {max_uint32}, {110UI, 4UI, 1UI})
        verify({0UI, 100UI, 5UI, 1UI}, {10UI, 5UI, 1UI}, {0UI, 1UI}, {0UI, 90UI})
    End Sub

    <test>
    Private Shared Sub setrbit_clear_at_huge_position_is_noop()
        Dim z As New big_uint()
        z.setrbit(1UL << 37, False)
        z.setrbit(max_uint64, False)
        assertion.is_true(z.is_zero())

        Dim nz As New big_uint(123456789UL)
        nz.setrbit(1UL << 37, False)
        nz.setrbit(max_uint64, False)
        assertion.equal(nz, New big_uint(123456789UL))
    End Sub

    <test>
    Private Shared Sub object_equals_and_compare_are_type_exact_and_symmetric()
        Dim five As New big_uint(5UI)
        Dim five2 As New big_uint(5UL)
        Dim six As New big_uint(6UI)
        Dim one As New big_uint(1UI)

        assertion.is_true(five.Equals(CObj(five2)))
        assertion.is_true(five2.Equals(CObj(five)))
        assertion.equal(five.CompareTo(CObj(five2)), 0)
        assertion.is_false(five.Equals(CObj(six)))
        assertion.less(five.CompareTo(CObj(six)), 0)
        assertion.is_false(five.Equals(Nothing))
        assertion.more(five.CompareTo(CObj(Nothing)), 0)

        For Each other As Object In New Object() {5UI, 5UL, New big_int(5), New big_udec(5UI), "5"}
            assertion.is_false(five.Equals(other))
            assertion.is_false(other.Equals(CObj(five)))
            assertion.more(five.CompareTo(other), 0)
        Next
        assertion.is_false(one.Equals(CObj(True)))
        assertion.is_false(CObj(True).Equals(CObj(one)))
        assertion.more(one.CompareTo(CObj(True)), 0)
    End Sub

    Private Sub New()
    End Sub
End Class
