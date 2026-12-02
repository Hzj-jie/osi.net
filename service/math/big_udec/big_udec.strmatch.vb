
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants

Partial Public NotInheritable Class big_udec
    Public Function str_match(ByVal s As String, Optional ByVal str_base As Byte = constants.str_base) As UInt32
        If s.null_or_empty() OrElse Not support_base(str_base) Then
            Return uint32_0
        End If
        Dim i As UInt32 = 0
        Dim first As Boolean = True
        Dim n As big_uint = Me.n.CloneT()
        While True
            Dim r As big_uint = Nothing
            n.assert_divide(d, r)
            Dim c As String = n.str(str_base)
            If Not s.strsame(i, c, 0, c.strlen()) Then
                Dim j As UInt32 = 0
                While j < c.strlen() AndAlso i < s.strlen() AndAlso s(CInt(i)) = c(CInt(j))
                    i += uint32_1
                    j += uint32_1
                End While
                Return i
            End If
            i += c.strlen()
            If first Then
                first = False
                If Not s.strsame(i, character.dot, 0, character.dot.ToString().strlen()) Then
                    Return i
                End If
                i += character.dot.ToString().strlen()
            End If
            n = r
            n.multiply(str_base)
        End While
        assert(False)
        Return 0
    End Function
End Class
