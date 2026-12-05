
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.tcp
Imports osi.service.transmitter

<test>
Public NotInheritable Class client_flow_adapter_test
    Private NotInheritable Class staged_flow
        Implements flow

        Private ReadOnly send_handler As Func(Of ref(Of UInt32), event_comb)
        Private ReadOnly receive_handler As Func(Of ref(Of UInt32), event_comb)

        Public Sub New(ByVal send_handler As Func(Of ref(Of UInt32), event_comb),
                       ByVal receive_handler As Func(Of ref(Of UInt32), event_comb))
            Me.send_handler = send_handler
            Me.receive_handler = receive_handler
        End Sub

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow.send
            Return send_handler(sent)
        End Function

        Public Function receive(ByVal buff() As Byte,
                                ByVal offset As UInt32,
                                ByVal count As UInt32,
                                ByVal result As ref(Of UInt32)) As event_comb Implements flow.receive
            Return receive_handler(result)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements flow.sense
            Return sync_async(Sub()
                                  If Not pending Is Nothing Then
                                      pending.set(True)
                                  End If
                              End Sub)
        End Function
    End Class

    Private Shared Sub replace_inner_flow(ByVal adapter As client_flow_adapter, ByVal inner As flow)
        Dim f_field As FieldInfo =
            GetType(client_flow_adapter).GetField("f", BindingFlags.Instance Or BindingFlags.NonPublic)
        assert(Not f_field Is Nothing)
        f_field.SetValue(adapter, inner)
    End Sub

    Private Shared Function receive_exact(ByVal f As client_flow_adapter,
                                          ByVal buff() As Byte,
                                          ByVal expected As UInt32) As Boolean
        Dim total As UInt32 = uint32_0
        Dim n As New ref(Of UInt32)()
        Return sleep_wait_until(Function() As Boolean
                                    If Not async_sync(f.receive(buff, total, expected - total, n)) Then
                                        Return False
                                    End If
                                    total += +n
                                    Return total = expected
                                End Function,
                                1,
                                seconds_to_milliseconds(5))
    End Function

    <test>
    Private Shared Sub send_and_receive_stage_counts_and_preserve_sentinels_on_failure()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim client As TcpClient = Nothing
        Dim server As TcpClient = Nothing
        Dim client2 As TcpClient = Nothing
        Dim server2 As TcpClient = Nothing
        Dim p As powerpoint = Nothing
        Dim send_gate As New signal_event()
        Dim recv_gate As New signal_event()
        Dim late_send_ec As event_comb = Nothing
        Dim late_recv_ec As event_comb = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            assertion.is_true(powerpoint.create(New var(strcat("--port=", rnd_port())), p))

            client = New TcpClient()
            client.Connect(IPAddress.Loopback, port)
            server = listener.AcceptTcpClient()
            Dim c_flow As New client_flow_adapter(client, p)
            Dim s_flow As New client_flow_adapter(server, p)

            Dim payload() As Byte = {11, 22, 33, 44}
            Dim sent As New ref(Of UInt32)()
            assertion.is_true(async_sync(c_flow.send(payload, 0UI, 4UI, sent)))
            assertion.equal(+sent, 4UI)

            Dim recv_buf(3) As Byte
            assertion.is_true(receive_exact(s_flow, recv_buf, 4UI))
            assertion.array_equal(recv_buf, payload)

            ' Null output refs succeed without error.
            assertion.is_true(async_sync(c_flow.send(New Byte() {55}, 0UI, 1UI, Nothing)))
            Dim one_buf(0) As Byte
            assertion.is_true(sleep_wait_until(Function() As Boolean
                                                   If Not async_sync(s_flow.receive(one_buf, 0UI, 1UI, Nothing)) Then
                                                       Return False
                                                   End If
                                                   Return one_buf(0) = CByte(55)
                                               End Function,
                                               1,
                                               seconds_to_milliseconds(5)))

            ' Out-of-bounds offset/count and closed socket preserve caller sentinels.
            Dim sentinel_sent As New ref(Of UInt32)(77UI)
            assertion.is_false(async_sync(c_flow.send(payload, 5UI, 1UI, sentinel_sent)))
            assertion.equal(+sentinel_sent, 77UI)

            Dim sentinel_recv As New ref(Of UInt32)(88UI)
            assertion.is_false(async_sync(s_flow.receive(recv_buf, 5UI, 1UI, sentinel_recv)))
            assertion.equal(+sentinel_recv, 88UI)

            client.Close()
            server.Close()
            assertion.is_false(async_sync(c_flow.send(payload, 0UI, 4UI, sentinel_sent)))
            assertion.equal(+sentinel_sent, 77UI)
            assertion.is_false(async_sync(s_flow.receive(recv_buf, 0UI, 4UI, sentinel_recv)))
            assertion.equal(+sentinel_recv, 88UI)

            ' Failing inner flow mutating its output ref must not clobber caller sentinels.
            client2 = New TcpClient()
            client2.Connect(IPAddress.Loopback, port)
            server2 = listener.AcceptTcpClient()
            Dim staged_fail As New client_flow_adapter(client2, p)
            replace_inner_flow(staged_fail,
                               New staged_flow(Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   Return sync_async(Function() As Boolean
                                                                         r.set(123UI)
                                                                         Return False
                                                                     End Function)
                                               End Function,
                                               Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   Return sync_async(Function() As Boolean
                                                                         r.set(234UI)
                                                                         Return False
                                                                     End Function)
                                               End Function))
            assertion.is_false(async_sync(staged_fail.send(payload, 0UI, 4UI, sentinel_sent)))
            assertion.equal(+sentinel_sent, 77UI)
            assertion.is_false(async_sync(staged_fail.receive(recv_buf, 0UI, 4UI, sentinel_recv)))
            assertion.equal(+sentinel_recv, 88UI)

            ' Timed-out send and receive preserve caller sentinels even when the inner flow later writes and succeeds.
            Dim send_started As New signal_event()
            Dim recv_started As New signal_event()
            Dim staged_late As New client_flow_adapter(server2, p)
            replace_inner_flow(staged_late,
                               New staged_flow(Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   late_send_ec = New event_comb(
                                                       Function() As Boolean
                                                           send_started.mark()
                                                           Return waitfor(send_gate) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           r.set(345UI)
                                                           Return goto_end()
                                                       End Function)
                                                   Return late_send_ec
                                               End Function,
                                               Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   late_recv_ec = New event_comb(
                                                       Function() As Boolean
                                                           recv_started.mark()
                                                           Return waitfor(recv_gate) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           r.set(456UI)
                                                           Return goto_end()
                                                       End Function)
                                                   Return late_recv_ec
                                               End Function))

            Dim send_ec As event_comb = staged_late.send(payload, 0UI, 4UI, sentinel_sent)
            assert_begin(send_ec)
            assertion.is_true(send_started.wait(seconds_to_milliseconds(10)))
            send_ec.cancellation_control.timeout(50)
            If assertion.is_true(sleep_wait_until(Function() send_ec.end(), 1, seconds_to_milliseconds(10))) Then
                assertion.is_false(send_ec.end_result())
            End If
            assertion.equal(+sentinel_sent, 77UI)
            send_gate.mark()
            assertion.is_true(sleep_wait_until(Function() late_send_ec.end(), 1, seconds_to_milliseconds(10)))
            assertion.equal(+sentinel_sent, 77UI)

            Dim rec_ec As event_comb = staged_late.receive(recv_buf, 0UI, 4UI, sentinel_recv)
            assert_begin(rec_ec)
            assertion.is_true(recv_started.wait(seconds_to_milliseconds(10)))
            rec_ec.cancellation_control.timeout(50)
            If assertion.is_true(sleep_wait_until(Function() rec_ec.end(), 1, seconds_to_milliseconds(10))) Then
                assertion.is_false(rec_ec.end_result())
            End If
            assertion.equal(+sentinel_recv, 88UI)
            recv_gate.mark()
            assertion.is_true(sleep_wait_until(Function() late_recv_ec.end(), 1, seconds_to_milliseconds(10)))
            assertion.equal(+sentinel_recv, 88UI)
        Finally
            send_gate.mark()
            recv_gate.mark()
            If Not late_send_ec Is Nothing Then
                sleep_wait_until(Function() late_send_ec.end(), 1, seconds_to_milliseconds(5))
            End If
            If Not late_recv_ec Is Nothing Then
                sleep_wait_until(Function() late_recv_ec.end(), 1, seconds_to_milliseconds(5))
            End If
            If Not p Is Nothing Then
                p.close()
            End If
            If Not client Is Nothing Then
                client.Close()
            End If
            If Not server Is Nothing Then
                server.Close()
            End If
            If Not client2 Is Nothing Then
                client2.Close()
            End If
            If Not server2 Is Nothing Then
                server2.Close()
            End If
            listener.Stop()
        End Try
    End Sub

    <test>
    Private Shared Sub receive_reads_buffered_bytes_then_fails_promptly_on_peer_fin_and_close()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim client As TcpClient = Nothing
        Dim server As TcpClient = Nothing
        Dim client2 As TcpClient = Nothing
        Dim server2 As TcpClient = Nothing
        Dim p As powerpoint = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            assertion.is_true(powerpoint.create(New var(strcat("--port=", rnd_port())), p))

            client = New TcpClient()
            client.Connect(IPAddress.Loopback, port)
            server = listener.AcceptTcpClient()
            Dim c_flow As New client_flow_adapter(client, p)

            Dim payload() As Byte = {10, 20, 30, 40}
            server.GetStream().Write(payload, 0, payload.Length)
            server.Client.Shutdown(SocketShutdown.Send)

            Dim recv_buf(3) As Byte
            assertion.is_true(receive_exact(c_flow, recv_buf, 4UI))
            assertion.array_equal(recv_buf, payload)

            Using assertion.timelimited_operation(0, 2000)
                assertion.is_true(client.Client.Poll(2000000, SelectMode.SelectRead))
                Dim sentinel As New ref(Of UInt32)(88UI)
                assertion.is_false(async_sync(c_flow.receive(recv_buf, 0UI, 4UI, sentinel)))
                assertion.equal(+sentinel, 88UI)
            End Using

            client2 = New TcpClient()
            client2.Connect(IPAddress.Loopback, port)
            server2 = listener.AcceptTcpClient()
            Dim c_flow2 As New client_flow_adapter(client2, p)

            server2.Close()
            server2 = Nothing

            Using assertion.timelimited_operation(0, 2000)
                assertion.is_true(client2.Client.Poll(2000000, SelectMode.SelectRead))
                Dim sentinel2 As New ref(Of UInt32)(99UI)
                assertion.is_false(async_sync(c_flow2.receive(recv_buf, 0UI, 4UI, sentinel2)))
                assertion.equal(+sentinel2, 99UI)
            End Using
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
            If Not client2 Is Nothing Then
                client2.Close()
            End If
            If Not server2 Is Nothing Then
                server2.Close()
            End If
            listener.Stop()
        End Try
    End Sub

    <test>
    Private Shared Sub finish_cancels_timed_out_inner_flow_shuts_down_socket_and_preserves_sentinels()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim c_send As TcpClient = Nothing
        Dim s_send As TcpClient = Nothing
        Dim c_recv As TcpClient = Nothing
        Dim s_recv As TcpClient = Nothing
        Dim p As powerpoint = Nothing
        Dim send_gate As New signal_event()
        Dim recv_gate As New signal_event()
        Dim inner_send_ec As event_comb = Nothing
        Dim inner_recv_ec As event_comb = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            assertion.is_true(powerpoint.create(
                                  New var(strcat("--port=", rnd_port(),
                                                 " --ipv4=true --send-rate-sec=1000 --receive-rate-sec=1000")),
                                  p))
            assertion.more(p.send_timeout_ms(4), 0L)
            assertion.less(p.send_timeout_ms(4), 500L)
            assertion.more(p.receive_timeout_ms(4), 0L)
            assertion.less(p.receive_timeout_ms(4), 500L)

            Dim payload() As Byte = {1, 2, 3, 4}
            Dim recv_buf(3) As Byte

            ' Timed-out send cancels inner_send_ec promptly, shuts down socket, and preserves sentinel.
            c_send = New TcpClient()
            c_send.Connect(IPAddress.Loopback, port)
            s_send = listener.AcceptTcpClient()
            Dim send_started As New signal_event()
            Dim send_adapter As New client_flow_adapter(c_send, p)
            replace_inner_flow(send_adapter,
                               New staged_flow(Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   inner_send_ec = New event_comb(
                                                       Function() As Boolean
                                                           send_started.mark()
                                                           Return waitfor(send_gate) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           r.set(4UI)
                                                           Return goto_end()
                                                       End Function)
                                                   Return inner_send_ec
                                               End Function,
                                               Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   Return event_comb.failed()
                                               End Function))
            Dim sent As New ref(Of UInt32)(77UI)
            Using assertion.timelimited_operation(0, 2000)
                Dim ec As event_comb = send_adapter.send(payload, 0UI, 4UI, sent)
                assert_begin(ec)
                assertion.is_true(send_started.wait(2000))
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() inner_send_ec.end(), 1, 2000)) Then
                    assertion.is_false(inner_send_ec.end_result())
                End If
            End Using
            assertion.equal(+sent, 77UI)
            Dim probe(0) As Byte
            assertion.is_true(s_send.Client.Poll(2000000, SelectMode.SelectRead))
            assertion.equal(s_send.Client.Receive(probe), 0)

            ' Timed-out receive cancels inner_recv_ec promptly, shuts down socket, and preserves sentinel.
            c_recv = New TcpClient()
            c_recv.Connect(IPAddress.Loopback, port)
            s_recv = listener.AcceptTcpClient()
            Dim recv_started As New signal_event()
            Dim recv_adapter As New client_flow_adapter(c_recv, p)
            replace_inner_flow(recv_adapter,
                               New staged_flow(Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   Return event_comb.failed()
                                               End Function,
                                               Function(ByVal r As ref(Of UInt32)) As event_comb
                                                   inner_recv_ec = New event_comb(
                                                       Function() As Boolean
                                                           recv_started.mark()
                                                           Return waitfor(recv_gate) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           r.set(4UI)
                                                           Return goto_end()
                                                       End Function)
                                                   Return inner_recv_ec
                                               End Function))
            Dim received As New ref(Of UInt32)(88UI)
            Using assertion.timelimited_operation(0, 2000)
                Dim ec As event_comb = recv_adapter.receive(recv_buf, 0UI, 4UI, received)
                assert_begin(ec)
                assertion.is_true(recv_started.wait(2000))
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() inner_recv_ec.end(), 1, 2000)) Then
                    assertion.is_false(inner_recv_ec.end_result())
                End If
            End Using
            assertion.equal(+received, 88UI)
            assertion.is_true(s_recv.Client.Poll(2000000, SelectMode.SelectRead))
            assertion.equal(s_recv.Client.Receive(probe), 0)
        Finally
            send_gate.mark()
            recv_gate.mark()
            If Not inner_send_ec Is Nothing Then
                sleep_wait_until(Function() inner_send_ec.end(), 1, 2000)
            End If
            If Not inner_recv_ec Is Nothing Then
                sleep_wait_until(Function() inner_recv_ec.end(), 1, 2000)
            End If
            If Not p Is Nothing Then
                p.close()
            End If
            If Not c_send Is Nothing Then
                c_send.Close()
            End If
            If Not s_send Is Nothing Then
                s_send.Close()
            End If
            If Not c_recv Is Nothing Then
                c_recv.Close()
            End If
            If Not s_recv Is Nothing Then
                s_recv.Close()
            End If
            listener.Stop()
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
