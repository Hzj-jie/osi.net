
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class socket_poll_test
    <test>
    Private Shared Sub poll_write_handles_large_and_negative_timeouts_without_overflow()
        assertion.is_false(DirectCast(Nothing, Socket).poll_write(0))
        assertion.is_false(DirectCast(Nothing, Socket).poll_read(0))
        assertion.is_false(DirectCast(Nothing, Socket).poll_error(0))

        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim client As TcpClient = Nothing
        Dim server As TcpClient = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            client = New TcpClient()
            client.Connect(IPAddress.Loopback, port)
            server = listener.AcceptTcpClient()

            Dim s As Socket = client.Client
            assertion.is_true(s.poll_write(0))
            assertion.is_true(s.poll_write(10))
            assertion.is_true(s.poll_write(2147483))
            assertion.is_true(s.poll_write(2147484))
            assertion.is_true(s.poll_write(CLng(max_int32)))
            assertion.is_true(s.poll_write(max_int64))
            assertion.is_true(s.poll_write(-1))
            assertion.is_true(s.poll_write(min_int64))
            assertion.is_false(s.poll_read(0))
            assertion.is_false(s.poll_error(0))
        Finally
            If Not client Is Nothing Then
                client.Close()
            End If
            If Not server Is Nothing Then
                server.Close()
            End If
            listener.Stop()
        End Try
    End Sub

    <test>
    Private Shared Sub set_buffer_size_handles_null_overflow_and_disposed_socket()
        assertion.is_false(DirectCast(Nothing, Socket).set_receive_buffer_size(16384UI))
        assertion.is_false(DirectCast(Nothing, Socket).set_send_buffer_size(16384UI))

        Dim s As New Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        Try
            assertion.is_false(s.set_receive_buffer_size(CUInt(max_int32) + uint32_1))
            assertion.is_false(s.set_send_buffer_size(CUInt(max_int32) + uint32_1))
            assertion.is_false(s.set_receive_buffer_size(max_uint32))
            assertion.is_false(s.set_send_buffer_size(max_uint32))
            assertion.is_true(s.set_receive_buffer_size(16384UI))
            assertion.is_true(s.set_send_buffer_size(16384UI))
        Finally
            s.Close()
        End Try

        assertion.is_false(s.set_receive_buffer_size(16384UI))
        assertion.is_false(s.set_send_buffer_size(16384UI))
    End Sub

    Private Sub New()
    End Sub
End Class
