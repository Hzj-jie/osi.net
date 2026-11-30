
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml.onebound(Of String)

Namespace onebound
    <test>
    Public NotInheritable Class selector_test
        <test>
        Private Shared Sub p0()
            Dim m As model = selector.exponential(New trainer().
                                                      accumulate("a", "b").
                                                      accumulate("a", "c").
                                                      accumulate("a", "c").
                                                      accumulate("a", "d").
                                                      accumulate("a", "d").
                                                      accumulate("a", "d").
                                                      dump(),
                                                  0)
            assertion.near_match(m.affinity("a", "b"), 0.3935)
            assertion.near_match(m.affinity("a", "c"), 0.6321)
            assertion.near_match(m.affinity("a", "d"), 0.7769)
        End Sub

        <test>
        Private Shared Sub p0_5()
            Dim m As model = selector.exponential(New trainer().
                                                      accumulate("a", "b").
                                                      accumulate("a", "c").
                                                      accumulate("a", "c").
                                                      accumulate("a", "d").
                                                      accumulate("a", "d").
                                                      accumulate("a", "d").
                                                      dump(),
                                                  0.5)
            assertion.near_match(m.affinity("a", "b"), 0)
            assertion.near_match(m.affinity("a", "c"), 0.6321)
            assertion.near_match(m.affinity("a", "d"), 0.7769)
        End Sub

        <test>
        Private Shared Sub drops_empty_inner_maps()
            Dim m As model = New trainer().
                                 accumulate("a", "b").
                                 accumulate("a", "c").
                                 accumulate("a", "c").
                                 dump()
            Dim empty As model = New trainer().dump()

            Dim high_p As model = selector.exponential(m, 0.999999)
            assertion.equal(high_p, empty)
            assertion.equal(selector.exponential(high_p, 0.5), empty)

            Dim high_lambda As model = selector.exponential(m, 0, 100)
            assertion.equal(high_lambda, empty)
            assertion.equal(selector.exponential(high_lambda, 0.5), empty)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
