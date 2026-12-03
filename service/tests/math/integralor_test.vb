
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class integralor_test
    <test>
    Private Shared Sub case1()
        assertions.of(New integralor().
                            with_function(Function(ByVal i As Double) As Double
                                              Return i
                                          End Function).
                            with_start(0).
                            with_end(1).
                            with_incremental(0.01).
                            calculate()).
                     in_range(0.5)
    End Sub

    <test>
    Private Shared Sub case2()
        assertions.of(New integralor().
                            with_function(Function(ByVal i As Double) As Double
                                              Return i * i
                                          End Function).
                            with_start(-1).
                            with_end(1).
                            with_incremental(0.001).
                            calculate()).
                     in_range(0.666666)
    End Sub

    <test>
    Private Shared Sub reversed_bounds_and_negative_incremental()
        assertions.of(New integralor().
                            with_function(Function(ByVal i As Double) As Double
                                              Return i
                                          End Function).
                            with_start(1).
                            with_end(0).
                            with_incremental(0.01).
                            calculate()).
                     in_range(-0.5)
        assertions.of(New integralor().
                            with_function(Function(ByVal i As Double) As Double
                                              Return i
                                          End Function).
                            with_start(1).
                            with_end(0).
                            with_incremental(-0.01).
                            calculate()).
                     in_range(-0.5)
        assertions.of(New integralor().
                            with_function(Function(ByVal i As Double) As Double
                                              Return i
                                          End Function).
                            with_start(0).
                            with_end(1).
                            with_incremental(-0.01).
                            calculate()).
                     in_range(0.5)
        assertions.of(New integralor().
                            with_function(Function(ByVal i As Double) As Double
                                              Return i
                                          End Function).
                            with_start(1).
                            with_end(1).
                            with_incremental(0.01).
                            calculate()).
                     equal(0.0)
    End Sub

    <test>
    Private Shared Sub non_divisible_tails_large_magnitude_and_non_finite_inputs()
        Dim identity As Func(Of Double, Double) = Function(ByVal i As Double) As Double
                                                      Return i
                                                  End Function
        assertion.near_match(New integralor().with_function(identity).with_start(0).with_end(0.25).with_incremental(1.0).calculate(),
                             0.03125,
                             0.000000000001)
        assertion.near_match(New integralor().with_function(identity).with_start(0.25).with_end(0).with_incremental(1.0).calculate(),
                             -0.03125,
                             0.000000000001)
        assertion.near_match(New integralor().with_function(identity).with_start(0).with_end(1.5).with_incremental(1.0).calculate(),
                             1.125,
                             0.000000000001)
        assertion.near_match(New integralor().with_function(identity).with_start(1.5).with_end(0).with_incremental(1.0).calculate(),
                             -1.125,
                             0.000000000001)

        Using assertion.timelimited_operation(0, 2000)
            assertion.equal(New integralor().
                                with_function(Function(ByVal i As Double) As Double
                                                  Return 1.0
                                              End Function).
                                with_start(1.0E+16R).
                                with_end(1.0E+16R + 2.0R).
                                with_incremental(0.5).
                                calculate(),
                            2.0)
        End Using

        For Each bad As Double In {Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity}
            Dim b As Double = bad
            assertion.death(Sub()
                                Call New integralor().with_incremental(b)
                            End Sub)
            assertion.death(Sub()
                                Call New integralor().with_function(identity).with_start(b).with_end(1).with_incremental(0.1).calculate()
                            End Sub)
            assertion.death(Sub()
                                Call New integralor().with_function(identity).with_start(0).with_end(b).with_incremental(0.1).calculate()
                            End Sub)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
