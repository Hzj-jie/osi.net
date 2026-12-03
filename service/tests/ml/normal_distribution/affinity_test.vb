
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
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

        Private NotInheritable Class recording_distribution
            Implements distribution

            Private ReadOnly range As tuple(Of Double, Double)
            Public calls As UInt32
            Public last_hi As Double

            Public Sub New(ByVal lo As Double, ByVal hi As Double)
                range = tuple.of(lo, hi)
            End Sub

            Public Function possibility(ByVal v As Double) As Double Implements distribution.possibility
                Return 0
            End Function

            Public Function cumulative_distribute(ByVal v As Double) As Double Implements distribution.cumulative_distribute
                Return 0
            End Function

            Public Function range_possibility(ByVal min As Double, ByVal max As Double) As Double Implements distribution.range_possibility
                assertion.more_or_equal(min, range.first())
                assertion.less_or_equal(max, range.second())
                assertion.less_or_equal(min, max)
                calls += uint32_1
                last_hi = max
                Return 0
            End Function

            Public Function parameter_space() As one_of(Of tuple(Of Double, Double), vector(Of Double)) Implements distribution.parameter_space
                Return tuple.of(Double.NegativeInfinity, Double.PositiveInfinity).as_range()
            End Function

            Public Function significant_range() As tuple(Of Double, Double) Implements distribution.significant_range
                Return range
            End Function
        End Class

        <test>
        Private Shared Sub segment_count_exact_bounds_and_large_magnitude_terminates()
            Dim l As New recording_distribution(0.0R, 1.0R)
            Dim r As New recording_distribution(0.0R, 1.0R)
            assertion.equal(affinity.of(l, r, 10UI), 0.0R)
            assertion.equal(l.calls, 10UI)
            assertion.equal(r.calls, 10UI)
            assertion.equal(l.last_hi, 1.0R)

            Dim l_big As New recording_distribution(1.0E+15R, 1.0E+15R + 10.0R)
            Dim r_big As New recording_distribution(1.0E+15R, 1.0E+15R + 10.0R)
            Using assertion.timelimited_operation(0, 2000)
                assertion.equal(affinity.of(l_big, r_big, 1000UI), 0.0R)
            End Using
            assertion.equal(l_big.calls, 1000UI)
            assertion.equal(r_big.calls, 1000UI)
            assertion.equal(l_big.last_hi, 1.0E+15R + 10.0R)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace

