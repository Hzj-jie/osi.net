
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.constants

Public Module _strcount
    <Extension()> Public Function strchrcount(ByVal s As String, ByVal c As Char) As Int64
        If s.null_or_empty() Then
            Return 0
        End If
        Dim i As Int64 = -1
        Dim count As Int64 = -1
        Do
            count += 1
            i = s.IndexOf(c, Convert.ToInt32(i + 1))
        Loop Until i = npos

        Return count
    End Function
End Module
