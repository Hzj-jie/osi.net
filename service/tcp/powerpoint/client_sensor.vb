
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net.Sockets
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.utils
Imports osi.service.transmitter

Public Class client_sensor
    Private Class client_indicator
        Implements sync_indicator

        Private Shared ReadOnly peek_buff() As Byte = New Byte(0) {}
        Private ReadOnly c As TcpClient
        Private ReadOnly checker As client_checker

        Public Sub New(ByVal c As TcpClient, ByVal p As powerpoint)
            assert(Not c Is Nothing)
            Me.c = c
            Me.checker = New client_checker(c, p)
        End Sub

        Public Function indicate(ByRef pending As Boolean) As Boolean Implements sync_indicator.indicate
            If Not checker.check() Then
                Return False
            End If
            Dim b As Int32 = c.buffered_bytes()
            If b < 0 Then
                Return False
            End If
            If b > 0 Then
                pending = True
                Return True
            End If
            If c.Client().poll_error() Then
                Return False
            End If
            If c.Client().poll_read() Then
                Dim nb As Int32 = c.buffered_bytes()
                If nb < 0 Then
                    Return False
                End If
                If nb > 0 Then
                    pending = True
                    Return True
                End If
                Try
                    If c.Client().Receive(peek_buff, 0, 1, SocketFlags.Peek) <= 0 Then
                        Return False
                    End If
                Catch
                    Return False
                End Try
                pending = True
                Return True
            End If
            pending = False
            Return True
        End Function
    End Class

    Private Class tcpclient_sensor
        Implements sensor

        Private Shared ReadOnly buff() As Byte
        Private Shared ReadOnly buff_size As Int32
        Private ReadOnly c As TcpClient
        Private ReadOnly checker As client_checker

        Shared Sub New()
            buff_size = 1
            ReDim buff(buff_size - 1)
        End Sub

        Public Sub New(ByVal c As TcpClient, ByVal p As powerpoint)
            assert(Not c Is Nothing)
            Me.c = c
            Me.checker = New client_checker(c, p)
        End Sub

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Dim ec As event_comb = Nothing
            Dim result As ref(Of Int32) = Nothing
            Dim io_failed As atomic_bool = Nothing
            Return New event_comb(Function() As Boolean
                                      If checker.check() Then
                                          result = New ref(Of Int32)()
                                          io_failed = New atomic_bool()
                                          ec = event_comb_async_operation.ctor(
                                                   Function(ac As AsyncCallback) As IAsyncResult
                                                       Try
                                                           Return c.Client().BeginReceive(buff,
                                                                                          0,
                                                                                          buff_size,
                                                                                          SocketFlags.Peek,
                                                                                          ac,
                                                                                          Nothing)
                                                       Catch
                                                           io_failed.set(True)
                                                           Throw
                                                       End Try
                                                   End Function,
                                                   Function(ar As IAsyncResult) As Int32
                                                       Try
                                                           Return c.Client().EndReceive(ar)
                                                       Catch
                                                           io_failed.set(True)
                                                           Throw
                                                       End Try
                                                   End Function,
                                                   result)
                                          Return waitfor(ec, timeout_ms) AndAlso
                                                 goto_next()
                                      Else
                                          Return False
                                      End If
                                  End Function,
                                  Function() As Boolean
                                      If ec.end_result() Then
                                          Return ((+result) = buff_size) AndAlso
                                                 eva(pending, True) AndAlso
                                                 goto_end()
                                      Else
                                          Return timeout_ms >= 0 AndAlso
                                                 Not (+io_failed) AndAlso
                                                 eva(pending, False) AndAlso
                                                 goto_end()
                                      End If
                                  End Function)
        End Function
    End Class

    Public Shared Function socket_sensor(ByVal c As TcpClient, ByVal p As powerpoint) As sensor
        Return New indicator_sensor_adapter(New client_indicator(c, p))
    End Function

    Public Shared Function stream_sensor(ByVal c As TcpClient, ByVal p As powerpoint) As sensor
        Return New tcpclient_sensor(c, p)
    End Function

    Public Shared Function create(ByVal c As TcpClient, ByVal p As powerpoint) As sensor
        Return If(constants.use_socket, socket_sensor(c, p), stream_sensor(c, p))
    End Function
End Class
