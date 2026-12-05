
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

<test>
Public NotInheritable Class socket_sensor_fin_test
    <test>
    Private Shared Sub socket_sensor_handles_idle_data_buffered_fin_eof_and_close()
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
            Dim s As sensor = client_sensor.socket_sensor(client, p)

            Dim pending As New ref(Of Boolean)(True)
            assertion.is_true(async_sync(s.sense(pending, 50)))
            assertion.is_false(+pending)

            server.GetStream().Write(New Byte() {77}, 0, 1)
            pending.set(False)
            assertion.is_true(async_sync(s.sense(pending, seconds_to_milliseconds(2))))
            assertion.is_true(+pending)

            Dim buf(1) As Byte
            assertion.equal(client.GetStream().Read(buf, 0, 1), 1)
            assertion.equal(buf(0), CByte(77))

            server.GetStream().Write(New Byte() {88, 99}, 0, 2)
            server.Client.Shutdown(SocketShutdown.Send)
            pending.set(False)
            assertion.is_true(async_sync(s.sense(pending, seconds_to_milliseconds(2))))
            assertion.is_true(+pending)

            Dim total As Int32 = 0
            While total < 2
                Dim n As Int32 = client.GetStream().Read(buf, total, 2 - total)
                assertion.more(n, 0)
                total += n
            End While
            assertion.equal(buf(0), CByte(88))
            assertion.equal(buf(1), CByte(99))

            Using assertion.timelimited_operation(0, 2000)
                assertion.is_true(client.Client.Poll(2000000, SelectMode.SelectRead))
                pending.set(True)
                assertion.is_false(async_sync(s.sense(pending, seconds_to_milliseconds(2))))
                assertion.is_true(+pending)
                assertion.is_false(async_sync(s.sense(pending, npos)))
                assertion.is_true(+pending)
                assertion.is_false(async_sync(s.sense()))
            End Using

            client.Close()
            client = Nothing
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

<test>
Public NotInheritable Class stream_sensor_cancel_test
    <test>
    Private Shared Sub stream_sensor_forwards_external_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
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
                Dim ec As event_comb = s.sense(pending, npos)
                Using assertion.timelimited_operation(0, 2000)
                    assert_begin(ec)
                    assertion.is_true(sleep_wait_until(Function() ec.pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                End Using
                assertion.is_true(+pending)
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
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
