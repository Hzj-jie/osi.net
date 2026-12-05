
Imports System.Net
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter
Imports osi.service.udp

<test>
Public NotInheritable Class udp_dev_receive_buffer_accounting_test
    <test>
    Private Shared Sub receive_decrements_buff_size_across_cumulative_packets()
        Dim p1 As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(rnd_port()).
            with_remote_port(rnd_port()).
            with_max_receive_buffer_size(1).
            with_accept_new_connection(False).create()
        Dim p2 As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(p1.remote_port).
            with_remote_port(p1.local_port).
            with_max_receive_buffer_size(1).
            with_accept_new_connection(False).create()
        Try
            Dim u1 As New ref(Of udp_dev)()
            Dim u2 As New ref(Of udp_dev)()
            assertion.is_true(async_sync(p1.udp_dev_device().get().get(u1)))
            assertion.is_true(async_sync(p2.udp_dev_device().get().get(u2)))
            assertion.is_false(u1.empty())
            assertion.is_false(u2.empty())

            Dim packet_len As UInt32 = 10000
            Dim packets_to_exceed_limit As Int32 = CInt(p2.max_receive_buffer_size \ packet_len) + 2
            For i As Int32 = 0 To packets_to_exceed_limit - 1
                Dim sent() As Byte = rnd_bytes(packet_len)
                assertion.is_true(async_sync((+u1).send(sent)))
                Dim pending As New ref(Of Boolean)()
                assertion.is_true(async_sync((+u2).sense(pending, seconds_to_milliseconds(1))))
                assertion.is_true(+pending)
                If i = packets_to_exceed_limit - 1 Then
                    assertion.is_true(async_sync((+u2).receive(Nothing)))
                Else
                    Dim received As New ref(Of Byte())()
                    assertion.is_true(async_sync((+u2).receive(received)))
                    assertion.array_equal(+received, sent)
                End If
            Next

            Dim b1() As Byte = rnd_bytes(packet_len)
            Dim b2() As Byte = rnd_bytes(packet_len)
            assertion.is_true(async_sync((+u1).send(b1)))
            Dim p_first As New ref(Of Boolean)()
            assertion.is_true(async_sync((+u2).sense(p_first, seconds_to_milliseconds(1))))
            assertion.is_true(+p_first)
            assertion.is_true(async_sync((+u1).send(b2)))
            sleep(50)

            Dim r1 As New ref(Of Byte())()
            assertion.is_true(async_sync((+u2).receive(r1)))
            assertion.array_equal(+r1, b1)

            Dim p_second As New ref(Of Boolean)()
            assertion.is_true(async_sync((+u2).sense(p_second, seconds_to_milliseconds(1))))
            assertion.is_true(+p_second)
            Dim r2 As New ref(Of Byte())()
            assertion.is_true(async_sync((+u2).receive(r2)))
            assertion.array_equal(+r2, b2)
        Finally
            p1.udp_dev_device().close()
            p2.udp_dev_device().close()
            assertion.is_true(listeners.[New](p1).wait_for_stop(seconds_to_milliseconds(1)))
            assertion.is_true(listeners.[New](p2).wait_for_stop(seconds_to_milliseconds(1)))
            sleep(osi.service.selector.constants.default_sense_timeout_ms)
        End Try
    End Sub

    <test>
    Private Shared Sub push_queue_evicts_multiple_small_packets_for_large_packet()
        Dim p1 As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(rnd_port()).
            with_remote_port(rnd_port()).
            with_max_receive_buffer_size(1).
            with_accept_new_connection(False).create()
        Dim p2 As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(p1.remote_port).
            with_remote_port(p1.local_port).
            with_max_receive_buffer_size(1).
            with_accept_new_connection(False).create()
        Try
            Dim u1 As New ref(Of udp_dev)()
            Dim u2 As New ref(Of udp_dev)()
            assertion.is_true(async_sync(p1.udp_dev_device().get().get(u1)))
            assertion.is_true(async_sync(p2.udp_dev_device().get().get(u2)))
            assertion.is_false(u1.empty())
            assertion.is_false(u2.empty())

            Dim small_len As UInt32 = 16000UI
            Dim large_len As UInt32 = 50000UI
            Dim small_count As Int32 = CInt(p2.max_receive_buffer_size \ small_len)
            assertion.more_or_equal(small_count, 4)

            For i As Int32 = 0 To small_count - 1
                Dim small_pkt() As Byte = rnd_bytes(small_len)
                small_pkt(0) = CByte(i)
                assertion.is_true(async_sync((+u1).send(small_pkt)))
                If i = 0 Then
                    Dim p_first As New ref(Of Boolean)()
                    assertion.is_true(async_sync((+u2).sense(p_first, seconds_to_milliseconds(1))))
                    assertion.is_true(+p_first)
                Else
                    sleep(10)
                End If
            Next

            Dim large_pkt() As Byte = rnd_bytes(large_len)
            large_pkt(0) = 255
            assertion.is_true(async_sync((+u1).send(large_pkt)))
            sleep(100)

            Dim received_packets As New vector(Of Byte())()
            Dim total_bytes As Int32 = 0
            While True
                Dim pending As New ref(Of Boolean)()
                assertion.is_true(async_sync((+u2).sense(pending, 200)))
                If Not +pending Then
                    Exit While
                End If
                Dim pkt As New ref(Of Byte())()
                assertion.is_true(async_sync((+u2).receive(pkt)))
                assertion.is_not_null(+pkt)
                total_bytes += array_size_i(+pkt)
                received_packets.emplace_back(+pkt)
            End While

            assertion.more(received_packets.size(), 0UI)
            assertion.less_or_equal(total_bytes, CInt(p2.max_receive_buffer_size))
            assertion.less(received_packets.size(), CUInt(small_count))
            assertion.array_equal(received_packets(received_packets.size() - 1UI), large_pkt)
            If received_packets.size() > 1UI Then
                assertion.more_or_equal(CInt(received_packets(0UI)(0)), 2)
            End If
        Finally
            p1.udp_dev_device().close()
            p2.udp_dev_device().close()
            assertion.is_true(listeners.[New](p1).wait_for_stop(seconds_to_milliseconds(1)))
            assertion.is_true(listeners.[New](p2).wait_for_stop(seconds_to_milliseconds(1)))
            sleep(osi.service.selector.constants.default_sense_timeout_ms)
        End Try
    End Sub

    <test>
    Private Shared Sub close_marks_invalid_fails_operations_and_is_idempotent()
        Dim p As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(rnd_port()).
            with_remote_port(rnd_port()).
            with_accept_new_connection(False).create()
        Try
            Dim u As New ref(Of udp_dev)()
            assertion.is_true(async_sync(p.udp_dev_device().get().get(u)))
            assertion.is_false(u.empty())
            assertion.is_true((+u).valid())

            p.udp_dev_device().close()
            assertion.is_false((+u).valid())
            p.udp_dev_device().close()
            Call (+(+u)).close()
            assertion.is_false((+u).valid())

            assertion.is_false(async_sync((+u).send(New Byte() {1, 2, 3})))
            assertion.is_false(async_sync((+u).receive(New ref(Of Byte())())))
            assertion.is_false(async_sync((+u).sense(New ref(Of Boolean)(), 10)))
        Finally
            p.udp_dev_device().close()
            assertion.is_true(listeners.[New](p).wait_for_stop(seconds_to_milliseconds(1)))
            sleep(osi.service.selector.constants.default_sense_timeout_ms)
        End Try
    End Sub

    <test>
    Private Shared Sub cancelled_receive_and_sense_preserve_packets_buff_size_and_sentinels()
        Dim p1 As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(rnd_port()).
            with_remote_port(rnd_port()).
            with_accept_new_connection(False).create()
        Dim p2 As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(p1.remote_port).
            with_remote_port(p1.local_port).
            with_accept_new_connection(False).create()
        Try
            Dim u1 As New ref(Of udp_dev)()
            Dim u2 As New ref(Of udp_dev)()
            assertion.is_true(async_sync(p1.udp_dev_device().get().get(u1)))
            assertion.is_true(async_sync(p2.udp_dev_device().get().get(u2)))
            assertion.is_false(u1.empty())
            assertion.is_false(u2.empty())

            Dim buff_size As atomic_int32 =
                DirectCast(GetType(udp_dev).GetField("buff_size",
                                                     BindingFlags.Instance Or BindingFlags.NonPublic).GetValue(+u2),
                           atomic_int32)
            Dim sentinel() As Byte = {99}
            Dim cancelled_recv_ref As New ref(Of Byte())(sentinel)
            Dim cancelled_recv As event_comb = (+u2).receive(cancelled_recv_ref)
            assert_begin(cancelled_recv)
            assertion.is_true(sleep_wait_until(Function() cancelled_recv.pending(), 1, 5000))
            cancelled_recv.cancel()
            assertion.is_true(sleep_wait_until(Function() cancelled_recv.end(), 1, 5000))
            assertion.is_false(cancelled_recv.end_result())
            assertion.reference_equal(+cancelled_recv_ref, sentinel)

            Dim pkt() As Byte = rnd_bytes(256UI)
            Dim sent_count As New ref(Of UInt32)()
            assertion.is_true(async_sync((+u1).send(pkt, 0UI, 256UI, sent_count)))
            assertion.equal(+sent_count, 256UI)

            Dim received As New ref(Of Byte())()
            Dim next_recv As event_comb = (+u2).receive(received)
            assertion.is_true(async_sync(next_recv, seconds_to_milliseconds(2)))
            assertion.array_equal(+received, pkt)
            assertion.reference_equal(+cancelled_recv_ref, sentinel)
            assertion.equal(+buff_size, 0)

            Dim pending_sentinel As New ref(Of Boolean)(True)
            Dim cancelled_sense As event_comb = (+u2).sense(pending_sentinel, 200)
            assert_begin(cancelled_sense)
            assertion.is_true(sleep_wait_until(Function() cancelled_sense.pending(), 1, 5000))
            cancelled_sense.cancel()
            assertion.is_true(sleep_wait_until(Function() cancelled_sense.end(), 1, 5000))
            assertion.is_false(cancelled_sense.end_result())
            assertion.is_true(+pending_sentinel)
            sleep(300)
            assertion.is_true(+pending_sentinel)

            Dim pkt2() As Byte = rnd_bytes(64UI)
            assertion.is_true(async_sync((+u1).send(pkt2, 0UI, 64UI, Nothing)))
            Dim received2 As New ref(Of Byte())()
            assertion.is_true(async_sync((+u2).receive(received2), seconds_to_milliseconds(2)))
            assertion.array_equal(+received2, pkt2)
            assertion.equal(+buff_size, 0)
        Finally
            p1.udp_dev_device().close()
            p2.udp_dev_device().close()
            assertion.is_true(listeners.[New](p1).wait_for_stop(seconds_to_milliseconds(1)))
            assertion.is_true(listeners.[New](p2).wait_for_stop(seconds_to_milliseconds(1)))
            sleep(osi.service.selector.constants.default_sense_timeout_ms)
        End Try
    End Sub

    <test>
    Private Shared Sub close_and_cancel_terminate_waiting_receive_and_sense_without_leaks()
        Dim p As powerpoint = powerpoint.creator.[New]().
            with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
            with_local_port(rnd_port()).
            with_remote_port(rnd_port()).
            with_accept_new_connection(False).create()
        Try
            Dim u As New ref(Of udp_dev)()
            assertion.is_true(async_sync(p.udp_dev_device().get().get(u)))
            assertion.is_false(u.empty())

            Dim sentinel() As Byte = {42}
            Dim recv_ref As New ref(Of Byte())(sentinel)
            Dim pending_ref As New ref(Of Boolean)(True)
            Dim recv_ec As event_comb = (+u).receive(recv_ref)
            Dim sense_ec As event_comb = (+u).sense(pending_ref, osi.root.constants.npos)
            assert_begin(recv_ec)
            assert_begin(sense_ec)
            assertion.is_true(sleep_wait_until(Function() recv_ec.pending() AndAlso sense_ec.pending(), 1, 2000))

            Using assertion.timelimited_operation(0, 2000)
                p.udp_dev_device().close()
                assertion.is_true(sleep_wait_until(Function() recv_ec.end() AndAlso sense_ec.end(), 1, 2000))
            End Using
            assertion.is_false(recv_ec.end_result())
            assertion.is_false(sense_ec.end_result())
            assertion.reference_equal(+recv_ref, sentinel)
            assertion.is_true(+pending_ref)
        Finally
            p.udp_dev_device().close()
            assertion.is_true(listeners.[New](p).wait_for_stop(seconds_to_milliseconds(1)))
            sleep(osi.service.selector.constants.default_sense_timeout_ms)
        End Try

        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim pc As powerpoint = powerpoint.creator.[New]().
                with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
                with_local_port(rnd_port()).
                with_remote_port(rnd_port()).
                with_accept_new_connection(False).create()
            Try
                Dim u As New ref(Of udp_dev)()
                assertion.is_true(async_sync(pc.udp_dev_device().get().get(u)))
                assertion.is_false(u.empty())

                Dim sentinel() As Byte = {43}
                Dim recv_ref As New ref(Of Byte())(sentinel)
                Dim pending_ref As New ref(Of Boolean)(True)
                Dim recv_ec As event_comb = (+u).receive(recv_ref)
                Dim sense_ec As event_comb = (+u).sense(pending_ref, osi.root.constants.npos)
                assert_begin(recv_ec)
                assert_begin(sense_ec)
                assertion.is_true(sleep_wait_until(Function() recv_ec.pending() AndAlso sense_ec.pending(), 1, 2000))

                Using assertion.timelimited_operation(0, 2000)
                    If use_timeout Then
                        recv_ec.cancellation_control.timeout(30)
                        sense_ec.cancellation_control.timeout(30)
                    Else
                        recv_ec.cancel()
                        sense_ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() recv_ec.end() AndAlso sense_ec.end(), 1, 2000))
                End Using
                assertion.is_false(recv_ec.end_result())
                assertion.is_false(sense_ec.end_result())
                assertion.reference_equal(+recv_ref, sentinel)
                assertion.is_true(+pending_ref)
            Finally
                pc.udp_dev_device().close()
                assertion.is_true(listeners.[New](pc).wait_for_stop(seconds_to_milliseconds(1)))
                sleep(osi.service.selector.constants.default_sense_timeout_ms)
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub
End Class

Public Class udp_dev_test
    Inherits event_comb_case

    Private p1 As powerpoint
    Private p2 As powerpoint

    Private Shared Function send_and_receive_once(ByVal sender As udp_dev, ByVal receiver As udp_dev) As event_comb
        assert(Not sender Is Nothing)
        assert(Not receiver Is Nothing)
        Dim v() As Byte = Nothing
        Dim p As ref(Of Boolean) = Nothing
        Dim r As ref(Of Byte()) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  v = rnd_bytes(rnd_uint(100, 500))
                                  ec = sender.send(v)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) Then
                                      p = New ref(Of Boolean)()
                                      ec = receiver.sense(p, seconds_to_milliseconds(1))
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) AndAlso assertion.is_true(+p) Then
                                      r = New ref(Of Byte())()
                                      ec = receiver.receive(r)
                                      Return waitfor(ec, seconds_to_milliseconds(1)) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) AndAlso assertion.is_not_null(+r) Then
                                      assertion.array_equal(+r, v)
                                      Return goto_end()
                                  Else
                                      Return False
                                  End If
                              End Function)
    End Function

    Private Shared Function send_and_receive(ByVal u1 As udp_dev, ByVal u2 As udp_dev) As event_comb
        Dim ec As event_comb = Nothing
        Dim i As Int32 = 0
        Return New event_comb(Function() As Boolean
                                  If i > 0 Then
                                      assert(Not ec Is Nothing)
                                      If Not assertion.is_true(ec.end_result()) Then
                                          Return False
                                      End If
                                  End If
                                  If i < 50 Then
                                      i += 1
                                      If rnd_bool() Then
                                          ec = send_and_receive_once(u1, u2)
                                      Else
                                          ec = send_and_receive_once(u2, u1)
                                      End If
                                      Return waitfor(ec)
                                  Else
                                      Return goto_end()
                                  End If
                              End Function)
    End Function

    Public Overrides Function prepare() As Boolean
        If MyBase.prepare() Then
            p1 = powerpoint.creator.[New]().
                     with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
                     with_local_port(rnd_port()).
                     with_remote_port(rnd_port()).
                     with_accept_new_connection(False).create()
            p2 = powerpoint.creator.[New]().
                     with_host_or_ip(Convert.ToString(IPAddress.Loopback)).
                     with_local_port(p1.remote_port).
                     with_remote_port(p1.local_port).
                     with_accept_new_connection(False).create()
            Return True
        Else
            Return False
        End If
    End Function

    Public Overrides Function finish() As Boolean
        p1.udp_dev_device().close()
        p2.udp_dev_device().close()
        assertion.is_true(listeners.[New](p1).wait_for_stop(seconds_to_milliseconds(1)))
        assertion.is_true(listeners.[New](p2).wait_for_stop(seconds_to_milliseconds(1)))
        ' Ensure dispenser has fully stopped. The dispenser.work() has been canceled, but the T_receiver.sense may not.
        sleep(osi.service.selector.constants.default_sense_timeout_ms)
        Return MyBase.finish()
    End Function

    Public Overrides Function create() As event_comb
        Dim u1 As ref(Of udp_dev) = Nothing
        Dim u2 As ref(Of udp_dev) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  u1 = New ref(Of udp_dev)()
                                  ec = p1.udp_dev_device().get().get(u1)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) AndAlso assertion.is_false(u1.empty()) Then
                                      u2 = New ref(Of udp_dev)()
                                      ec = p2.udp_dev_device().get().get(u2)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) AndAlso assertion.is_false(u2.empty()) Then
                                      ec = send_and_receive(+u1, +u2)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  p1.udp_dev_device().close()
                                  p2.udp_dev_device().close()
                                  Return assertion.is_true(ec.end_result()) AndAlso
                                         goto_end()
                              End Function)
    End Function
End Class
