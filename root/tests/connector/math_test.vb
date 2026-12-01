
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class math_test
    <test>
    Private Shared Sub is_integral_double_rejects_nan_and_infinities()
        assertion.is_true((0.0).is_integral())
        assertion.is_true((-0.0).is_integral())
        assertion.is_true((1.0).is_integral())
        assertion.is_true((-42.0).is_integral())
        assertion.is_true(CDbl(Int32.MaxValue).is_integral())
        assertion.is_true(CDbl(Int32.MinValue).is_integral())
        assertion.is_true((1.0E+20).is_integral())

        assertion.is_false((0.5).is_integral())
        assertion.is_false((-0.5).is_integral())
        assertion.is_false((3.14).is_integral())
        assertion.is_false((-1.0001).is_integral())

        assertion.is_false(Double.NaN.is_integral())
        assertion.is_false(Double.PositiveInfinity.is_integral())
        assertion.is_false(Double.NegativeInfinity.is_integral())

        assertion.is_true(Double.NaN.is_not_integral())
        assertion.is_true(Double.PositiveInfinity.is_not_integral())
        assertion.is_true(Double.NegativeInfinity.is_not_integral())
        assertion.is_false(Double.PositiveInfinity.is_int())
        assertion.is_false(Double.NegativeInfinity.is_int())
    End Sub

    <test>
    Private Shared Sub assert_which_can_truncate_to_uint32()
        assertion.equal(assert_which.of(0.9).can_truncate_to_uint32(), uint32_0)
        assertion.equal(assert_which.of(1.5).can_truncate_to_uint32(), uint32_1)
        assertion.equal(assert_which.of(1.9).can_truncate_to_uint32(), uint32_1)
        assertion.equal(assert_which.of(2.5).can_truncate_to_uint32(), CUInt(2))
        assertion.equal(assert_which.of(4294967295.9).can_truncate_to_uint32(), max_uint32)

        assertion.equal(assert_which.of(0.9D).can_truncate_to_uint32(), uint32_0)
        assertion.equal(assert_which.of(1.5D).can_truncate_to_uint32(), uint32_1)
        assertion.equal(assert_which.of(1.9D).can_truncate_to_uint32(), uint32_1)
        assertion.equal(assert_which.of(2.5D).can_truncate_to_uint32(), CUInt(2))
        assertion.equal(assert_which.of(4294967295.9D).can_truncate_to_uint32(), max_uint32)
        assertion.equal(assert_which.of(4294967295.999999999999D).can_truncate_to_uint32(), max_uint32)
    End Sub

    Private Sub New()
    End Sub
End Class
