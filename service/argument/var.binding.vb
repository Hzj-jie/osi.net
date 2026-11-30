
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation

Partial Public NotInheritable Class var
    Private Function bind(ByVal i As String) As Boolean
        If i.null_or_empty() Then
            Return False
        End If
        Dim it As map(Of String, vector(Of String)).iterator = raw.begin()
        While it <> raw.end()
            If strsame(i, (+it).first, strlen((+it).first), c.case_sensitive) Then
                Dim k As String = If(c.case_sensitive, i, strtolower(i))
                If (+it).second Is Nothing Then
                    binded(k) = Nothing
                ElseIf Not binded(k) Is Nothing Then
                    binded(k).push_back((+it).second)
                End If
                raw.erase(it)
                Return True
            End If
            it += 1
        End While
        Return False
    End Function

    Public Function bind(ByVal ParamArray s() As String) As Boolean
#If 0 Then
        binded.clear()
#End If
        Dim r As Boolean = True
        For i As Int32 = 0 To array_size_i(s) - 1
            If Not bind(s(i)) Then
                r = False
            End If
        Next
        Return r
    End Function
End Class
