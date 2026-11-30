
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.tcp
Imports osi.service.transmitter

<test>
Public NotInheritable Class client_sensor_test
    <test>
    Private Shared Sub stream_sensor_handles_idle_data_eof_and_close()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim client As TcpClient = Nothing
        Dim server As TcpClient = Nothing
        Dim p As powerpoint = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            client = New TcpClient()
            client.Connect(IPAddress.Loopback, port)
            server = listener.AcceptTcpClient()

            assertion.is_true(powerpoint.create(New var(strcat("--port=", rnd_port())), p))
            Dim s As sensor = client_sensor.stream_sensor(client, p)

            Dim pending As New ref(Of Boolean)(True)
            assertion.is_true(async_sync(s.sense(pending, 50)))
            assertion.is_false(+pending)

            server.GetStream().Write(New Byte() {77}, 0, 1)
            pending.set(False)
            assertion.is_true(async_sync(s.sense(pending, seconds_to_milliseconds(2))))
            assertion.is_true(+pending)

            Dim buf(0) As Byte
            assertion.equal(client.GetStream().Read(buf, 0, 1), 1)
            assertion.equal(buf(0), CByte(77))

            server.Client.Shutdown(SocketShutdown.Send)
            server.Close()
            server = Nothing

            pending.set(True)
            assertion.is_false(async_sync(s.sense(pending, seconds_to_milliseconds(2))))
            assertion.is_false(async_sync(s.sense(pending, npos)))
            assertion.is_false(async_sync(s.sense()))
        Finally
            If Not p Is Nothing Then
                p.close()
            End If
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
