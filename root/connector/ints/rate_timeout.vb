
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants

Public Class rate_timeout
    Implements ICloneable

    Private ReadOnly rate_sec As UInt32
    Private ReadOnly rate_ms As Double
    Private ReadOnly overhead As UInt32
    Private ms As Int64
    Private size As UInt64

    Public Sub New(ByVal rate_sec As UInt32, Optional ByVal overhead As UInt32 = uint32_0)
        Me.rate_sec = rate_sec
        Me.rate_ms = rate_sec
        Me.rate_ms /= constants.second_milli
        Me.overhead = overhead
        update(uint32_0)
    End Sub

    Public Sub update(ByVal size As UInt32)
        Me.ms = nowadays.milliseconds()
        Me.size = CULng(size) + overhead
    End Sub

    Public Function timeout() As Boolean
        If rate_ms <= 0 Then
            Return False
        End If
        Dim now As Int64 = nowadays.milliseconds()
        Return now > ms AndAlso
               rate_ms * (now - ms) > size
    End Function

    Public Function timeout_ms(ByVal size As UInt32) As Int64
        If rate_ms <= 0 Then
            Return npos
        End If
        Return CLng((CULng(size) + overhead) / rate_ms)
    End Function

    Public Function clone() As rate_timeout
        Return New rate_timeout(rate_sec, overhead)
    End Function

    Public Function IClonable_Clone() As Object Implements ICloneable.Clone
        Return clone()
    End Function
End Class
