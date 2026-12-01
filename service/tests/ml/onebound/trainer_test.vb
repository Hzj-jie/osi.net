
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml.onebound(Of String)

Namespace onebound
    <test>
    Public NotInheritable Class trainer_test
        <test>
        Private Shared Sub case1()
            Dim m As model = New trainer().accumulate("a", "b").dump()
            assertion.equal(m.affinity("a", "b"), 1.0)
            assertion.equal(m.affinity("b", "a"), 0.0)
        End Sub

        <test>
        Private Shared Sub case2()
            Dim m As model = New trainer().
                        accumulate("a", "b").
                        accumulate("a", "c").
                        accumulate("b", "c").
                        dump()
            assertion.equal(m.affinity("a", "b"), 1.0)
            assertion.equal(m.affinity("a", "c"), 1.0)
            assertion.equal(m.affinity("b", "c"), 1.0)
        End Sub

        <test>
        Private Shared Sub dump_does_not_alias_trainer_state()
            Dim t As New trainer()
            t.accumulate("a", "b", 1.0)
            Dim dumped As model = t.dump()

            t.accumulate("a", "b", 5.0)
            t.accumulate("a", "c", 2.0)
            t.accumulate("x", "y", 3.0)

            assertion.equal(dumped.affinity("a", "b"), 1.0)
            assertion.equal(dumped.affinity("a", "c"), 0.0)
            assertion.equal(dumped.affinity("x", "y"), 0.0)

            Dim latest As model = t.dump()
            assertion.equal(latest.affinity("a", "b"), 6.0)
            assertion.equal(latest.affinity("a", "c"), 2.0)
            assertion.equal(latest.affinity("x", "y"), 3.0)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
