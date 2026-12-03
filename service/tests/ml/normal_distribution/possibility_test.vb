
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports osi.root.formation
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

        <test>
        Private Shared Sub hash_code_matches_equality_and_normalizes_negative_zero()
            Dim n1 As New nd(1.5, 2.0)
            Dim n2 As New nd(1.5, 2.0)
            Dim swapped As New nd(2.0, 1.5)
            Dim z_pos As New nd(0.0, 1.0)
            Dim z_neg As New nd(-0.0, 1.0)
            assertion.is_true(n1.Equals(n2))
            assertion.equal(n1.GetHashCode(), n2.GetHashCode())
            assertion.not_equal(n1.GetHashCode(), swapped.GetHashCode())
            assertion.is_true(z_pos.Equals(z_neg))
            assertion.equal(z_pos.GetHashCode(), z_neg.GetHashCode())

            Dim hs As New HashSet(Of nd)()
            assertion.is_true(hs.Add(n1))
            assertion.is_false(hs.Add(n2))
            assertion.is_true(hs.Add(z_pos))
            assertion.is_false(hs.Add(z_neg))
            assertion.equal(hs.Count(), 2)

            Dim us As New unordered_set(Of nd)()
            assertion.is_true(us.insert(n1).second)
            assertion.not_equal(us.find(n2), us.end())
            assertion.is_true(us.insert(z_pos).second)
            assertion.not_equal(us.find(z_neg), us.end())
            assertion.equal(us.size(), CUInt(2))
        End Sub

        <test>
        Private Shared Sub handles_nan_infinities_reversed_and_extreme_bounds()
            Dim n As New nd(10, 4)
            assertion.is_true(Double.IsNaN(n.cumulative_distribute(Double.NaN)))
            assertion.is_true(Double.IsNaN(n.cumulative_distribute(Double.NaN, 0.01)))
            assertion.is_true(Double.IsNaN(n.range_possibility(Double.NaN, 10, 0.01)))
            assertion.is_true(Double.IsNaN(n.range_possibility(10, Double.NaN, 0.01)))
            assertion.is_true(Double.IsNaN(n.range_possibility(Double.NaN, Double.NaN, 0.01)))

            assertion.equal(n.range_possibility(10, 10, 0.01), 0.0)
            assertion.equal(n.range_possibility(Double.NegativeInfinity, Double.NegativeInfinity, 0.01), 0.0)
            assertion.equal(n.range_possibility(Double.PositiveInfinity, Double.PositiveInfinity, 0.01), 0.0)

            assertion.equal(n.range_possibility(-1000, -100, 0.01), 0.0)
            assertion.equal(n.range_possibility(100, 1000, 0.01), 0.0)
            assertion.equal(n.range_possibility(Double.NegativeInfinity, -6, 0.01), 0.0)
            assertion.equal(n.range_possibility(26, Double.PositiveInfinity, 0.01), 0.0)

            assertions.of(n.range_possibility(Double.NegativeInfinity, Double.PositiveInfinity, 0.001)).in_range(1.0, 0.001)
            assertions.of(n.range_possibility(Double.PositiveInfinity, Double.NegativeInfinity, 0.001)).in_range(-1.0, 0.001)
            assertions.of(n.range_possibility(Double.MinValue, Double.MaxValue, 0.001)).in_range(1.0, 0.001)
            assertions.of(n.range_possibility(Double.NegativeInfinity, 10, 0.001)).in_range(0.5, 0.001)
            assertions.of(n.range_possibility(10, Double.PositiveInfinity, 0.001)).in_range(0.5, 0.001)

            Dim fwd As Double = n.range_possibility(8, 12, 0.001)
            Dim rev As Double = n.range_possibility(12, 8, 0.001)
            assertion.near_match(rev, -fwd, 0.0000001)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
