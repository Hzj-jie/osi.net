
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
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

    Private Sub New()
    End Sub
End Class
