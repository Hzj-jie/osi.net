
Option Explicit On
Option Infer Off
Option Strict On

Partial Public NotInheritable Class rlexer
    Public Function define(ByVal regex As regex) As Boolean
        If regex Is Nothing Then
            Return False
        End If
        rs.emplace_back(regex)
        Return True
    End Function
End Class
