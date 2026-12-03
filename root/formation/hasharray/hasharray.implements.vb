
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.template

Partial Public Class hasharray(Of T,
                                  _UNIQUE As _boolean,
                                  _HASHER As _to_uint32(Of T),
                                  _EQUALER As _equaler(Of T))
    Implements ICloneable,
               ICloneable(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)),
               IEquatable(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER))

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function Clone() As Object Implements ICloneable.Clone
        Return CloneT()
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Function CloneT() As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER) _
                             Implements ICloneable(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)).Clone
        Return clone(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER))()
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Protected Function clone(Of R As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER))() As R
        Return copy_constructor(Of R).invoke(v.CloneT(), s, c)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Protected Shared Function move(Of R As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER))(ByVal v As R) As R
        If v Is Nothing Then
            Return Nothing
        End If
        Dim o As R = copy_constructor(Of R).invoke(const_array(Of vector(Of hasher_node)).move(v.v), v.s, v.c)
        v.v = Nothing
        v.c = 0
        v.clear()
        Return o
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Shared Function move(ByVal v As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)) _
                               As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)
        Return move(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER))(v)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Shared Function swap(ByVal this As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER),
                                ByVal that As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)) As Boolean
        If this Is Nothing OrElse that Is Nothing Then
            Return False
        End If

        _swap.swap(this.v, that.v)
        _swap.swap(this.s, that.s)
        _swap.swap(this.c, that.c)
        Return True
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Overrides Function ToString() As String
        Dim r As New StringBuilder("[")
        Dim first As Boolean = True
        Dim i As UInt32 = 0
        While i < v.size()
            Dim rc As UInt32 = row_count(i)
            Dim j As UInt32 = 0
            While j < rc
                Dim n As hasher_node = v(i)(j)
                If Not n Is Nothing Then
                    If Not first Then
                        r.Append(", ")
                    End If
                    first = False
                    r.Append(Convert.ToString(n))
                End If
                j += uint32_1
            End While
            i += uint32_1
        End While
        r.Append("]"c)
        Return r.ToString()
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Shared Function from_obj_or_null(ByVal obj As Object) As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)
        Return direct_cast(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER))(obj, False)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Overrides Function Equals(ByVal other As Object) As Boolean
        Return Equals(from_obj_or_null(other))
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Private Function count_node(ByVal n As hasher_node) As UInt32
        Dim column As UInt32 = hash(n)
        Dim rc As UInt32 = row_count(column)
        Dim count As UInt32 = 0
        Dim row As UInt32 = 0
        While row < rc
            If cell_is(column, row, n) Then
                count += uint32_1
            End If
            row += uint32_1
        End While
        Return count
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Overrides Function GetHashCode() As Int32
        Dim h As UInt64 = size()
        For i As UInt32 = 0 To v.size() - uint32_1
            Dim rc As UInt32 = row_count(i)
            Dim j As UInt32 = 0
            While j < rc
                Dim n As hasher_node = v(i)(j)
                If Not n Is Nothing Then
                    h = (h + (CULng(n.hash_code()) * 2654435761UL)) And max_uint32
                End If
                j += uint32_1
            End While
        Next
        Return uint32_int32(CUInt(h))
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    Public Overloads Function Equals(ByVal other As hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)) As Boolean _
                                    Implements IEquatable(Of hasharray(Of T, _UNIQUE, _HASHER, _EQUALER)).Equals
        If other Is Nothing Then
            Return False
        End If
        If object_compare(Me, other) = 0 Then
            Return True
        End If
        If Not Me.GetType() Is other.GetType() Then
            Return False
        End If
        If size() <> other.size() Then
            Return False
        End If
        If empty() Then
            Return True
        End If
        For i As UInt32 = 0 To v.size() - uint32_1
            Dim rc As UInt32 = row_count(i)
            Dim j As UInt32 = 0
            While j < rc
                Dim n As hasher_node = v(i)(j)
                If Not n Is Nothing Then
                    If unique Then
                        Dim row As UInt32 = 0
                        If Not other.find_first_cell(n, other.hash(n), row) Then
                            Return False
                        End If
                    ElseIf count_node(n) <> other.count_node(n) Then
                        Return False
                    End If
                End If
                j += uint32_1
            End While
        Next
        Return True
    End Function
End Class
