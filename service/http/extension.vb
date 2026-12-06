
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector

Public Module _extension
    <Extension()> Public Function parse_charset(ByVal content_type As String,
                                                ByRef result As String) As Boolean
        If content_type.null_or_empty() Then
            Return False
        End If
        For Each part As String In content_type.Split(";"c)
            Dim k As String = Nothing
            Dim v As String = Nothing
            If strsep(part, k, v, "=") AndAlso
               Not k.null_or_empty() AndAlso
               strsame(k.Trim(), "charset", False) Then
                v = v.Trim()
                If v.Length() >= 2 AndAlso v(0) = """"c AndAlso v(v.Length() - 1) = """"c Then
                    v = v.Substring(1, v.Length() - 2).Trim()
                End If
                If Not v.null_or_empty() Then
                    result = v
                    Return True
                End If
                Return False
            End If
        Next
        Return False
    End Function

    ' Return true if there is a 'charset=' in content_type, and the encoding is supported by the system.
    <Extension()> Public Function parse_encoding(ByVal content_type As String,
                                                 ByRef e As Text.Encoding) As Boolean
        Return parse_charset(content_type, content_type) AndAlso
               try_get_encoding(content_type, e)
    End Function
End Module
