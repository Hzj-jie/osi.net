
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.transmitter

Partial Public Class client_flow_adapter
    Private Class client_socket_flow_adapter
        Implements flow

        Private ReadOnly c As TcpClient
        Private ReadOnly single_send_size As UInt32
        Private ReadOnly sensor As sensor
        Private ReadOnly timeout As transceive_timeout

        Public Sub New(ByVal c As TcpClient, ByVal p As powerpoint)
            assert(Not c Is Nothing)
            assert(Not p Is Nothing)
            Me.c = c
            Me.sensor = client_sensor.socket_sensor(c, p)
            Me.single_send_size = c.send_buff_size()
            Me.timeout = p.transceive_timeout()
        End Sub

        'connection_flow_adapter will take care of overall timeout and shutting down connection
        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow.send
            Return sync_async(Function() As Boolean
                                  If Not c.alive() OrElse
                                     single_send_size = 0 OrElse
                                     offset > array_size(buff) OrElse
                                     count > array_size(buff) - offset Then
                                      Return False
                                  ElseIf count = 0 Then
                                      Return eva(sent, uint32_0)
                                  ElseIf c.poll_write() Then
                                      Dim size As UInt32 = min(count, single_send_size)
                                      assert(size > 0)
                                      Dim s As Int32 = 0
                                      Try
                                          s = c.Client().Send(buff,
                                                              CInt(offset),
                                                              CInt(size),
                                                              SocketFlags.None)
                                      Catch
                                          Return False
                                      End Try
                                      If s <= 0 Then
                                          Return False
                                      End If
                                      timeout.update_send(CUInt(s))
                                      Return eva(sent, CUInt(s))
                                  ElseIf c.Client().poll_error() Then
                                      Return False
                                  Else
                                      Return Not timeout.send_timeout() AndAlso eva(sent, uint32_0)
                                  End If
                              End Function)
        End Function

        Public Function receive(ByVal buff() As Byte,
                                ByVal offset As UInt32,
                                ByVal count As UInt32,
                                ByVal result As ref(Of UInt32)) As event_comb Implements flow.receive
            Return sync_async(Function() As Boolean
                                  If Not c.alive() Then
                                      Return False
                                  ElseIf offset > array_size(buff) OrElse
                                         count > array_size(buff) - offset Then
                                      Return False
                                  ElseIf count = 0 Then
                                      Return eva(result, uint32_0)
                                  Else
                                      Dim b As Int32 = c.buffered_bytes()
                                      If b < 0 Then
                                          Return False
                                      End If
                                      If b = 0 Then
                                          If c.Client().poll_error() Then
                                              Return False
                                          End If
                                          If Not c.Client().poll_read() Then
                                              Return Not timeout.receive_timeout() AndAlso eva(result, uint32_0)
                                          End If
                                          b = c.buffered_bytes()
                                          If b < 0 Then
                                              Return False
                                          End If
                                      End If
                                      Dim size As UInt32 = min(count, If(b > 0, CUInt(b), uint32_1))
                                      assert(size > 0)
                                      Dim r As Int32 = 0
                                      Try
                                          r = c.Client().Receive(buff,
                                                                 CInt(offset),
                                                                 CInt(size),
                                                                 SocketFlags.None)
                                      Catch
                                          Return False
                                      End Try
                                      If r <= 0 Then
                                          Return False
                                      End If
                                      timeout.update_receive(CUInt(r))
                                      Return eva(result, CUInt(r))
                                  End If
                              End Function)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements flow.sense
            Return sensor.sense(pending, timeout_ms)
        End Function
    End Class
End Class
