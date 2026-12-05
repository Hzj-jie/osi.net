
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.dns

' Delegates all outgoing requests
Public Class speaker
    Private ReadOnly c As UdpClient

    Public Shared Function [New](ByVal p As powerpoint, ByVal local_port As UInt16, ByRef o As speaker) As Boolean
        Dim c As UdpClient = Nothing
        If udp_clients.[New](p, local_port, c) Then
            o = New speaker(c)
            Return True
        Else
            Return False
        End If
    End Function

    Public Shared Function [New](ByVal p As powerpoint, ByVal local_port As UInt16) As speaker
        Dim o As speaker = Nothing
        assert([New](p, local_port, o))
        Return o
    End Function

    Public Shared Function [New](ByVal p As powerpoint, ByRef o As speaker) As Boolean
        Return [New](p, socket_invalid_port, o)
    End Function

    Public Shared Function [New](ByVal p As powerpoint) As speaker
        Return [New](p, socket_invalid_port)
    End Function

    Public Sub New(ByVal c As UdpClient)
        assert(Not c Is Nothing)
        Me.c = c
    End Sub

    Private NotInheritable Class speaker_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Public Function send(ByVal remote As IPEndPoint,
                         ByVal b() As Byte,
                         ByVal offset As UInt32,
                         ByVal count As UInt32,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Dim ec As event_comb = Nothing
        Dim local_sent As ref(Of UInt32) = Nothing
        Return New speaker_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim p As piece = Nothing
                    If remote Is Nothing OrElse Not piece.create(b, offset, count, p) Then
                        Return False
                    End If
                    If count = uint32_0 Then
                        Return eva(sent, uint32_0) AndAlso goto_end()
                    End If
                    b = p.export(count)
                    local_sent = New ref(Of UInt32)()
                    ec = c.send(b,
                                min(count, If(c.Client().ipv4(),
                                              constants.ipv4_packet_size,
                                              constants.ipv6_packet_size)),
                                remote,
                                local_sent)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(sent, +local_sent) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function send(ByVal remote As IPEndPoint,
                         ByVal b() As Byte,
                         ByVal count As UInt32,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Return send(remote, b, uint32_0, count, sent)
    End Function

    Public Function send(ByVal remote As IPEndPoint,
                         ByVal b() As Byte,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Return send(remote, b, array_size(b), sent)
    End Function

    Public Function send(ByVal remote_host As IPAddress,
                         ByVal remote_port As UInt16,
                         ByVal b() As Byte,
                         ByVal offset As UInt32,
                         ByVal count As UInt32,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Dim ec As event_comb = Nothing
        Dim local_sent As ref(Of UInt32) = Nothing
        Return New speaker_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If remote_host Is Nothing Then
                        Return False
                    Else
                        local_sent = New ref(Of UInt32)()
                        ec = send(New IPEndPoint(remote_host, remote_port),
                                  b,
                                  offset,
                                  count,
                                  local_sent)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(sent, +local_sent) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function send(ByVal remote_host As IPAddress,
                         ByVal remote_port As UInt16,
                         ByVal b() As Byte,
                         ByVal count As UInt32,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Return send(remote_host, remote_port, b, 0, count, sent)
    End Function

    Public Function send(ByVal remote_host As IPAddress,
                         ByVal remote_port As UInt16,
                         ByVal b() As Byte,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Return send(remote_host, remote_port, b, array_size(b), sent)
    End Function

    Public Function send(ByVal remote_host_or_ip As String,
                         ByVal remote_port As UInt16,
                         ByVal b() As Byte,
                         ByVal offset As UInt32,
                         ByVal count As UInt32,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Dim ec As event_comb = Nothing
        Dim p As ref(Of IPAddress) = Nothing
        Dim local_sent As ref(Of UInt32) = Nothing
        Return New speaker_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    p = New ref(Of IPAddress)()
                    If c.Client().ipv4() Then
                        ec = dns_cache.resolve_ipv4(remote_host_or_ip, p)
                    ElseIf c.Client().ipv6() Then
                        ec = dns_cache.resolve_ipv6(remote_host_or_ip, p)
                    Else
                        Return False
                    End If
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso Not p.empty() Then
                        local_sent = New ref(Of UInt32)()
                        ec = send(+p, remote_port, b, offset, count, local_sent)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(sent, +local_sent) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function send(ByVal remote_host_or_ip As String,
                         ByVal remote_port As UInt16,
                         ByVal b() As Byte,
                         ByVal count As UInt32,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Return send(remote_host_or_ip, remote_port, b, 0, count, sent)
    End Function

    Public Function send(ByVal remote_host_or_ip As String,
                         ByVal remote_port As UInt16,
                         ByVal b() As Byte,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
        Return send(remote_host_or_ip, remote_port, b, array_size(b), sent)
    End Function
End Class
