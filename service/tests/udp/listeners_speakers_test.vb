
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.udp

' Randomly select a speaker and a listener, and send data from speaker to listener.
Public NotInheritable Class listeners_speakers_test
    Inherits event_comb_case

    Private ReadOnly listener_port As UInt16 = rnd_port()
    Private ReadOnly speaker_port As UInt16 = rnd_port()

    Private Function retrieve_listener(ByRef r As listener) As Boolean
        Return listeners.[New](powerpoint.creator.
                                   [New]().
                                   with_ipv6().
                                   with_local_port(listener_port).
                                   with_accept_new_connection(False).
                                   create(), r)
    End Function

    Private Function send_and_receive(ByVal listener As listener, ByVal speaker As speaker) As event_comb
        assert(Not listener Is Nothing)
        assert(Not speaker Is Nothing)
        Dim ec As event_comb = Nothing
        Dim i As Int32 = 0
        Dim accepter As listener.one_accepter = Nothing
        Dim sent As ref(Of UInt32) = Nothing
        Dim send_data As vector(Of Byte()) = Nothing
        Dim receive_data As vector(Of Byte()) = Nothing
        Dim waited As Boolean = False
        ' On Linux, default kernel UDP socket receive buffer (net.core.rmem_max / rmem_default)
        ' can drop datagrams when sending 1000 datagrams in a rapid burst under concurrent test load.
        ' Use 128 iterations on *nix to avoid buffer overflows while still thoroughly testing IPv6 UDP transmission.
        Return New event_comb(Function() As Boolean
                                  If i < If(os.is_nix, 128, 1000) Then
                                      If i = 0 Then
                                          send_data = New vector(Of Byte())()
                                          receive_data = New vector(Of Byte())()
                                          accepter = New listener.one_accepter(
                                                         New IPEndPoint(IPAddress.IPv6Loopback, speaker_port))
                                          AddHandler accepter.received,
                                                     Sub(received_data() As Byte, remote_host As IPEndPoint)
                                                         receive_data.emplace_back(received_data)
                                                         assertion.equal(remote_host.Address(), IPAddress.IPv6Loopback)
                                                         assertion.equal(remote_host.AddressFamily(),
                                                                         Sockets.AddressFamily.InterNetworkV6)
                                                         assertion.equal(remote_host.Port(), speaker_port)
                                                     End Sub
                                          If Not assertion.is_true(listener.attach(accepter)) Then
                                              Return False
                                          End If
                                      End If
                                      i += 1
                                      Return waitfor_nap() AndAlso
                                             goto_next()
                                  End If
                                  If receive_data.size() < send_data.size() AndAlso Not waited Then
                                      waited = True
                                      Return waitfor(Function() As Boolean
                                                         Return receive_data.size() = send_data.size()
                                                     End Function,
                                                     seconds_to_milliseconds(100))
                                  End If
                                  assertion.equal(receive_data.size(), send_data.size())
                                  Dim j As UInt32 = 0
                                  While j < receive_data.size()
                                      assertion.array_equal(send_data(j), receive_data(j))
                                      j += uint32_1
                                  End While
                                  Return assertion.is_true(listener.detach(accepter)) AndAlso
                                         goto_end()
                              End Function,
                              Function() As Boolean
                                  ' <= 500 bytes should be safe for one datagram.
                                  send_data.emplace_back(rnd_bytes(rnd_uint(100, 500)))
                                  sent.renew()
                                  ec = speaker.send(IPAddress.IPv6Loopback, listener_port, send_data.back(), sent)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) Then
                                      assertion.equal(+sent, array_size(send_data.back()))
                                      Return goto_begin()
                                  End If
                                  Return False
                              End Function)
    End Function

    Public Overrides Function create() As event_comb
        Dim listener As listener = Nothing
        Dim speaker As speaker = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If assertion.is_true(retrieve_listener(listener)) AndAlso
                                     assertion.is_true(speakers.[New](powerpoint.creator.
                                                                    [New]().
                                                                    with_ipv6().
                                                                    with_local_port(speaker_port).
                                                                    with_accept_new_connection(False).
                                                                    create(), speaker)) Then
                                      ec = send_and_receive(listener, speaker)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                                  Return False
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Overrides Function finish() As Boolean
        Dim listener As listener = Nothing
        If assertion.is_true(retrieve_listener(listener)) Then
            assertion.is_true(listener.wait_for_stop(osi.service.selector.constants.default_sense_timeout_ms))
            assertion.is_true(listener.stopped())
            ' Ensure dispenser has fully stopped. The dispenser.work() has been canceled,
            ' but the T_receiver.sense may not.
            sleep(osi.service.selector.constants.default_sense_timeout_ms)
        End If
        Return MyBase.finish()
    End Function
End Class

<attributes.test>
Public NotInheritable Class speaker_send_zero_count_test
    <attributes.test>
    Private Shared Sub handles_zero_count_and_rejects_null_remote_or_out_of_bounds()
        Dim ep As New IPEndPoint(IPAddress.Loopback, rnd_port())
        Dim c As New System.Net.Sockets.UdpClient(rnd_port())
        Try
            Dim sp As New speaker(c)
            Dim buff() As Byte = {1, 2, 3, 4}
            Dim sent As New ref(Of UInt32)(99UI)
            assertion.is_true(async_sync(sp.send(ep, buff, 0UI, 0UI, sent)))
            assertion.equal(+sent, 0UI)

            sent.set(99UI)
            assertion.is_true(async_sync(sp.send(ep, buff, array_size(buff), 0UI, sent)))
            assertion.equal(+sent, 0UI)

            sent.set(99UI)
            assertion.is_true(async_sync(sp.send(ep, Nothing, 0UI, 0UI, sent)))
            assertion.equal(+sent, 0UI)

            assertion.is_false(async_sync(sp.send(DirectCast(Nothing, IPEndPoint), buff, 0UI, 0UI, sent)))
            assertion.is_false(async_sync(sp.send(ep, buff, array_size(buff) + 1UI, 0UI, sent)))
            assertion.is_false(async_sync(sp.send(ep, buff, 1UI, array_size(buff), sent)))
        Finally
            c.Close()
        End Try
    End Sub

    <attributes.test>
    Private Shared Sub send_by_host_returns_false_and_preserves_sent_when_closed()
        Dim c As New System.Net.Sockets.UdpClient(rnd_port())
        Dim sp As New speaker(c)
        c.Close()
        Dim sent As New ref(Of UInt32)(99UI)
        assertion.is_false(async_sync(sp.send("127.0.0.1", rnd_port(), New Byte() {1, 2, 3, 4}, sent)))
        assertion.equal(+sent, 99UI)
    End Sub

    <attributes.test>
    Private Shared Sub send_overloads_preserve_sent_sentinel_on_failure_and_cancel_and_commit_on_success()
        Dim payload() As Byte = {1, 2, 3, 4}
        Dim dst_port As UInt16 = rnd_port()
        Dim dst_ep As New IPEndPoint(IPAddress.Loopback, dst_port)

        Dim closed_c As New System.Net.Sockets.UdpClient(rnd_port())
        Dim closed_sp As New speaker(closed_c)
        closed_c.Close()
        Dim sent As New ref(Of UInt32)(99UI)
        assertion.is_false(async_sync(closed_sp.send(dst_ep, payload, 0UI, 4UI, sent)))
        assertion.equal(+sent, 99UI)
        assertion.is_false(async_sync(closed_sp.send(IPAddress.Loopback, dst_port, payload, 0UI, 4UI, sent)))
        assertion.equal(+sent, 99UI)
        assertion.is_false(async_sync(closed_sp.send("127.0.0.1", dst_port, payload, 0UI, 4UI, sent)))
        assertion.equal(+sent, 99UI)

        Dim c As New System.Net.Sockets.UdpClient(rnd_port())
        Dim recv_c As New System.Net.Sockets.UdpClient(dst_port)
        Try
            Dim sp As New speaker(c)
            sent.set(99UI)
            assertion.is_false(async_sync(sp.send(DirectCast(Nothing, IPEndPoint), payload, 0UI, 4UI, sent)))
            assertion.equal(+sent, 99UI)
            assertion.is_false(async_sync(sp.send(DirectCast(Nothing, IPAddress), dst_port, payload, 0UI, 4UI, sent)))
            assertion.equal(+sent, 99UI)
            assertion.is_false(async_sync(sp.send(dst_ep, payload, 5UI, 1UI, sent)))
            assertion.equal(+sent, 99UI)
            assertion.is_false(async_sync(sp.send("", dst_port, payload, 0UI, 4UI, sent)))
            assertion.equal(+sent, 99UI)

            Dim invoke_all() As Func(Of ref(Of UInt32), event_comb) = {
                Function(ByVal s As ref(Of UInt32)) As event_comb
                    Return sp.send(dst_ep, payload, 0UI, 4UI, s)
                End Function,
                Function(ByVal s As ref(Of UInt32)) As event_comb
                    Return sp.send(IPAddress.Loopback, dst_port, payload, 0UI, 4UI, s)
                End Function,
                Function(ByVal s As ref(Of UInt32)) As event_comb
                    Return sp.send("127.0.0.1", dst_port, payload, 0UI, 4UI, s)
                End Function
            }
            For Each invoke As Func(Of ref(Of UInt32), event_comb) In invoke_all
                For i As Int32 = 0 To 15
                    sent.set(99UI)
                    Dim ec As event_comb = invoke(sent)
                    assert_begin(ec)
                    ec.cancel()
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                    If ec.end_result() Then
                        assertion.equal(+sent, 4UI)
                    Else
                        assertion.equal(+sent, 99UI)
                    End If
                Next
                sleep(20)
                sent.set(99UI)
                assertion.is_true(async_sync(invoke(sent), 5000))
                assertion.equal(+sent, 4UI)
                assertion.is_true(async_sync(invoke(Nothing), 5000))
            Next
        Finally
            c.Close()
            recv_c.Close()
        End Try
    End Sub

    <attributes.test>
    Private Shared Sub send_overloads_forward_timeout_and_host_cancel_preserving_sent_sentinel()
        Dim payload() As Byte = {1, 2, 3, 4}
        Dim dst_port As UInt16 = rnd_port()
        Dim dst_ep As New IPEndPoint(IPAddress.Loopback, dst_port)
        Dim c As New System.Net.Sockets.UdpClient(rnd_port())
        Dim recv_c As New System.Net.Sockets.UdpClient(dst_port)
        Try
            Dim sp As New speaker(c)
            Dim sent As New ref(Of UInt32)(99UI)
            For Each use_timeout As Boolean In New Boolean() {False, True}
                sent.set(99UI)
                Dim ec_bad As event_comb = sp.send(strcat(guid_str(), ".invalid"), dst_port, payload, 0UI, 4UI, sent)
                Using assertion.timelimited_operation(0, 3000)
                    assert_begin(ec_bad)
                    If use_timeout Then
                        ec_bad.cancellation_control.timeout(10)
                    Else
                        ec_bad.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec_bad.end(), 1, 2000))
                    assertion.is_false(ec_bad.end_result())
                End Using
                assertion.equal(+sent, 99UI)
            Next

            Dim invoke_all() As Func(Of ref(Of UInt32), event_comb) = {
                Function(ByVal s As ref(Of UInt32)) As event_comb
                    Return sp.send(dst_ep, payload, 0UI, 4UI, s)
                End Function,
                Function(ByVal s As ref(Of UInt32)) As event_comb
                    Return sp.send(IPAddress.Loopback, dst_port, payload, 0UI, 4UI, s)
                End Function,
                Function(ByVal s As ref(Of UInt32)) As event_comb
                    Return sp.send("127.0.0.1", dst_port, payload, 0UI, 4UI, s)
                End Function
            }
            For Each invoke As Func(Of ref(Of UInt32), event_comb) In invoke_all
                For i As Int32 = 0 To 7
                    sent.set(99UI)
                    Dim ec As event_comb = invoke(sent)
                    assert_begin(ec)
                    ec.cancellation_control.timeout(10)
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    If ec.end_result() Then
                        assertion.equal(+sent, 4UI)
                    Else
                        assertion.equal(+sent, 99UI)
                    End If
                Next
            Next
        Finally
            c.Close()
            recv_c.Close()
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class listener_receiver_cancel_test
    <attributes.test>
    Private Shared Sub receive_forwards_cancel_and_timeout_and_preserves_sentinel()
        Dim recv_type As Type = GetType(listener).GetNestedType("receiver", System.Reflection.BindingFlags.NonPublic)
        assert(Not recv_type Is Nothing)
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim c As New System.Net.Sockets.UdpClient(New IPEndPoint(IPAddress.Loopback, rnd_port()))
            Try
                Dim r As osi.service.transmitter.T_receiver(Of pair(Of Byte(), IPEndPoint)) =
                    DirectCast(Activator.CreateInstance(
                                   recv_type,
                                   System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.Public Or System.Reflection.BindingFlags.NonPublic,
                                   Nothing,
                                   New Object() {c},
                                   Nothing),
                               osi.service.transmitter.T_receiver(Of pair(Of Byte(), IPEndPoint)))
                Dim sentinel As pair(Of Byte(), IPEndPoint) =
                    pair.emplace_of(New Byte() {7}, New IPEndPoint(IPAddress.Loopback, 1))
                Dim out_ref As New ref(Of pair(Of Byte(), IPEndPoint))(sentinel)
                Dim ec As event_comb = r.receive(out_ref)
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
                assertion.reference_equal(+out_ref, sentinel)
            Finally
                c.Close()
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
