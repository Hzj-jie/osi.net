
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.commander
Imports osi.service.tcp

<test>
Public NotInheritable Class powerpoint_create_test
    <test>
    Private Shared Sub from_var_clamps_max_connecting()
        Dim p1 As powerpoint = Nothing
        Dim p2 As powerpoint = Nothing
        Dim p3 As powerpoint = Nothing
        Dim p4 As powerpoint = Nothing
        Dim p5 As powerpoint = Nothing
        Try
            Dim port1 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.create(New var(strcat("--port=", port1, " --max-connected=10")), p1))
            If assertion.is_not_null(p1) Then
                assertion.is_false(p1.is_outgoing)
                assertion.equal(p1.port, port1)
                assertion.equal(p1.max_connected, CUInt(10))
                assertion.equal(p1.max_connecting, CUInt(10))
            End If

            Dim port2 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.create(New var(strcat("--host=127.0.0.1 --port=", port2, " --max-connected=1")),
                                                p2))
            If assertion.is_not_null(p2) Then
                assertion.is_true(p2.is_outgoing)
                assertion.equal(p2.port, port2)
                assertion.equal(p2.max_connected, uint32_1)
                assertion.equal(p2.max_connecting, uint32_1)
            End If

            Dim port3 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.create(New var(strcat("--port=", port3, " --max-connecting=0")), p3))
            If assertion.is_not_null(p3) Then
                assertion.is_false(p3.is_outgoing)
                assertion.equal(p3.max_connecting, max_uint32)
            End If

            Dim port4 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.create(
                                  New var(strcat("--port=", port4, " --max-connecting=0 --max-connected=5")),
                                  p4))
            If assertion.is_not_null(p4) Then
                assertion.equal(p4.max_connected, CUInt(5))
                assertion.equal(p4.max_connecting, CUInt(5))
            End If

            Dim port5 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.create(
                                  New var(strcat("--host=127.0.0.1 --port=", port5, " --max-connecting=0")),
                                  p5))
            If assertion.is_not_null(p5) Then
                assertion.is_true(p5.is_outgoing)
                assertion.equal(p5.max_connecting, uint32_1)
            End If
        Finally
            If Not p1 Is Nothing Then
                p1.close()
            End If
            If Not p2 Is Nothing Then
                p2.close()
            End If
            If Not p3 Is Nothing Then
                p3.close()
            End If
            If Not p4 Is Nothing Then
                p4.close()
            End If
            If Not p5 Is Nothing Then
                p5.close()
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub valid_preserves_direct_invariant_checks()
        assertion.is_false(powerpoint.creator.[New]().with_port(rnd_port()).with_max_connecting(0).valid())
        assertion.is_false(powerpoint.creator.[New]().
                               with_port(rnd_port()).
                               with_max_connecting(10).
                               with_max_connected(5).
                               valid())
        Dim p As powerpoint = Nothing
        assertion.is_false(powerpoint.create(New var(""), p))
        assertion.is_null(p)
        assertion.is_false(powerpoint.create(DirectCast(Nothing, var), p))
        assertion.is_null(p)
    End Sub

    <test>
    Private Shared Sub with_endpoint_sets_address_family_for_ipv4_and_ipv6()
        Dim p1 As powerpoint = Nothing
        Dim p2 As powerpoint = Nothing
        Dim p3 As powerpoint = Nothing
        Dim p4 As powerpoint = Nothing
        Dim p5 As powerpoint = Nothing
        Try
            Dim port1 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.creator.[New]().
                                  with_ipv6().
                                  with_endpoint(New IPEndPoint(IPAddress.Any, port1)).
                                  create(p1))
            If assertion.is_not_null(p1) Then
                assertion.is_true(p1.ipv4)
                assertion.equal(p1.address_family, AddressFamily.InterNetwork)
                assertion.is_false(p1.is_outgoing)
                assertion.equal(p1.port, port1)
            End If

            Dim port2 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.creator.[New]().
                                  with_ipv6().
                                  with_endpoint(New IPEndPoint(IPAddress.Loopback, port2)).
                                  create(p2))
            If assertion.is_not_null(p2) Then
                assertion.is_true(p2.ipv4)
                assertion.equal(p2.address_family, AddressFamily.InterNetwork)
                assertion.is_true(p2.is_outgoing)
                assertion.equal(p2.host_or_ip, Convert.ToString(IPAddress.Loopback))
                assertion.equal(p2.port, port2)
            End If

            Dim port3 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.creator.[New]().
                                  with_endpoint(New IPEndPoint(IPAddress.IPv6Any, port3)).
                                  create(p3))
            If assertion.is_not_null(p3) Then
                assertion.is_false(p3.ipv4)
                assertion.equal(p3.address_family, AddressFamily.InterNetworkV6)
                assertion.is_false(p3.is_outgoing)
                assertion.equal(p3.port, port3)
            End If

            Dim port4 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.creator.[New]().
                                  with_endpoint(New IPEndPoint(IPAddress.IPv6Loopback, port4)).
                                  create(p4))
            If assertion.is_not_null(p4) Then
                assertion.is_false(p4.ipv4)
                assertion.equal(p4.address_family, AddressFamily.InterNetworkV6)
                assertion.is_true(p4.is_outgoing)
                assertion.equal(p4.host_or_ip, Convert.ToString(IPAddress.IPv6Loopback))
                assertion.equal(p4.port, port4)
            End If

            Dim port5 As UInt16 = rnd_port()
            assertion.is_true(powerpoint.creator.[New]().
                                  with_endpoint(New IPEndPoint(IPAddress.IPv6Loopback, port4)).
                                  with_endpoint(Nothing).
                                  with_port(port5).
                                  create(p5))
            If assertion.is_not_null(p5) Then
                assertion.equal(p5.ipv4, constants.default_value.ipv4)
                assertion.equal(p5.address_family,
                                If(constants.default_value.ipv4,
                                   AddressFamily.InterNetwork,
                                   AddressFamily.InterNetworkV6))
                assertion.is_false(p5.is_outgoing)
                assertion.equal(p5.port, port5)
            End If
        Finally
            If Not p1 Is Nothing Then
                p1.close()
            End If
            If Not p2 Is Nothing Then
                p2.close()
            End If
            If Not p3 Is Nothing Then
                p3.close()
            End If
            If Not p4 Is Nothing Then
                p4.close()
            End If
            If Not p5 Is Nothing Then
                p5.close()
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub tcp_responder_rejects_null_powerpoint_or_executor()
        Dim p As powerpoint = Nothing
        assertion.is_true(powerpoint.creator.[New]().with_port(rnd_port()).create(p))
        Try
            Dim exec As New dispatcher()
            Dim r As osi.service.commander.responder(Of _true) = Nothing
            assertion.is_false(osi.service.tcp.responder.[New](Nothing, exec, r))
            assertion.is_null(r)
            assertion.is_false(osi.service.tcp.responder.[New](p, Nothing, r))
            assertion.is_null(r)
            assertion.is_false(osi.service.tcp.responder.[New](Nothing, Nothing, r))
            assertion.is_null(r)
            assertion.is_false(osi.service.tcp.responder.respond(Nothing, exec))
            assertion.is_false(osi.service.tcp.responder.respond(p, Nothing))
            assertion.is_false(osi.service.tcp.responder.respond(Nothing, Nothing))
        Finally
            If Not p Is Nothing Then
                p.close()
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub send_and_receive_timeout_ms_handle_max_int64_and_negative_count()
        Dim p As powerpoint = Nothing
        Dim p_unlimited As powerpoint = Nothing
        assertion.is_true(powerpoint.creator.[New]().
                              with_port(rnd_port()).
                              with_send_rate_sec(1024).
                              with_receive_rate_sec(1024).
                              create(p))
        assertion.is_true(powerpoint.creator.[New]().
                              with_port(rnd_port()).
                              with_send_rate_sec(0).
                              with_receive_rate_sec(0).
                              create(p_unlimited))
        Try
            Dim overhead As UInt32 = CUInt(If(p.ipv4, 40, 60))
            Dim expected_max As Int64 = rate_to_ms(1024UI, CULng(max_int64) + overhead)
            assertion.equal(p.send_timeout_ms(max_int64), expected_max)
            assertion.equal(p.receive_timeout_ms(max_int64), expected_max)
            assertion.equal(p.send_timeout_ms(-1L), p.send_timeout_ms(0L))
            assertion.equal(p.receive_timeout_ms(min_int64), p.receive_timeout_ms(0L))

            assertion.equal(p_unlimited.send_timeout_ms(max_int64), npos)
            assertion.equal(p_unlimited.receive_timeout_ms(max_int64), npos)
        Finally
            If Not p Is Nothing Then
                p.close()
            End If
            If Not p_unlimited Is Nothing Then
                p_unlimited.close()
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub ref_client_refer_ms_updates_and_reads_synchronously()
        Dim t0 As Int64 = nowadays.milliseconds()
        Using tcp As New TcpClient()
            Dim rc As New ref_client(tcp)
            Dim t1 As Int64 = rc.last_refer_ms()
            assertion.more_or_equal(t1, t0)
            assertion.less_or_equal(t1, nowadays.milliseconds())

            sleep(20)
            Dim before_update As Int64 = nowadays.milliseconds()
            rc.update_refer_ms()
            Dim t2 As Int64 = rc.last_refer_ms()
            assertion.more_or_equal(t2, before_update)
            assertion.more(t2, t1)

            sleep(20)
            assertion.reference_equal(rc.no_refer_client(), tcp)
            assertion.equal(rc.last_refer_ms(), t2)

            Dim before_client As Int64 = nowadays.milliseconds()
            assertion.reference_equal(rc.client(), tcp)
            assertion.more_or_equal(rc.last_refer_ms(), before_client)

            Dim done As New atomic_bool()
            Dim writer As New Thread(Sub()
                                         For i As Int32 = 0 To 10000
                                             rc.update_refer_ms()
                                         Next
                                         done.set(True)
                                     End Sub)
            writer.Start()
            Dim prev As Int64 = rc.last_refer_ms()
            While Not (+done)
                Dim cur As Int64 = rc.last_refer_ms()
                assertion.more_or_equal(cur, prev)
                prev = cur
            End While
            writer.Join()
            assertion.more_or_equal(rc.last_refer_ms(), prev)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
