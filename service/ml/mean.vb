
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports SysMath = System.Math

Public NotInheritable Class mean
    Public Shared Function quadratic(ByVal ParamArray inputs() As Double) As Double
        assert(Not inputs.isemptyarray())
        Dim scale As Double = 0
        For Each i As Double In inputs
            If Double.IsNaN(i) Then
                Return Double.NaN
            End If
            Dim a As Double = SysMath.Abs(i)
            If a > scale Then
                scale = a
            End If
        Next
        If scale = 0 OrElse Double.IsInfinity(scale) Then
            Return scale
        End If
        Dim sum As Double = 0
        For Each i As Double In inputs
            Dim r As Double = i / scale
            sum += r * r
        Next
        Return scale * SysMath.Sqrt(sum / inputs.array_size())
    End Function

    Public Shared Function arithmetic(ByVal ParamArray inputs() As Double) As Double
        Return streams.of(inputs).aggregate(double_stream.aggregators.average())
    End Function

    Public Shared Function geometric(ByVal ParamArray inputs() As Double) As Double
        assert(Not inputs.isemptyarray())
        If inputs.array_size() = 1 Then
            assert(inputs(0) > 0)
            Return inputs(0)
        End If
        Dim s As Double = 0
        For Each i As Double In inputs
            assert(i > 0)
            s += SysMath.Log(i)
        Next
        Return SysMath.Exp(s / inputs.array_size())
    End Function

    Public Shared Function harmonic(ByVal ParamArray inputs() As Double) As Double
        assert(Not inputs.isemptyarray())
        If inputs.array_size() = 1 Then
            assert(inputs(0) > 0)
            Return inputs(0)
        End If
        Dim min_v As Double = Double.PositiveInfinity
        For Each i As Double In inputs
            assert(i > 0)
            If i < min_v Then
                min_v = i
            End If
        Next
        If Double.IsInfinity(min_v) Then
            Return Double.PositiveInfinity
        End If
        Dim denominator As Double = 0
        For Each i As Double In inputs
            denominator += min_v / i
        Next
        Return min_v * (inputs.array_size() / denominator)
    End Function

    Private Sub New()
    End Sub
End Class
