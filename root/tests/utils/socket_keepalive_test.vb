
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net.Sockets
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class socket_keepalive_test
    <test>
    Private Shared Sub set_keepalive_toggles_socket_option()
        assertion.is_false(DirectCast(Nothing, Socket).set_keepalive(True))
        Using s As New Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
            assertion.is_true(s.set_keepalive(True))
            assertion.not_equal(Convert.ToInt32(s.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive)), 0)
            assertion.is_true(s.set_keepalive(False))
            assertion.equal(Convert.ToInt32(s.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive)), 0)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
