
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports bd = osi.service.ml.bernoulli_distribution

Namespace bernoulli_distribution
    <test>
    Public NotInheritable Class possibility_test
        <test>
        Private Shared Sub cdf_and_pmf_cases()
            Dim b As New bd(0.3)
            assertion.equal(b.cumulative_distribute(-1), 0)
            assertion.equal(b.cumulative_distribute(-0.001), 0)
            assertion.near_match(b.cumulative_distribute(0), 0.7, 0.000001)
            assertion.near_match(b.cumulative_distribute(0.5), 0.7, 0.000001)
            assertion.equal(b.cumulative_distribute(1), 1)
            assertion.equal(b.cumulative_distribute(2), 1)

            assertion.equal(b.possibility(-1), 0)
            assertion.near_match(b.possibility(0), 0.7, 0.000001)
            assertion.equal(b.possibility(0.5), 0)
            assertion.near_match(b.possibility(1), 0.3, 0.000001)
            assertion.equal(b.possibility(2), 0)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
