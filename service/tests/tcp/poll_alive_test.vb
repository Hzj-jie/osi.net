
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.tcp

<test>
Public NotInheritable Class poll_alive_test
    <test>
    Private Shared Sub detects_open_buffered_and_gracefully_closed_peer()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim client As TcpClient = Nothing
        Dim server As TcpClient = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            client = New TcpClient()
            client.Connect(IPAddress.Loopback, port)
            server = listener.AcceptTcpClient()

            assertion.is_true(client.poll_alive())
            assertion.is_true(server.poll_alive())

            server.GetStream().Write(New Byte() {42}, 0, 1)
            Dim waited_ms As Int32 = 0
            While client.Available() = 0 AndAlso waited_ms < 2000
                sleep(5)
                waited_ms += 5
            End While
            assertion.more(client.Available(), 0)
            assertion.is_true(client.poll_alive())

            Dim b(0) As Byte
            assertion.equal(client.GetStream().Read(b, 0, 1), 1)
            assertion.equal(b(0), CByte(42))
            assertion.is_true(client.poll_alive())

            server.Client.Shutdown(SocketShutdown.Send)
            server.Close()
            server = Nothing

            waited_ms = 0
            While Not client.Client.Poll(0, SelectMode.SelectRead) AndAlso waited_ms < 2000
                sleep(5)
                waited_ms += 5
            End While
            assertion.is_true(client.Client.Poll(0, SelectMode.SelectRead))
            assertion.equal(client.Available(), 0)
            assertion.is_false(client.poll_alive())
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

    Private Sub New()
    End Sub
End Class
