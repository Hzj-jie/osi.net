
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports integralor = osi.service.math.integralor
Imports SysMath = System.Math

Partial Public NotInheritable Class normal_distribution
    Implements distribution, IEquatable(Of normal_distribution)

    Private Const default_incremental As Double = 0.000001
    Public ReadOnly mean As Double
    Public ReadOnly variance As Double

    Shared Sub New()
        struct(Of normal_distribution).register()
    End Sub

    ' For typed_constructor / serialization
    Private Sub New()
    End Sub

    Public Sub New(ByVal mean As Double, ByVal variance As Double)
        assert(variance > 0)
        Me.mean = mean
        Me.variance = variance
    End Sub

    Public Function possibility(ByVal v As Double) As Double Implements distribution.possibility
        Return (SysMath.E ^ (-((v - mean) ^ 2) / 2 / variance)) / SysMath.Sqrt(2 * SysMath.PI * variance)
    End Function

    Public Function range_possibility(ByVal min As Double, ByVal max As Double, ByVal incremental As Double) As Double
        assert(incremental > 0)
        If Double.IsNaN(min) OrElse Double.IsNaN(max) Then
            Return Double.NaN
        End If
        If min = max Then
            Return 0
        End If
        If min > max Then
            Return -range_possibility(max, min, incremental)
        End If
        Dim sigma As Double = SysMath.Sqrt(variance)
        Dim clamped_min As Double = SysMath.Max(min, mean - 8 * sigma)
        Dim clamped_max As Double = SysMath.Min(max, mean + 8 * sigma)
        If clamped_min >= clamped_max Then
            Return 0
        End If
        Return New integralor().
                       with_function(AddressOf possibility).
                       with_start(clamped_min).
                       with_end(clamped_max).
                       with_incremental(incremental).
                       calculate()
    End Function

    Public Function range_possibility(ByVal min As Double,
                                      ByVal max As Double) As Double Implements distribution.range_possibility
        Return range_possibility(min, max, default_incremental)
    End Function

    Public Function cumulative_distribute(ByVal v As Double, ByVal incremental As Double) As Double
        assert(incremental > 0)
        If Double.IsNaN(v) Then
            Return Double.NaN
        End If
        Dim sigma As Double = SysMath.Sqrt(variance)
        Dim lower As Double = mean - 8 * sigma
        If v <= lower Then
            Return 0
        End If
        If v >= mean + 8 * sigma Then
            Return 1
        End If
        Return range_possibility(lower, v, incremental)
    End Function

    Public Function cumulative_distribute(ByVal v As Double) As Double Implements distribution.cumulative_distribute
        Return cumulative_distribute(v, default_incremental)
    End Function

    Public Function parameter_space() As one_of(Of tuple(Of Double, Double), vector(Of Double)) _
            Implements distribution.parameter_space
        Return tuple.of(Double.MinValue, Double.MaxValue).as_range()
    End Function

    ' phi(3) ~= 0.9987, extremely significant already.
    Public Function significant_range() As tuple(Of Double, Double) Implements distribution.significant_range
        Dim sigma As Double = SysMath.Sqrt(variance)
        Return tuple.of(mean - sigma * 3, mean + sigma * 3)
    End Function

    Public Function near_match(ByVal other As normal_distribution, ByVal diff As Double) As Boolean
        If other Is Nothing Then
            Return False
        End If
        Return SysMath.Abs(mean - other.mean) <= diff AndAlso SysMath.Abs(variance - other.variance) <= diff
    End Function

    Public Function near_match(ByVal other As normal_distribution) As Boolean
        Return near_match(other, 0.001)
    End Function

    Public Overloads Function Equals(ByVal other As normal_distribution) As Boolean _
            Implements IEquatable(Of normal_distribution).Equals
        If other Is Nothing Then
            Return False
        End If
        Return mean = other.mean AndAlso variance = other.variance
    End Function

    Public Overrides Function Equals(ByVal obj As Object) As Boolean
        Return Equals(cast(Of normal_distribution)().from(obj, False))
    End Function

    Public Overrides Function GetHashCode() As Int32
        Return uint32_int32(CUInt(((CULng(int32_uint32((mean + 0.0).GetHashCode())) * 2654435761UL) And max_uint32) Xor
                                  CULng(int32_uint32((variance + 0.0).GetHashCode()))))
    End Function

    Public Overrides Function ToString() As String
        Return strcat("{mean = ", mean, ", variance = ", variance, "}")
    End Function
End Class
