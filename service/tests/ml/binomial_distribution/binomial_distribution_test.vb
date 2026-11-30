
Option Explicit On
Option Infer Off
Option Strict On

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

            assertion.equal(b.cumulative_distribute(-1), 0)
            assertion.near_match(b.cumulative_distribute(0), 1 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(0.5), 1 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(1), 5 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(2), 11 / 16, 0.000001)
            assertion.near_match(b.cumulative_distribute(3), 15 / 16, 0.000001)
            assertion.equal(b.cumulative_distribute(4), 1)
            assertion.equal(b.cumulative_distribute(5), 1)
        End Sub

        <test>
        Private Shared Sub significant_range_uses_count_stddev()
            Dim b As New bd(100, 0.5)
            Dim r As tuple(Of Double, Double) = b.significant_range()
            assertion.near_match(r.first(), 35, 0.000001)
            assertion.near_match(r.second(), 65, 0.000001)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
