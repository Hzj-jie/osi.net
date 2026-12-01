
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants

Public NotInheritable Class combinatories
    Private Shared Function gcd(ByVal a As UInt64, ByVal b As UInt64) As UInt64
        While b <> uint64_0
            Dim t As UInt64 = a Mod b
            a = b
            b = t
        End While
        Return a
    End Function

    Public Shared Function [of](ByVal n As UInt64, ByVal k As UInt64) As UInt64
        assert(k <= n)
        If n = k OrElse k = 0 Then
            Return 1
        End If
        If k > (n >> 1) Then
            Return [of](n, n - k)
        End If
        Dim r As UInt64 = 1
        For i As UInt64 = 0 To k - uint64_1
            Dim d As UInt64 = i + uint64_1
            Dim g As UInt64 = gcd(r, d)
            r = (r \ g) * ((n - i) \ (d \ g))
        Next
        Return r
    End Function

    Private Sub New()
    End Sub
End Class
