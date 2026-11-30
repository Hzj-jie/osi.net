
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml
Imports nd = osi.service.ml.normal_distribution

Namespace normal_distribution
    <test>
    Public NotInheritable Class affinity_test
        <test>
        Private Shared Sub case1()
            assertion.equal(affinity.of(New nd(1, 0.5), New nd(1, 0.5)), 0)
        End Sub

        <test>
        Private Shared Sub case2()
            assertions.of(affinity.of(New nd(2, 1), New nd(1, 0.5))).in_range(0.00131138911494862)
        End Sub

        <test>
        Private Shared Sub case3()
            assertions.of(affinity.of(New nd(100, 1), New nd(-100, 1))).in_range(0.116016747714489)
        End Sub

        <test>
        Private Shared Sub case4()
            assertions.of(affinity.of(New nd(0, 1), New nd(0, 1.01))).in_range(0)
        End Sub

        <test>
        Private Shared Sub symmetry_case()
            Dim l As New nd(2, 1)
            Dim r As New nd(1, 0.5)
            assertion.near_match(affinity.of(l, r), affinity.of(r, l), 0.000000001)

            Dim a As New nd(10, 1)
            Dim b As New nd(-10, 4)
            assertion.near_match(affinity.of(a, b), affinity.of(b, a), 0.000000001)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace

