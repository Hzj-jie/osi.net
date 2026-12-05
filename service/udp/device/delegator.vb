
Option Explicit On
Option Infer Off
Option Strict On

#Const SINGLE_OPERATION = True
Imports System.Net
Imports System.Net.Sockets
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.transmitter
Imports envs = osi.root.envs

' Maintain a very basic send / receive lock to ensure only one single direction operation is ongoing.
' Receive data from a certain set of remote hosts.
<type_attribute()>
Public NotInheritable Class delegator
    Inherits disposer(Of UdpClient)

    Public Shadows ReadOnly p As powerpoint
    Public ReadOnly id As String
#If SINGLE_OPERATION Then
    Private ReadOnly send_lock As New ref(Of event_comb_lock)()
    Private ReadOnly receive_lock As New ref(Of event_comb_lock)()
#End If
    Private ReadOnly sources As const_array(Of IPEndPoint)
    Private ReadOnly c As UdpClient

    Shared Sub New()
        type_attribute.of(Of delegator).set(trait.[New]().
            with_transmit_mode(trait.mode_t.duplex))
    End Sub

    Public Sub New(ByVal sources() As IPEndPoint, ByVal c As UdpClient)
        Me.New(sources, c, Nothing)
    End Sub

    Public Sub New(ByVal sources() As IPEndPoint, ByVal c As UdpClient, ByVal p As powerpoint)
        MyBase.New(c, Sub(ByVal x As UdpClient)
                          If Not x Is Nothing Then
                              x.Close()
                          End If
                      End Sub)
        assert(Not c Is Nothing)
        Me.c = c
        Me.sources = sources
        Me.id = c.identity()
        Me.p = p
        If Not p Is Nothing AndAlso envs.udp_trace Then
            raise_error("new conneciton ",
                        id,
                        " has been generated to the powerpoint ",
                        p.identity)
        End If

        Try
            ' max_packet_size is usually larger than MTU (1500 for ethernet), so we allow datagrams to be fragmented.
            Me.c.DontFragment() = False
        Catch ex As Exception
            typed_once_action(Of delegator).do(Sub()
                                                   raise_error(error_type.exclamation,
                                                               "Cannot set DontFragment flag, ex ",
                                                               ex.Message(),
                                                               ", this usually means configurations of ipv4 / ipv6 in ",
                                                               "the system are not correct.")
                                               End Sub)
        End Try
        ' We do not want icmp reset connect signal to make any trouble.
        Me.c.disable_icmp_reset()
    End Sub

    Public Function active() As Boolean
        Return c.active()
    End Function

    Public Function alive() As Boolean
        Return c.alive()
    End Function

    Public Function fixed_sources() As Boolean
        Return Not sources.null_or_empty()
    End Function

    Private Function unlock_send(ByVal buff() As Byte,
                                 ByVal len As UInt32,
                                 ByVal target As IPEndPoint,
                                 ByVal sent As ref(Of UInt32)) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If c.active() Then
                                      ec = c.send(buff, len, sent)
                                  ElseIf Not target Is Nothing Then
                                      ec = c.send(buff, len, target, sent)
                                  Else
                                      Return False
                                  End If
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function send(ByVal buff() As Byte,
                         ByVal len As UInt32,
                         Optional ByVal target As IPEndPoint = Nothing,
                         Optional ByVal sent As ref(Of UInt32) = Nothing) As event_comb
#If SINGLE_OPERATION Then
        Dim local_sent As New ref(Of UInt32)()
        Return send_lock.locked(Function() As event_comb
                                    Return unlock_send(buff, len, target, local_sent)
                                End Function,
                                Sub()
                                    eva(sent, +local_sent)
                                End Sub)
#Else
        Return unlock_send(buff, len, target, sent)
#End If
    End Function

    Private Function unlock_receive(ByVal result As ref(Of Byte()),
                                    ByVal source As ref(Of IPEndPoint)) As event_comb
        Dim ec As event_comb = Nothing
        Dim local_result As ref(Of Byte()) = Nothing
        Dim local_source As ref(Of IPEndPoint) = Nothing
        Return New event_comb(Function() As Boolean
                                  If fixed_sources() Then
                                      local_result = New ref(Of Byte())()
                                      local_source = New ref(Of IPEndPoint)()
                                      ec = c.receive(local_result, local_source)
                                  Else
                                      ec = c.receive(result, source)
                                  End If
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If Not ec.end_result() Then
                                      Return False
                                  End If
                                  If Not fixed_sources() Then
                                      Return goto_end()
                                  End If
                                  assert(Not +local_source Is Nothing)
                                  For i As UInt32 = uint32_0 To sources.size() - uint32_1
                                      If (+local_source).match_endpoint(sources(i)) Then
                                          Return eva(result, +local_result) AndAlso
                                                 eva(source, +local_source) AndAlso
                                                 goto_end()
                                      End If
                                  Next
                                  ' Drop datagrams from unknown sources.
                                  Return goto_begin()
                              End Function)
    End Function

    Public Function receive(ByVal result As ref(Of Byte()),
                            Optional ByVal source As ref(Of IPEndPoint) = Nothing) As event_comb
#If SINGLE_OPERATION Then
        Dim local_result As New ref(Of Byte())()
        Dim local_source As New ref(Of IPEndPoint)()
        Return receive_lock.locked(Function() As event_comb
                                       Return unlock_receive(local_result, local_source)
                                   End Function,
                                   Sub()
                                       eva(result, +local_result)
                                       eva(source, +local_source)
                                   End Sub)
#Else
        Return unlock_receive(result, source)
#End If
    End Function

    Public Function buffered_bytes() As Int32
        Return c.buffered_bytes()
    End Function

    Public Sub shutdown()
        c.shutdown()
    End Sub
End Class
