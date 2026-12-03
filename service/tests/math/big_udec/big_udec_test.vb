
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_udec_test
    <test>
    Private Shared Sub copy_constructor_and_big_dec_add()
        Dim src As big_udec = big_udec.fraction(3, 4)
        Dim copy As New big_udec(src)
        assertion.equal(copy, src)
        copy.add(big_udec.one())
        assertion.equal(src, big_udec.fraction(3, 4))
        assertion.equal(copy, big_udec.fraction(7, 4))

        Dim a As New big_dec(2)
        a.add(New big_dec(-5))
        assertion.equal(a.str(), "-3")
    End Sub

    <test>
    Private Shared Sub sub_from_zero_does_not_mutate_rhs()
        Dim z As big_udec = big_udec.zero()
        Dim rhs As big_udec = big_udec.fraction(7, 3)
        Dim overflow As Boolean = False
        z.sub(rhs, overflow)
        assertion.is_true(overflow)
        assertion.equal(z, big_udec.fraction(2, 3))
        assertion.equal(rhs, big_udec.fraction(7, 3))
    End Sub

    <test>
    Private Shared Sub dec_part_does_not_alias_denominator()
        Dim orig As big_udec = big_udec.fraction(7, 4)
        Dim dec As big_udec = orig.dec_part()
        assertion.equal(dec, big_udec.fraction(3, 4))
        dec.add(big_udec.fraction(1, 5))
        assertion.equal(orig, big_udec.fraction(7, 4))
        assertion.equal(dec, big_udec.fraction(19, 20))
    End Sub

    <test>
    Private Shared Sub replace_by_bytes_rejects_zero_denominator()
        Dim target As big_udec = big_udec.fraction(3, 4)
        Dim empty_den() As Byte = array_concat(uint32_bytes(CUInt(4)), uint32_bytes(CUInt(5)))
        assertion.is_false(target.replace_by(empty_den))
        assertion.equal(target, big_udec.fraction(3, 4))

        Dim zero_den() As Byte = array_concat(uint32_bytes(CUInt(4)),
                                              uint32_bytes(CUInt(5)),
                                              New Byte() {0, 0, 0, 0})
        assertion.is_false(target.replace_by(zero_den))
        assertion.equal(target, big_udec.fraction(3, 4))
    End Sub

    <test>
    Private Shared Sub move_preserves_valid_zero_denominator()
        assertion.is_null(big_udec.move(Nothing))
        assertion.is_null(big_dec.move(Nothing))

        Dim u As big_udec = big_udec.fraction(3, 4)
        Dim moved_u As big_udec = big_udec.move(u)
        assertion.equal(moved_u, big_udec.fraction(3, 4))
        assertion.is_true(u.is_zero())
        assertion.equal(u.str(), "0")
        assertion.equal(u.compare(big_udec.zero()), 0)
        assertion.equal(u, big_udec.zero())
        u.add(big_udec.one())
        assertion.equal(u, big_udec.one())

        Dim s As big_dec = big_dec.parse("-0.75")
        Dim moved_s As big_dec = big_dec.move(s)
        assertion.equal(moved_s, big_dec.parse("-0.75"))
        assertion.is_true(s.is_zero())
        assertion.is_true(s.not_negative())
        assertion.equal(s.str(), "0")
        assertion.equal(s.compare(big_dec.zero()), 0)
        assertion.equal(s, big_dec.zero())
        s.add(big_dec.one())
        assertion.equal(s, big_dec.one())
    End Sub

    <test>
    Private Shared Sub get_hash_code_reduces_fraction()
        Dim a As big_udec = big_udec.parse("1.5")
        Dim b As New big_udec(1.5)
        Dim c As big_udec = big_udec.fraction(6, 4)
        Dim d As big_udec = big_udec.fraction(9, 6)
        Dim e As big_udec = big_udec.fraction(3, 2)
        assertion.equal(a, b)
        assertion.equal(a.GetHashCode(), b.GetHashCode())
        assertion.equal(c.GetHashCode(), e.GetHashCode())
        assertion.equal(d.GetHashCode(), e.GetHashCode())

        Dim um As New unordered_map(Of big_udec, Int32)()
        um.emplace(big_udec.parse("1.5"), 42)
        assertion.is_true(um.find(New big_udec(1.5)) <> um.end())
        assertion.equal(um(New big_udec(1.5)), 42)
        assertion.is_true(um.find(big_udec.fraction(9, 6)) <> um.end())
        assertion.equal(um(big_udec.fraction(9, 6)), 42)
        assertion.is_true(um.find(big_udec.fraction(6, 4)) <> um.end())
        assertion.equal(um(big_udec.fraction(6, 4)), 42)

        Dim da As big_dec = big_dec.parse("-1.5")
        Dim db As big_dec = (New big_dec(big_udec.fraction(9, 6))).set_negative()
        assertion.equal(da, db)
        assertion.equal(da.GetHashCode(), db.GetHashCode())

        Dim dm As New unordered_map(Of big_dec, Int32)()
        dm.emplace(big_dec.parse("-1.5"), 7)
        assertion.is_true(dm.find((New big_dec(big_udec.fraction(9, 6))).set_negative()) <> dm.end())
        assertion.equal(dm((New big_dec(big_udec.fraction(9, 6))).set_negative()), 7)
        dm.emplace(big_dec.parse("1.5"), 9)
        assertion.is_true(dm.find(New big_dec(New big_udec(1.5))) <> dm.end())
        assertion.equal(dm(New big_dec(New big_udec(1.5))), 9)
    End Sub

    <test>
    Private Shared Sub self_aliasing_power_and_extract()
        For Each sample As big_udec In {big_udec.fraction(3, 2), big_udec.fraction(5, 3), big_udec.fraction(2, 3)}
            Dim expected_power As big_udec = sample.CloneT().power(sample)
            Dim actual_power As big_udec = sample.CloneT()
            actual_power.power(actual_power)
            assertion.equal(actual_power, expected_power)

            Dim dbz_expected As Boolean = False
            Dim expected_extract As big_udec = sample.CloneT().extract(sample, dbz_expected)
            assertion.is_false(dbz_expected)
            Dim dbz_actual As Boolean = False
            Dim actual_extract As big_udec = sample.CloneT()
            actual_extract.extract(actual_extract, dbz_actual)
            assertion.is_false(dbz_actual)
            assertion.equal(actual_extract, expected_extract)
        Next

        Dim z1 As big_udec = big_udec.zero()
        z1.power(z1)
        assertion.equal(z1, big_udec.one())

        Dim z2 As big_udec = big_udec.zero()
        Dim dbz As Boolean = False
        z2.extract(z2, dbz)
        assertion.is_true(dbz)
    End Sub

    <test>
    Private Shared Sub replace_by_decimal_exact_and_large_values()
        assertion.equal(New big_udec(0D), big_udec.zero())
        assertion.equal(New big_udec(0.00D), big_udec.zero())

        Dim tenth As New big_udec(0.1D)
        assertion.equal(tenth, big_udec.fraction(1, 10))
        assertion.equal(tenth, big_udec.parse("0.1"))
        assertion.equal(tenth.str(), "0.1")

        Dim large_frac As New big_udec(1000000000000000000.1D)
        assertion.equal(large_frac, big_udec.parse("1000000000000000000.1"))
        assertion.equal(large_frac.str(), "1000000000000000000.1")

        Dim max_d As New big_udec(Decimal.MaxValue)
        assertion.equal(max_d, big_udec.parse(Decimal.MaxValue.ToString()))
        assertion.equal(max_d.str(), Decimal.MaxValue.ToString())

        Dim tiny As New big_udec(0.0000000000000000000000000001D)
        assertion.equal(tiny, big_udec.parse("0.0000000000000000000000000001"))

        Dim target As big_udec = big_udec.fraction(7, 3)
        target.replace_by(0D)
        assertion.is_true(target.is_zero())
        target.replace_by(0.1D)
        assertion.equal(target, big_udec.fraction(1, 10))
        target.replace_by(Decimal.MaxValue)
        assertion.equal(target, big_udec.parse(Decimal.MaxValue.ToString()))
    End Sub

    <test>
    Private Shared Sub fraction_handles_min_int32_and_min_int64()
        Dim o As big_udec = Nothing
        Dim abs_min32 As UInt32 = CUInt(1UL << 31)
        Dim abs_min64 As UInt64 = 1UL << 63

        assertion.is_true(big_udec.fraction(min_int32, -2, o))
        assertion.equal(o, big_udec.fraction(abs_min32, 2UI))

        assertion.is_true(big_udec.fraction(-2, min_int32, o))
        assertion.equal(o, big_udec.fraction(2UI, abs_min32))

        assertion.is_true(big_udec.fraction(min_int32, min_int32, o))
        assertion.equal(o, big_udec.one())

        assertion.is_true(big_udec.fraction(min_int64, -2L, o))
        assertion.equal(o, big_udec.fraction(New big_uint(abs_min64), New big_uint(2UL)))

        assertion.is_true(big_udec.fraction(-2L, min_int64, o))
        assertion.equal(o, big_udec.fraction(New big_uint(2UL), New big_uint(abs_min64)))

        assertion.is_true(big_udec.fraction(min_int64, min_int64, o))
        assertion.equal(o, big_udec.one())
    End Sub

    <test>
    Private Shared Sub replace_by_double_and_bytes_reduce_fractions()
        Dim one_approx As New big_udec(0.9, uint32_1)
        assertion.equal(one_approx.fractional_str(), "1 / 1")
        assertion.is_true(one_approx.odd())
        assertion.is_false(one_approx.even())
        assertion.is_true(one_approx.is_one())

        Dim zero_approx As New big_udec(0.01, uint32_1)
        assertion.equal(zero_approx.fractional_str(), "0 / 1")
        assertion.is_true(zero_approx.is_zero())

        Dim half_approx As New big_udec(0.51, uint32_2)
        assertion.equal(half_approx.fractional_str(), "1 / 2")

        Dim target As New big_udec()
        assertion.is_true(target.replace_by(array_concat(uint32_bytes(CUInt(4)),
                                                         uint32_bytes(CUInt(0)),
                                                         uint32_bytes(CUInt(5)))))
        assertion.equal(target.fractional_str(), "0 / 1")
        assertion.is_true(target.is_zero())

        assertion.is_true(target.replace_by(array_concat(uint32_bytes(CUInt(4)),
                                                         uint32_bytes(CUInt(2)),
                                                         uint32_bytes(CUInt(2)))))
        assertion.equal(target.fractional_str(), "1 / 1")
        assertion.is_true(target.odd())
        assertion.is_true(target.is_one())
    End Sub

    <test>
    Private Shared Sub get_hash_code_does_not_mutate_and_is_thread_safe()
        Dim u As big_udec = big_udec.fraction(9, 6)
        assertion.equal(u.fractional_str(), "9 / 6")
        Dim reduced As big_udec = big_udec.fraction(3, 2)
        assertion.equal(u.GetHashCode(), reduced.GetHashCode())
        assertion.equal(u.fractional_str(), "9 / 6")

        Dim factor As big_uint = Nothing
        assertion.is_true(big_uint.parse("1234567890123456789012345678901", factor))
        Dim big_u As big_udec = big_udec.fraction(factor * New big_uint(3UI), factor * New big_uint(5UI))
        Dim big_u_before As String = big_u.fractional_str()
        Dim expected_u_hash As Int32 = big_udec.fraction(3, 5).GetHashCode()
        Dim big_d As big_dec = (New big_dec(big_udec.fraction(factor * New big_uint(3UI),
                                                              factor * New big_uint(5UI)))).set_negative()
        Dim expected_d_hash As Int32 = (New big_dec(big_udec.fraction(3, 5))).set_negative().GetHashCode()

        Using go As New Threading.ManualResetEvent(False)
            Dim threads(7) As Threading.Thread
            For t As Int32 = 0 To threads.Length - 1
                threads(t) = New Threading.Thread(
                    Sub()
                        assert(go.WaitOne())
                        For i As Int32 = 0 To 99
                            assertion.equal(big_u.GetHashCode(), expected_u_hash)
                            assertion.equal(big_d.GetHashCode(), expected_d_hash)
                        Next
                    End Sub)
                threads(t).Start()
            Next
            assert(go.Set())
            For t As Int32 = 0 To threads.Length - 1
                threads(t).Join()
            Next
        End Using
        assertion.equal(big_u.fractional_str(), big_u_before)
    End Sub

    <test>
    Private Shared Sub object_equals_and_compare_are_type_exact_and_symmetric()
        Dim five As New big_udec(5UI)
        Dim ten_halves As big_udec = big_udec.fraction(10, 2)
        Dim six As New big_udec(6UI)

        assertion.is_true(five.Equals(CObj(ten_halves)))
        assertion.is_true(ten_halves.Equals(CObj(five)))
        assertion.equal(five.CompareTo(CObj(ten_halves)), 0)
        assertion.is_false(five.Equals(CObj(six)))
        assertion.less(five.CompareTo(CObj(six)), 0)
        assertion.is_false(five.Equals(Nothing))
        assertion.more(five.CompareTo(CObj(Nothing)), 0)

        For Each other As Object In New Object() {5UI, New big_uint(5UI), New big_dec(5), 5.0R, "5"}
            assertion.is_false(five.Equals(other))
            assertion.is_false(other.Equals(CObj(five)))
            assertion.more(five.CompareTo(other), 0)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
