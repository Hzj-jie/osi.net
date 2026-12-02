
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Diagnostics.CodeAnalysis
Imports osi.root.connector

Public NotInheritable Class reverse
    Public Shared Function [New](Of T)(ByVal i As T) As reverse(Of T)
        Return New reverse(Of T)(i)
    End Function

    Public Shared Function [New](Of T)(ByVal i As reverse(Of T)) As reverse(Of T)
        Return New reverse(Of T)(i)
    End Function

    Private Sub New()
    End Sub
End Class

<SuppressMessage("", "BC42333")>
Public NotInheritable Class reverse(Of T)
#Disable Warning BC42333
    Implements IComparable(Of reverse(Of T)),
               IComparable(Of T),
               IComparable,
               IEquatable(Of reverse(Of T)),
               IEquatable(Of T),
               ICloneable,
               ICloneable(Of reverse(Of T))
#Enable Warning BC42333

    Private ReadOnly v As T

    Public Sub New(ByVal i As T)
        Me.v = i
    End Sub

    Public Sub New(ByVal i As reverse(Of T))
        Me.New(+i)
    End Sub

    Public Shared Operator +(ByVal this As reverse(Of T)) As T
        If this Is Nothing Then
            Return Nothing
        End If
        Return this.v
    End Operator

    Public Shared Operator +(ByVal this As reverse(Of T), ByVal that As reverse(Of T)) As reverse(Of T)
        If this Is Nothing Then
            Return that
        End If
        If that Is Nothing Then
            Return this
        End If
        Return reverse.[New](binary_operator.add(+this, +that))
    End Operator

    Public Function CompareTo(ByVal other As reverse(Of T)) As Int32 _
                             Implements IComparable(Of reverse(Of T)).CompareTo
        Dim c As Int32 = object_compare(Me, other)
        If c <> object_compare_undetermined Then
            Return c
        End If
        Return compare(+other, +Me)
    End Function

    Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
        If obj Is Nothing Then
            Return 1
        End If
        Dim v As reverse(Of T) = Nothing
        If cast(obj, v) Then
            Return CompareTo(v)
        End If
        Dim x As T = Nothing
        If cast(obj, x) Then
            Return CompareTo(x)
        End If
        Return 1
    End Function

    Public Function CompareTo(ByVal other As T) As Int32 Implements IComparable(Of T).CompareTo
        Return compare(other, +Me)
    End Function

    Public Overloads Function Equals(ByVal other As reverse(Of T)) As Boolean _
                                    Implements IEquatable(Of reverse(Of T)).Equals
        Dim c As Int32 = object_compare(Me, other)
        If c <> object_compare_undetermined Then
            Return c = 0
        End If
        assert(Not other Is Nothing)
        Return equal(v, +other)
    End Function

    Public Overloads Function Equals(ByVal other As T) As Boolean Implements IEquatable(Of T).Equals
        Return equal(v, other)
    End Function

    Public Overrides Function Equals(ByVal obj As Object) As Boolean
        If obj Is Nothing Then
            Return False
        End If
        Dim r As reverse(Of T) = Nothing
        If cast(obj, r) Then
            Return Equals(r)
        End If
        Dim x As T = Nothing
        If cast(obj, x) Then
            Return Equals(x)
        End If
        Return False
    End Function

    Public Overrides Function ToString() As String
        Return strcat("reverse(", v, ")")
    End Function

    Public Overrides Function GetHashCode() As Int32
        Return Not uint32_int32(fast_to_uint32(Of T).on(v))
    End Function

    Public Function Clone() As Object Implements ICloneable.Clone
        Return CloneT()
    End Function

    Public Function CloneT() As reverse(Of T) Implements ICloneable(Of reverse(Of T)).Clone
        Return reverse.[New](copy_no_error(v))
    End Function
End Class
