
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports SysMath = System.Math

Partial Public NotInheritable Class bernoulli_distribution
    Implements distribution, IEquatable(Of bernoulli_distribution)

    Public ReadOnly p As Double

    Shared Sub New()
        struct(Of bernoulli_distribution).register()
    End Sub

    ' For typed_constructor / serialization
    Private Sub New()
    End Sub

    Public Sub New(ByVal p As Double)
        assert(p >= 0 AndAlso p <= 1)
        Me.p = p
    End Sub

    Public Function cumulative_distribute(ByVal v As Double) As Double Implements distribution.cumulative_distribute
        If Double.IsNaN(v) OrElse v < 0 Then
            Return 0
        End If
        If v < 1 Then
            Return 1 - p
        End If
        Return 1
    End Function

    Public Function possibility(ByVal v As Double) As Double Implements distribution.possibility
        If v = 0 Then
            Return 1 - p
        End If
        If v = 1 Then
            Return p
        End If
        Return 0
    End Function

    Public Function range_possibility(ByVal min As Double,
                                      ByVal max As Double) As Double Implements distribution.range_possibility
        Return cumulative_distribute(max) - cumulative_distribute(min)
    End Function

    Public Function parameter_space() As one_of(Of tuple(Of Double, Double), vector(Of Double)) _
            Implements distribution.parameter_space
        Return vector.of(0.0, 1.0).as_samples()
    End Function

    Public Function significant_range() As tuple(Of Double, Double) Implements distribution.significant_range
        assert(False)
        Return Nothing
    End Function

    Public Function near_match(ByVal other As bernoulli_distribution, ByVal diff As Double) As Boolean
        If other Is Nothing Then
            Return False
        End If
        Return SysMath.Abs(other.p - p) <= diff
    End Function

    Public Function near_match(ByVal other As bernoulli_distribution) As Boolean
        Return near_match(other, 0.001)
    End Function

    Public Overloads Function Equals(ByVal other As bernoulli_distribution) As Boolean _
            Implements IEquatable(Of bernoulli_distribution).Equals
        If other Is Nothing Then
            Return False
        End If
        Return p = other.p
    End Function

    Public Overrides Function Equals(ByVal obj As Object) As Boolean
        Return Equals(cast(Of bernoulli_distribution).from(obj, False))
    End Function

    Public Overrides Function GetHashCode() As Int32
        Return (p + 0.0).GetHashCode()
    End Function
End Class
