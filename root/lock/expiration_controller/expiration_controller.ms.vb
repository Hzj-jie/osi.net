
Imports System.Threading
Imports osi.root.constants
Imports osi.root.connector

Partial Public MustInherit Class expiration_controller
    Private NotInheritable Class ms
        Inherits expiration_controller

        Private Shadows ReadOnly ms As Int64
        Private start_ms As Int64

        Public Sub New(ByVal ms As Int64)
            Me.ms = ms
            start_ms = npos
        End Sub

        Public Overrides Function expired() As Boolean
            If ms >= 0 Then
                Dim s As Int64 = atomic.read(start_ms)
                If s = npos Then
                    Dim now As Int64 = nowadays.milliseconds()
                    Dim prev As Int64 = Interlocked.CompareExchange(start_ms, now, npos)
                    s = If(prev = npos, now, prev)
                End If
                Return nowadays.milliseconds() - s > ms
            Else
                Return True
            End If
        End Function
    End Class
End Class
