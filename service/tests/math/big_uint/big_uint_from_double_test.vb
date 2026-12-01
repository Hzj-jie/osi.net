

Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_uint_from_double_test
    <test>
    Private Shared Sub within_int()
        Dim b As New big_uint(100.1)
        assertion.equal(b.ToString(), "100")
    End Sub

    <test>
    Private Shared Sub max_uint64_plus_1()
        Dim b As New big_uint(CDbl(max_uint64) + 1)
        assertion.equal(b.ToString(), "18446744073709551616")
    End Sub

    <test>
    Private Shared Sub over_ulong()
        Dim b As New big_uint(1.0E+20)
        assertion.equal(b.ToString(), "100000000000000000000")
    End Sub

    <test>
    Private Shared Sub disallow_negative()
        Dim b As New big_uint()
        assertion.is_false(b.replace_by(CDbl(-1)))
    End Sub

    <test>
    Private Shared Sub max_double()
        Dim b As New big_uint(Double.MaxValue)
        assertion.equal(b.ToString(), strcat(
                        "179769313486231570814527423731704356798070567525844996598917476803157260780028538760589558632",
                        "766878171540458953514382464234321326889464182768467546703537516986049910576551282076245490090",
                        "389328944075868508455133942304583236903222948165808559332123348274797826204144723168738177180",
                        "919299881250404026184124858368"))
    End Sub

    <test>
    Private Shared Sub max_decimal()
        assertion.equal(New big_uint(Decimal.MaxValue).ToString(), "79228162514264337593543950335")
        assertion.equal(New big_uint(Decimal.MaxValue).ToString(), Decimal.MaxValue.ToString())
        assertion.equal(New big_uint(Decimal.MaxValue - 1D).ToString(), "79228162514264337593543950334")
        assertion.equal(New big_uint(39614081257132168796771975167D).ToString(), "39614081257132168796771975167")
        assertion.equal(New big_uint(7922816251426433759354395033.5D).ToString(), "7922816251426433759354395033")
        assertion.equal(New big_uint(7922816251426433759354395032.9D).ToString(), "7922816251426433759354395032")
        assertion.equal(New big_uint(18446744073709551615.999999999D).ToString(), "18446744073709551615")
    End Sub

    <test>
    Private Shared Sub fractional_less_than_one_and_non_finite()
        assertion.equal(New big_uint(0.5).ToString(), "0")
        assertion.equal(New big_uint(0.5D).ToString(), "0")
        assertion.equal(New big_uint(0.9999999999999999999999999999D).ToString(), "0")

        Dim b As New big_uint(42)
        assertion.is_false(b.replace_by(Double.NaN))
        assertion.is_false(b.replace_by(Double.PositiveInfinity))
        assertion.is_false(b.replace_by(Double.NegativeInfinity))
        assertion.is_false(b.replace_by(-0.5D))
        assertion.equal(b.ToString(), "42")
    End Sub

    <test>
    Private Shared Sub endian_limb_order_and_zero_trimming()
        Dim b As New big_uint()
        assertion.is_true(b.replace_by_big_endian(New UInt32() {0, 1, 2}))
        assertion.equal(b, New big_uint((CULng(1) << 32) Or CULng(2)))
        assertion.is_true(b.replace_by_big_endian(New UInt32() {0, 0}))
        assertion.is_true(b.is_zero())

        assertion.is_true(b.replace_by_little_endian(New UInt32() {2, 1, 0}))
        assertion.equal(b, New big_uint((CULng(1) << 32) Or CULng(2)))
        assertion.is_true(b.replace_by_little_endian(New UInt32() {0, 0}))
        assertion.is_true(b.is_zero())
    End Sub

    <test>
    Private Shared Sub truncate_fractional_and_max_uint32_boundary()
        assertion.equal(New big_uint(1.9).ToString(), "1")
        assertion.equal(New big_uint(1.9D).ToString(), "1")
        assertion.equal(New big_uint(4294967295.9).ToString(), "4294967295")
        assertion.equal(New big_uint(4294967295.9D).ToString(), "4294967295")
        assertion.equal(New big_uint(4294967295.999999999999D).ToString(), "4294967295")
    End Sub

    Private Sub New()
    End Sub
End Class
