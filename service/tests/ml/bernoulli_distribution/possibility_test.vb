
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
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

        Private Sub New()
        End Sub
    End Class
End Namespace
