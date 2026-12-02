
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports osi.root.connector
Imports osi.root.formation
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
            assertion.equal(b.cumulative_distribute(Double.NaN), 0)
            assertion.equal(b.cumulative_distribute(Double.NegativeInfinity), 0)
            assertion.equal(b.cumulative_distribute(Double.PositiveInfinity), 1)

            assertion.equal(b.possibility(-1), 0)
            assertion.near_match(b.possibility(0), 0.7, 0.000001)
            assertion.equal(b.possibility(0.5), 0)
            assertion.near_match(b.possibility(1), 0.3, 0.000001)
            assertion.equal(b.possibility(2), 0)
            assertion.equal(b.possibility(Double.NaN), 0)
            assertion.equal(b.possibility(Double.NegativeInfinity), 0)
            assertion.equal(b.possibility(Double.PositiveInfinity), 0)
        End Sub

        <test>
        Private Shared Sub serialization_and_equality()
            Dim b1 As New bd(0.25)
            Dim b2 As New bd(0.25)
            Dim b3 As New bd(0.75)

            assertion.is_true(equal(b1, b2))
            assertion.is_false(equal(b1, b3))
            assertion.equal(compare(b1, b2), 0)
            assertion.less(compare(b1, b3), 0)
            assertion.more(compare(b3, b1), 0)

            Dim bytes() As Byte = bytes_serializer.to_bytes(b1)
            assertion.is_false(isemptyarray(bytes))
            Dim d1 As bd = Nothing
            assertion.is_true(bytes_serializer.from_bytes(bytes, d1))
            assertion.equal(d1, b1)
            assertion.equal(d1.p, 0.25)

            assertion.equal(json_serializer.to_str(b1), "{""p"":0.25}")
        End Sub

        <test>
        Private Shared Sub hash_code_matches_equality_and_normalizes_negative_zero()
            Dim b1 As New bd(0.25)
            Dim b2 As New bd(0.25)
            Dim z_pos As New bd(0.0)
            Dim z_neg As New bd(-0.0)
            assertion.equal(b1.GetHashCode(), b2.GetHashCode())
            assertion.is_true(z_pos.Equals(z_neg))
            assertion.equal(z_pos.GetHashCode(), z_neg.GetHashCode())

            Dim hs As New HashSet(Of bd)()
            assertion.is_true(hs.Add(b1))
            assertion.is_false(hs.Add(b2))
            assertion.is_true(hs.Add(z_pos))
            assertion.is_false(hs.Add(z_neg))
            assertion.equal(hs.Count(), 2)

            Dim us As New unordered_set(Of bd)()
            assertion.is_true(us.insert(b1).second)
            assertion.not_equal(us.find(b2), us.end())
            assertion.is_true(us.insert(z_pos).second)
            assertion.not_equal(us.find(z_neg), us.end())
            assertion.equal(us.size(), CUInt(2))
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
