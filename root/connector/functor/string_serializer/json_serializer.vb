
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.delegates

Public NotInheritable Class json_serializer
    Public Shared Sub register(Of T)(ByVal to_str As Func(Of T, StringWriter, Boolean))
        json_serializer(Of T).register(to_str)
    End Sub

    Public Shared Sub register(Of T)(ByVal to_str As Action(Of T, StringWriter))
        json_serializer(Of T).register(to_str)
    End Sub

    Public Shared Sub register(Of T)(ByVal from_str As _do_val_ref(Of StringReader, T, Boolean))
        json_serializer(Of T).register(from_str)
    End Sub

    Public Shared Function from_str(Of T)(ByVal i As StringReader, ByRef o As T) As Boolean
        Return json_serializer(Of T).r.from_str(i, o)
    End Function

    Public Shared Function from_str(Of T)(ByVal i As String, ByRef o As T) As Boolean
        Return json_serializer(Of T).r.from_str(i, o)
    End Function

    Public Shared Function to_str(Of T)(ByVal i As T, ByVal o As StringWriter) As Boolean
        Return json_serializer(Of T).r.to_str(i, o)
    End Function

    Public Shared Function to_str(Of T)(ByVal i As T) As String
        Return json_serializer(Of T).r.to_str(i)
    End Function

    Private Sub New()
    End Sub
End Class

' From or to json strings, with type information. This serializer works with both simple types and complex structures.
Partial Public NotInheritable Class json_serializer(Of T)
    Inherits string_serializer(Of T, json_serializer(Of T))

    Public Shared ReadOnly r As json_serializer(Of T) = New json_serializer(Of T)()

    Private Shared Function serialize_array(ByVal a As Array,
                                            ByVal indices() As Int32,
                                            ByVal dim_idx As Int32,
                                            ByVal o As StringWriter) As Boolean
        o.Write("[")
        Dim lb As Int32 = a.GetLowerBound(dim_idx)
        For j As Int32 = lb To a.GetUpperBound(dim_idx)
            If j > lb Then
                o.Write(",")
            End If
            indices(dim_idx) = j
            If dim_idx + 1 < a.Rank() Then
                If Not serialize_array(a, indices, dim_idx + 1, o) Then
                    Return False
                End If
            Else
                Dim v As Object = a.GetValue(indices)
                If v Is Nothing Then
                    o.Write("null")
                ElseIf Not type_json_serializer.r.to_str(v.GetType(), False, v, o) Then
                    Return False
                End If
            End If
        Next
        o.Write("]")
        Return True
    End Function

    Protected Overrides Function to_str() As Func(Of T, StringWriter, Boolean)
        If type_info(Of T).can_cast_to_array_type Then
            Return Function(ByVal i As T, ByVal o As StringWriter) As Boolean
                       Dim a As Array = direct_cast(Of Array)(i)
                       If a Is Nothing Then
                           o.Write("[]")
                           Return True
                       End If
                       Return serialize_array(a, New Int32(a.Rank() - 1) {}, 0, o)
                   End Function
        End If
        Return MyBase.to_str()
    End Function

    ' TODO: Implementation.
    Protected Overrides Function from_str() As _do_val_ref(Of StringReader, T, Boolean)
        Return MyBase.from_str()
    End Function

    Protected Sub New()
    End Sub
End Class
