
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.root.utils
Imports osi.service.transmitter

<type_attribute()>
Partial Public Class delegator_datagram_adapter
    Implements datagram

    ' This is a safe value for both ipv4 and ipv6
    Public Const max_packet_size As UInt32 = 65535 - 8 - 40

    Shared Sub New()
        type_attribute.of(Of delegator_datagram_adapter)().set(datagram_trait.[New]().
            with_packet_size(max_packet_size).
            with_transmit_mode(trait.mode_t.duplex))
    End Sub

    Private ReadOnly c As delegator
    Private ReadOnly s As sensor
    Private ReadOnly timeout As transceive_timeout
    Private last_target As IPEndPoint

    Public Sub New(ByVal c As delegator)
        assert(Not c Is Nothing)
        Me.c = c
        Me.s = New indicator_sensor_adapter(New delegator_indicator(c))
        If Not c.p Is Nothing Then
            Me.timeout = c.p.transceive_timeout()
        End If
    End Sub

    Private Shared Function connect_client(ByVal c As UdpClient, ByVal target As IPEndPoint) As UdpClient
        assert(Not c Is Nothing)
        If Not target Is Nothing Then
            c.Connect(target)
        End If
        Return c
    End Function

    ' For test purpose
    Public Sub New(ByVal u As UdpClient,
                   ByVal sources() As IPEndPoint,
                   ByVal target As IPEndPoint,
                   ByVal timeout As transceive_timeout)
        Me.New(New delegator(sources, connect_client(u, target)))
        assert(Me.timeout Is Nothing)
        Me.timeout = timeout
    End Sub

    Private NotInheritable Class adapter_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
        Dim ec As event_comb = Nothing
        Dim p As ref(Of IPEndPoint) = Nothing
        Dim local_result As ref(Of Byte()) = Nothing
        Return New adapter_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    p = New ref(Of IPEndPoint)()
                    local_result = New ref(Of Byte())()
                    ec = c.receive(local_result, p)
                    Return waitfor(ec, timeout.receive_timeout_ms_or_npos(max_packet_size)) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end() Then
                        ec.cancel()
                    End If
                    If ec.end_result() Then
                        last_target = +p
                        Return eva(result, +local_result) AndAlso
                               goto_end()
                    Else
                        Return False
                    End If
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function send(ByVal buff() As Byte,
                         ByVal offset As UInt32,
                         ByVal count As UInt32,
                         ByVal sent As ref(Of UInt32)) As event_comb Implements flow_injector.send
        Dim ec As event_comb = Nothing
        Dim l As UInt32 = uint32_0
        Dim local_sent As ref(Of UInt32) = Nothing
        Return New adapter_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If offset > array_size(buff) OrElse count > array_size(buff) - offset Then
                        Return False
                    End If
                    If count = uint32_0 Then
                        Return eva(sent, uint32_0) AndAlso goto_end()
                    End If
                    Dim p As piece = Nothing
                    If piece.create(buff, offset, min(count, max_packet_size), p) Then
                        local_sent = New ref(Of UInt32)()
                        Dim b() As Byte = Nothing
                        b = p.export(l)
                        ec = c.send(b, l, last_target, local_sent)
                        Return waitfor(ec, timeout.send_timeout_ms_or_npos(l)) AndAlso
                               goto_next()
                    Else
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    If Not ec.end() Then
                        ec.cancel()
                    End If
                    Return ec.end_result() AndAlso
                           (+local_sent) = l AndAlso
                           eva(sent, +local_sent) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function sense(ByVal pending As ref(Of Boolean),
                          ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
        Return s.sense(pending, timeout_ms)
    End Function
End Class
