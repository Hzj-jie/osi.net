
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector

Partial Public NotInheritable Class big_udec
    Public Overrides Function Equals(ByVal obj As Object) As Boolean
        Return equal(cast(Of big_udec)().from(obj, False))
    End Function

    Public Overrides Function GetHashCode() As Int32
        If is_zero() Then
            Return 0
        End If
        Dim rn As big_uint = n.CloneT()
        Dim rd As big_uint = d.CloneT()
        reduce_fraction(rn, rd)
        Return rn.GetHashCode() Xor rd.GetHashCode()
    End Function

    Public Overrides Function ToString() As String
        Return str()
    End Function
End Class
