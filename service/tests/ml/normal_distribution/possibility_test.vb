
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports nd = osi.service.ml.normal_distribution

Namespace normal_distribution
    <test>
    Public NotInheritable Class possibility_test
        <test>
        Private Shared Sub case1()
            Dim n As New nd(0, 1)
            assertions.of(n.cumulative_distribute(0)).in_range(0.5, 0.001)
            assertions.of(n.cumulative_distribute(1)).in_range(0.841, 0.001)
            assertions.of(n.cumulative_distribute(-1)).in_range(0.159, 0.001)
        End Sub

        <test>
        Private Shared Sub significant_range_uses_stddev()
            Dim wide As New nd(10, 4)
            assertion.near_match(wide.significant_range().first(), 4, 0.000001)
            assertion.near_match(wide.significant_range().second(), 16, 0.000001)

            Dim narrow As New nd(1, 0.25)
            assertion.near_match(narrow.significant_range().first(), -0.5, 0.000001)
            assertion.near_match(narrow.significant_range().second(), 2.5, 0.000001)
        End Sub

        <test>
        Private Shared Sub cumulative_distribute_clamps_far_tails()
            Dim n As New nd(10, 4)
            assertion.equal(n.cumulative_distribute(-6), 0.0)
            assertion.equal(n.cumulative_distribute(-1000000), 0.0)
            assertion.equal(n.cumulative_distribute(Double.NegativeInfinity), 0.0)
            assertion.equal(n.cumulative_distribute(26), 1.0)
            assertion.equal(n.cumulative_distribute(1000000), 1.0)
            assertion.equal(n.cumulative_distribute(Double.PositiveInfinity), 1.0)
            assertions.of(n.cumulative_distribute(10)).in_range(0.5, 0.001)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
