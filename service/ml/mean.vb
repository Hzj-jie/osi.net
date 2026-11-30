
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports SysMath = System.Math

Public NotInheritable Class mean
    Public Shared Function quadratic(ByVal ParamArray inputs() As Double) As Double
        Return SysMath.Sqrt(streams.of(inputs).
                                    map(Function(ByVal i As Double) As Double
                                            Return i * i
                                        End Function).
                                    aggregate(stream(Of Double).aggregators.sum) /
                            inputs.array_size())
    End Function

    Public Shared Function arithmetic(ByVal ParamArray inputs() As Double) As Double
        Return streams.of(inputs).aggregate(stream(Of Double).aggregators.sum) / inputs.array_size()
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
        Dim denominator As Double = 0
        For Each i As Double In inputs
            assert(i > 0)
            denominator += 1 / i
        Next
        Return inputs.array_size() / denominator
    End Function

    Private Sub New()
    End Sub
End Class
