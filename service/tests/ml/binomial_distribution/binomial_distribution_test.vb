
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports bd = osi.service.ml.binomial_distribution

Namespace binomial_distribution
    <test>
    Public NotInheritable Class binomial_distribution_test
        <test>
        Private Shared Sub possibility_and_cdf_cases()
            Dim b As New bd(4, 0.5)
            assertion.equal(b.possibility(-1), 0)
            assertion.near_match(b.possibility(0), 1 / 16, 0.000001)
            assertion.near_match(b.possibility(1), 4 / 16, 0.000001)
            assertion.near_match(b.possibility(2), 6 / 16, 0.000001)
            assertion.near_match(b.possibility(3), 4 / 16, 0.000001)
            assertion.near_match(b.possibility(4), 1 / 16, 0.000001)
            assertion.equal(b.possibility(5), 0)
            assertion.equal(b.possibility(0.5), 0)
            assertion.equal(b.possibility(1.5), 0)
            assertion.equal(b.possibility(3.9), 0)
            assertion.equal(b.possibility(1.0E+30), 0)
            assertion.equal(b.possibility(Double.MaxValue), 0)
            assertion.equal(b.possibility(Double.PositiveInfinity), 0)
            assertion.equal(b.possibility(Double.NaN), 0)

            assertion.equal(b.cumulative_distribute(-1), 0)
            assertion.near_match(b.cumulative_distribute(0), 1 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(0.5), 1 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(1), 5 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(2), 11 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(3), 15 / 16, 0.000001)
            assertion.equal(b.cumulative_distribute(4), 1)
            assertion.equal(b.cumulative_distribute(5), 1)
            assertion.equal(b.cumulative_distribute(1.0E+30), 1)
            assertion.equal(b.cumulative_distribute(Double.MaxValue), 1)
            assertion.equal(b.cumulative_distribute(Double.PositiveInfinity), 1)
            assertion.equal(b.cumulative_distribute(Double.NaN), 0)
        End Sub

        <test>
        Private Shared Sub significant_range_uses_count_stddev()
            Dim b As New bd(100, 0.5)
            Dim r As tuple(Of Double, Double) = b.significant_range()
            assertion.near_match(r.first(), 35, 0.000001)
            assertion.near_match(r.second(), 65, 0.000001)
        End Sub

        <test>
        Private Shared Sub serialization_and_equality()
            Dim b1 As New bd(10, 0.25)
            Dim b2 As New bd(10, 0.25)
            Dim b3 As New bd(10, 0.75)
            Dim b4 As New bd(20, 0.25)

            assertion.is_true(equal(b1, b2))
            assertion.is_false(equal(b1, b3))
            assertion.is_false(equal(b1, b4))
            assertion.equal(compare(b1, b2), 0)
            assertion.less(compare(b1, b3), 0)
            assertion.more(compare(b3, b1), 0)
            assertion.less(compare(b1, b4), 0)
            assertion.more(compare(b4, b1), 0)

            Dim bytes() As Byte = bytes_serializer.to_bytes(b1)
            assertion.is_false(isemptyarray(bytes))
            Dim d1 As bd = Nothing
            assertion.is_true(bytes_serializer.from_bytes(bytes, d1))
            assertion.equal(d1, b1)
            assertion.equal(d1.n, CULng(10))
            assertion.equal(d1.p, 0.25)

            assertion.equal(json_serializer.to_str(b1), "{""n"":10,""p"":0.25}")
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
