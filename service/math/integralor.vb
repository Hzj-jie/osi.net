
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants

' A silly but simple way to calculate integral by using accumulation.
Public NotInheritable Class integralor
    Private start As Double
    Private [end] As Double
    Private incremental As Double
    Private f As Func(Of Double, Double)

    Public Function with_start(ByVal start As Double) As integralor
        Me.start = start
        Return Me
    End Function

    Public Function with_end(ByVal [end] As Double) As integralor
        Me.end = [end]
        Return Me
    End Function

    Public Function with_incremental(ByVal incremental As Double) As integralor
        assert(Not Double.IsNaN(incremental) AndAlso Not Double.IsInfinity(incremental) AndAlso incremental <> 0)
        Me.incremental = incremental
        Return Me
    End Function

    Public Function with_function(ByVal f As Func(Of Double, Double)) As integralor
        assert(Not f Is Nothing)
        Me.f = f
        Return Me
    End Function

    Public Function calculate() As Double
        assert(Not f Is Nothing)
        assert(Not Double.IsNaN(incremental) AndAlso Not Double.IsInfinity(incremental) AndAlso incremental <> 0)
        assert(Not Double.IsNaN(start) AndAlso Not Double.IsInfinity(start))
        assert(Not Double.IsNaN([end]) AndAlso Not Double.IsInfinity([end]))
        If start = [end] Then
            Return 0
        End If
        Dim s As Double = 0
        Dim e As Double = 0
        If start < [end] Then
            s = start
            e = [end]
        Else
            s = [end]
            e = start
        End If
        Dim span As Double = e - s
        assert(Not Double.IsInfinity(span))
        Dim inc As Double = incremental.abs()
        Dim step_count As Double = System.Math.Floor(span / inc)
        assert(Not Double.IsInfinity(step_count) AndAlso step_count < CDbl(max_uint64))
        Dim steps As UInt64 = CULng(step_count)
        Dim r As Double = 0
        Dim k As UInt64 = uint64_0
        While k < steps
            r += inc * f(s + (k + 0.5R) * inc)
            k += uint64_1
        End While
        Dim rem_start As Double = s + steps * inc
        If rem_start < e Then
            r += (e - rem_start) * f(rem_start + (e - rem_start) / 2)
        End If
        If [end] > start Then
            Return r
        End If
        Return -r
    End Function

    Public Shared Widening Operator CType(ByVal this As integralor) As Double
        If this Is Nothing Then
            Return 0
        End If
        Return this.calculate()
    End Operator
End Class
