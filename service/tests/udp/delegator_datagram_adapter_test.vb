
Imports System.Net
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter
Imports osi.service.udp
Imports osi.tests.service.transmitter

<test>
Public NotInheritable Class delegator_dispose_test
    <test>
    Private Shared Sub dispose_closes_udp_client()
        Dim port As UInt16 = rnd_port()
        Dim c As New UdpClient(port)
        Dim d As New delegator(Nothing, c)
        assertion.equal(d.buffered_bytes(), 0)
        d.dispose()
        assertion.equal(d.buffered_bytes(), npos)
        Using c2 As New UdpClient(port)
            assertion.equal(c2.buffered_bytes(), 0)
        End Using
    End Sub

    <test>
    Private Shared Sub fixed_source_receive_drops_unknown_without_clobbering_outputs()
        Dim recv_port As UInt16 = rnd_port()
        Dim recv_port2 As UInt16 = rnd_port()
        Dim allowed_port As UInt16 = rnd_port()
        Dim untrusted_port As UInt16 = rnd_port()
        Dim allowed_ep As New IPEndPoint(IPAddress.Loopback, allowed_port)
        Dim sentinel_bytes() As Byte = {9, 8, 7}
        Dim sentinel_ep As New IPEndPoint(IPAddress.Loopback, 12345)

        Using allowed_c As New UdpClient(allowed_port),
              untrusted_c As New UdpClient(untrusted_port)
            Dim recv_c As New UdpClient(recv_port)
            Dim d As New delegator({allowed_ep}, recv_c)
            Try
                Dim res As New ref(Of Byte())(sentinel_bytes)
                Dim src As New ref(Of IPEndPoint)(sentinel_ep)
                Dim rec_ec As event_comb = d.receive(res, src)
                assert_begin(rec_ec)
                Dim dropped() As Byte = {1, 2, 3, 4}
                untrusted_c.Send(dropped, dropped.Length, New IPEndPoint(IPAddress.Loopback, recv_port))
                sleep(50)
                assertion.is_false(rec_ec.end())
                d.dispose()
                assertion.is_true(sleep_wait_until(Function() rec_ec.end(), 1, 5000))
                assertion.is_false(rec_ec.end_result())
                assertion.reference_equal(+res, sentinel_bytes)
                assertion.reference_equal(+src, sentinel_ep)
            Finally
                d.dispose()
            End Try

            Dim recv_c2 As New UdpClient(recv_port2)
            Dim d2 As New delegator({allowed_ep}, recv_c2)
            Try
                Dim res2 As New ref(Of Byte())(sentinel_bytes)
                Dim src2 As New ref(Of IPEndPoint)(sentinel_ep)
                Dim rec_ec2 As event_comb = d2.receive(res2, src2)
                assert_begin(rec_ec2)
                Dim dropped2() As Byte = {5, 5, 5}
                untrusted_c.Send(dropped2, dropped2.Length, New IPEndPoint(IPAddress.Loopback, recv_port2))
                sleep(30)
                assertion.is_false(rec_ec2.end())
                assertion.reference_equal(+res2, sentinel_bytes)
                assertion.reference_equal(+src2, sentinel_ep)

                Dim trusted() As Byte = {42, 43, 44}
                allowed_c.Send(trusted, trusted.Length, New IPEndPoint(IPAddress.Loopback, recv_port2))
                assertion.is_true(sleep_wait_until(Function() rec_ec2.end(), 1, 5000))
                assertion.is_true(rec_ec2.end_result())
                assertion.array_equal(+res2, trusted)
                assertion.equal((+src2).Port(), CInt(allowed_port))
            Finally
                d2.dispose()
            End Try
        End Using
    End Sub
End Class

<test>
Public NotInheritable Class delegator_bidirectional_send_test
    Private Shared Sub send_and_receive(ByVal sender As delegator_datagram_adapter,
                                        ByVal receiver As delegator_datagram_adapter,
                                        ByVal payload() As Byte)
        Dim sent As New ref(Of UInt32)()
        assertion.is_true(async_sync(sender.send(payload, 0UI, array_size(payload), sent)))
        assertion.equal(+sent, array_size(payload))
        Dim received As New ref(Of Byte())()
        assertion.is_true(async_sync(receiver.receive(received)))
        assertion.array_equal(+received, payload)
    End Sub

    <test>
    Private Shared Sub connected_bidirectional_send_and_receive()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Dim c2 As New UdpClient(r.Port())
        Try
            Dim a1 As New delegator_datagram_adapter(c1, Nothing, r, New transceive_timeout(1024, 1024, 10240))
            Dim a2 As New delegator_datagram_adapter(c2, Nothing, l, New transceive_timeout(1024, 1024, 10240))
            send_and_receive(a1, a2, rnd_bytes(64))
            send_and_receive(a2, a1, rnd_bytes(64))
            send_and_receive(a1, a2, rnd_bytes(64))
        Finally
            c1.Close()
            c2.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub unconnected_missing_target_bidirectional_send_and_receive()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Dim c2 As New UdpClient(r.Port())
        Try
            Dim a1 As New delegator_datagram_adapter(c1, Nothing, r, New transceive_timeout(1024, 1024, 10240))
            Dim a2 As New delegator_datagram_adapter(c2, Nothing, Nothing, New transceive_timeout(1024, 1024, 10240))
            Dim b0() As Byte = rnd_bytes(32)
            assertion.is_false(async_sync(a2.send(b0, 0UI, array_size(b0), New ref(Of UInt32)())))
            send_and_receive(a1, a2, rnd_bytes(64))
            send_and_receive(a2, a1, rnd_bytes(64))
        Finally
            c1.Close()
            c2.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub send_rejects_out_of_bounds_count_exceeding_max_packet_size()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Dim c2 As New UdpClient(r.Port())
        c1.set_send_buffer_size(8192 * 64)
        c2.set_receive_buffer_size(8192 * 64)
        Try
            Dim a1 As New delegator_datagram_adapter(c1, Nothing, r, New transceive_timeout(1024, 1024, 10240))
            Dim a2 As New delegator_datagram_adapter(c2, Nothing, l, New transceive_timeout(1024, 1024, 10240))
            Dim buff(CInt(delegator_datagram_adapter.max_packet_size + 10UI) - 1) As Byte
            Dim sent As New ref(Of UInt32)()
            assertion.is_false(async_sync(a1.send(buff,
                                                  0UI,
                                                  delegator_datagram_adapter.max_packet_size + 11UI,
                                                  sent)))
            assertion.is_false(async_sync(a1.send(buff,
                                                  11UI,
                                                  delegator_datagram_adapter.max_packet_size,
                                                  sent)))
            assertion.is_false(async_sync(a1.send(buff,
                                                  1UI,
                                                  max_uint32,
                                                  sent)))
            assertion.is_true(async_sync(a1.send(buff,
                                                 0UI,
                                                 delegator_datagram_adapter.max_packet_size + 10UI,
                                                 sent)))
            assertion.equal(+sent, delegator_datagram_adapter.max_packet_size)
            Dim received As New ref(Of Byte())()
            assertion.is_true(async_sync(a2.receive(received)))
            assertion.equal(array_size(+received), delegator_datagram_adapter.max_packet_size)
        Finally
            c1.Close()
            c2.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub send_handles_zero_count_and_rejects_out_of_bounds_offset()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Try
            Dim a1 As New delegator_datagram_adapter(c1, Nothing, r, New transceive_timeout(1024, 1024, 10240))
            Dim buff() As Byte = {1, 2, 3, 4}
            Dim sent As New ref(Of UInt32)(99UI)
            assertion.is_true(async_sync(a1.send(buff, 0UI, 0UI, sent)))
            assertion.equal(+sent, 0UI)

            sent.set(99UI)
            assertion.is_true(async_sync(a1.send(buff, array_size(buff), 0UI, sent)))
            assertion.equal(+sent, 0UI)

            sent.set(99UI)
            assertion.is_true(async_sync(a1.send(Nothing, 0UI, 0UI, sent)))
            assertion.equal(+sent, 0UI)

            assertion.is_false(async_sync(a1.send(buff, array_size(buff) + 1UI, 0UI, sent)))
            assertion.is_false(async_sync(a1.send(Nothing, 1UI, 0UI, sent)))
        Finally
            c1.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub send_preserves_sentinel_on_failure_and_allows_null_sent()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Dim c2 As New UdpClient(r.Port())
        Try
            Dim buff() As Byte = {1, 2, 3, 4}
            Dim sent As New ref(Of UInt32)(99UI)
            Dim missing As New delegator_datagram_adapter(c1, Nothing, Nothing, New transceive_timeout(1024, 1024, 10240))
            assertion.is_false(async_sync(missing.send(buff, 0UI, array_size(buff), sent)))
            assertion.equal(+sent, 99UI)

            Dim ok As New delegator_datagram_adapter(c1, Nothing, r, New transceive_timeout(1024, 1024, 10240))
            assertion.is_true(async_sync(ok.send(buff, 0UI, array_size(buff), Nothing)))

            c1.Close()
            assertion.is_false(async_sync(ok.send(buff, 0UI, array_size(buff), sent)))
            assertion.equal(+sent, 99UI)
        Finally
            c1.Close()
            c2.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub timed_out_receive_preserves_sentinel_and_does_not_deadlock()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Dim c2 As New UdpClient(r.Port())
        Try
            Dim t As New transceive_timeout(1000000UI, 1000000UI, 434513UI)
            assertion.equal(t.receive_timeout_ms(delegator_datagram_adapter.max_packet_size), 500L)
            Dim a2 As New delegator_datagram_adapter(c2, Nothing, l, t)
            Dim sentinel() As Byte = {9, 8, 7}
            Dim timed_out_res As New ref(Of Byte())(sentinel)
            assertion.is_false(async_sync(a2.receive(timed_out_res)))
            assertion.reference_equal(+timed_out_res, sentinel)

            Dim delayed() As Byte = {1, 2, 3, 4}
            c1.Send(delayed, delayed.Length, r)
            sleep(50)
            assertion.reference_equal(+timed_out_res, sentinel)

            Dim second() As Byte = {5, 6, 7, 8}
            c1.Send(second, second.Length, r)
            Dim next_res As New ref(Of Byte())()
            assertion.is_true(async_sync(a2.receive(next_res)))
            assertion.array_equal(+next_res, second)
            assertion.reference_equal(+timed_out_res, sentinel)
        Finally
            c1.Close()
            c2.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub delegator_cancel_preserves_sentinels_and_does_not_deadlock()
        Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c1 As New UdpClient(l.Port())
        Dim c2 As New UdpClient(r.Port())
        Dim d1 As New delegator(Nothing, c1)
        Dim d2 As New delegator(Nothing, c2)
        Try
            Dim sentinel_bytes() As Byte = {9, 8, 7}
            Dim sentinel_ep As New IPEndPoint(IPAddress.Loopback, 12345)
            Dim res As New ref(Of Byte())(sentinel_bytes)
            Dim src As New ref(Of IPEndPoint)(sentinel_ep)

            Dim recv_ec As event_comb = d2.receive(res, src)
            assert_begin(recv_ec)
            sleep(30)
            recv_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() recv_ec.end(), 1, 5000))
            assertion.is_false(recv_ec.end_result())
            assertion.reference_equal(+res, sentinel_bytes)
            assertion.reference_equal(+src, sentinel_ep)

            ' Drain underlying BeginReceive and verify late completion does not overwrite caller sentinels.
            Dim delayed() As Byte = {1, 2, 3, 4}
            c1.Send(delayed, delayed.Length, r)
            sleep(50)
            assertion.reference_equal(+res, sentinel_bytes)
            assertion.reference_equal(+src, sentinel_ep)

            Dim second() As Byte = {5, 6, 7, 8}
            c1.Send(second, second.Length, r)
            Dim next_res As New ref(Of Byte())()
            Dim next_src As New ref(Of IPEndPoint)()
            assertion.is_true(async_sync(d2.receive(next_res, next_src), 5000))
            assertion.array_equal(+next_res, second)
            assertion.equal((+next_src).Port(), l.Port())
            assertion.reference_equal(+res, sentinel_bytes)
            assertion.reference_equal(+src, sentinel_ep)

            Dim sent As New ref(Of UInt32)(99UI)
            assertion.is_false(async_sync(d1.send(New Byte() {1, 2, 3}, 3UI, Nothing, sent)))
            assertion.equal(+sent, 99UI)

            For i As Int32 = 0 To 15
                sent.set(99UI)
                Dim send_ec As event_comb = d1.send(New Byte() {1, 2, 3}, 3UI, r, sent)
                assert_begin(send_ec)
                send_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() send_ec.end(), 1, 5000))
                If send_ec.end_result() Then
                    assertion.equal(+sent, 3UI)
                Else
                    assertion.equal(+sent, 99UI)
                End If
            Next
            sleep(30)

            sent.set(99UI)
            assertion.is_true(async_sync(d1.send(New Byte() {1, 2, 3}, 3UI, r, sent), 5000))
            assertion.equal(+sent, 3UI)
        Finally
            d1.dispose()
            d2.dispose()
        End Try
    End Sub

    <test>
    Private Shared Sub adapter_external_cancel_and_timeout_preserve_sentinels_and_do_not_deadlock()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim l As New IPEndPoint(IPAddress.Loopback, rnd_port())
            Dim r As New IPEndPoint(IPAddress.Loopback, rnd_port())
            Dim c1 As New UdpClient(l.Port())
            Dim c2 As New UdpClient(r.Port())
            Try
                Dim a1 As New delegator_datagram_adapter(c1, Nothing, r, New transceive_timeout(1024, 1024, 10240))
                Dim a2 As New delegator_datagram_adapter(c2, Nothing, l, New transceive_timeout(1024, 1024, 10240))
                Dim sentinel() As Byte = {9, 8, 7}
                Dim res As New ref(Of Byte())(sentinel)
                Dim recv_ec As event_comb = a2.receive(res)
                Using assertion.timelimited_operation(0, 2000)
                    assert_begin(recv_ec)
                    assertion.is_true(sleep_wait_until(Function() recv_ec.pending(), 1, 2000))
                    If use_timeout Then
                        recv_ec.cancellation_control.timeout(30)
                    Else
                        recv_ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() recv_ec.end(), 1, 2000))
                    assertion.is_false(recv_ec.end_result())
                End Using
                assertion.reference_equal(+res, sentinel)

                ' Drain the pending BeginReceive and verify subsequent receive and send succeed cleanly.
                Dim delayed() As Byte = {1, 2, 3, 4}
                c1.Send(delayed, delayed.Length)
                sleep(50)
                assertion.reference_equal(+res, sentinel)

                Dim sent As New ref(Of UInt32)(99UI)
                Dim second() As Byte = {5, 6, 7, 8}
                assertion.is_true(async_sync(a1.send(second, 0UI, array_size(second), sent), 5000))
                assertion.equal(+sent, array_size(second))
                Dim next_res As New ref(Of Byte())()
                assertion.is_true(async_sync(a2.receive(next_res), 5000))
                assertion.array_equal(+next_res, second)
                assertion.reference_equal(+res, sentinel)

                For i As Int32 = 0 To 7
                    sent.set(99UI)
                    Dim send_ec As event_comb = a1.send(second, 0UI, array_size(second), sent)
                    assert_begin(send_ec)
                    If use_timeout Then
                        send_ec.cancellation_control.timeout(10)
                    Else
                        send_ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() send_ec.end(), 1, 2000))
                    If send_ec.end_result() Then
                        assertion.equal(+sent, array_size(second))
                    Else
                        assertion.equal(+sent, 99UI)
                    End If
                Next
            Finally
                c1.Close()
                c2.Close()
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub
End Class

Public Class delegator_datagram_adapter_fix_source_test
    Inherits delegator_datagram_adapter_test

    Public Sub New()
        MyBase.New(True, False)
    End Sub
End Class

Public Class delegator_datagram_adapter_missing_target_test
    Inherits delegator_datagram_adapter_test

    Public Sub New()
        MyBase.New(False, True)
    End Sub
End Class

Public Class delegator_datagram_adapter_test
    Inherits complete_io_test2(Of datagram_flow_adapter)

    Private ReadOnly fixed_source As Boolean
    Private ReadOnly missing_target As Boolean
    Private ReadOnly l As IPEndPoint
    Private ReadOnly r As IPEndPoint
    Private receive_client As UdpClient
    Private send_client As UdpClient

    Public Sub New()
        Me.New(False, False)
    End Sub

    Protected Sub New(ByVal fixed_source As Boolean, ByVal missing_target As Boolean)
        l = New IPEndPoint(IPAddress.Loopback, rnd_port())
        r = New IPEndPoint(IPAddress.Loopback, rnd_port())
        Me.fixed_source = fixed_source
        Me.missing_target = missing_target
    End Sub

    Public Overrides Function prepare() As Boolean
        If MyBase.prepare() Then
            suppress.pending_io_punishment.inc()
            Return True
        Else
            Return False
        End If
    End Function

    Public Overrides Function finish() As Boolean
        If Not receive_client Is Nothing Then
            receive_client.Close()
            receive_client = Nothing
        End If
        If Not send_client Is Nothing Then
            send_client.Close()
            send_client = Nothing
        End If
        suppress.pending_io_punishment.dec()
        Return MyBase.finish()
    End Function

    Protected Overrides Function create_receive_flow() As datagram_flow_adapter
        receive_client = New UdpClient(r.Port())
        receive_client.set_receive_buffer_size(8192 * 512)
        Return New datagram_flow_adapter(New delegator_datagram_adapter(receive_client,
                                                                        If(fixed_source, {l}, Nothing),
                                                                        If(missing_target, Nothing, l),
                                                                        New transceive_timeout(1024, 1024, 10240)))
    End Function

    Protected Overrides Function create_send_flow() As datagram_flow_adapter
        send_client = New UdpClient(l.Port())
        send_client.set_send_buffer_size(8192 * 512)
        Return New datagram_flow_adapter(New delegator_datagram_adapter(send_client,
                                                                        If(fixed_source, {r}, Nothing),
                                                                        r,
                                                                        New transceive_timeout(1024, 1024, 10240)))
    End Function
End Class
