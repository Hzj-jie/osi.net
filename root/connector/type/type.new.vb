
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports osi.root.constants

Public Module _type
    Private Function pure_assembly_name(ByVal name As String) As String
        assert(Not name.null_or_empty())
        Dim index As Int32 = name.IndexOf(character.comma)
        If index = npos Then
            Return name
        Else
            Return strleft(name, CUInt(index))
        End If
    End Function

    Private Function merge_type_name_with_assembly(ByVal type_name As String, ByVal assembly_name As String) As String
        Return strcat(type_name, character.comma, character.blank, assembly_name)
    End Function

    Private Function create(ByVal type_name As String, ByVal assembly As Assembly, ByRef o As Type) As Boolean
        Dim t As Type = Nothing
        Try
            If assembly Is Nothing Then
                t = Type.GetType(type_name)
            Else
                t = assembly.GetType(type_name)
            End If
        Catch ex As Exception
            raise_error(error_type.warning, "Type.GetType(", type_name, ") throws exception ", ex.details())
            Return False
        End Try
        If t Is Nothing Then
            Return False
        End If
        o = t
        Return True
    End Function

    <Extension()> Public Function [New](ByRef o As Type,
                                        ByVal assembly As Assembly,
                                        ByVal type_name As String) As Boolean
        If type_name.null_or_empty() Then
            Return False
        End If

        If create(type_name, assembly, o) Then
            Return True
        End If

        If assembly Is Nothing AndAlso Not strcontains(type_name, character.comma) Then
            Dim index As Int32 = type_name.LastIndexOf(character.dot)
            If index > 0 Then
                Return create(merge_type_name_with_assembly(type_name, strleft(type_name, CUInt(index))), assembly, o)
            End If
        End If

        Return False
    End Function

    <Extension()> Public Function [New](ByRef o As Type, ByVal type_name As String) As Boolean
        Return [New](o, [default](Of Assembly).null, type_name)
    End Function

    <Extension()> Public Function [New](ByRef o As Type,
                                        ByVal assembly As Assembly,
                                        ByVal type_name As String,
                                        ByVal assembly_name As String) As Boolean
        If type_name.null_or_empty() Then
            Return False
        End If

        If assembly_name.null_or_empty() Then
            Return [New](o, assembly, type_name)
        End If

        Dim full_type_name As String = Nothing
        If strstartwith(type_name, character.dot) Then
            full_type_name = strcat(pure_assembly_name(assembly_name), type_name)
        Else
            full_type_name = type_name
        End If

        If assembly Is Nothing Then
            full_type_name = merge_type_name_with_assembly(full_type_name, assembly_name)
        End If

        Return create(full_type_name, assembly, o)
    End Function

    <Extension()> Public Function [New](ByRef o As Type,
                                        ByVal type_name As String,
                                        ByVal assembly_name As String) As Boolean
        Return [New](o, Nothing, type_name, assembly_name)
    End Function
End Module
