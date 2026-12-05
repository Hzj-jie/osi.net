
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Net
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils

Public Module _udpclient
    Private Function send(ByVal this As UdpClient,
                          ByVal s As Func(Of AsyncCallback, IAsyncResult),
                          ByVal r As ref(Of UInt32)) As event_comb
        assert(Not s Is Nothing)
        Return create(Function() As Boolean
                          Return Not this Is Nothing
                      End Function,
                      Function(ByVal p As ref(Of UInt32)) As event_comb
                          Return event_comb_async_operation.ctor(Function(ac As AsyncCallback) As IAsyncResult
                                                                     Return s(ac)
                                                                 End Function,
                                                                 Function(ar As IAsyncResult) As UInt32
                                                                     Return CUInt(this.EndSend(ar))
                                                                 End Function,
                                                                 p)
                      End Function,
                      r)
    End Function

    <Extension()> Public Function send(ByVal this As UdpClient,
                                       ByVal d() As Byte,
                                       ByVal len As UInt32,
                                       ByVal remote_endpoint As IPEndPoint,
                                       Optional ByVal r As ref(Of UInt32) = Nothing) As event_comb
        Return send(this, Function(ac) this.BeginSend(d, CInt(len), remote_endpoint, ac, Nothing), r)
    End Function

    <Extension()> Public Function send(ByVal this As UdpClient,
                                       ByVal d() As Byte,
                                       ByVal remote_endpoint As IPEndPoint,
                                       Optional ByVal r As ref(Of UInt32) = Nothing) As event_comb
        Return send(this, d, array_size(d), remote_endpoint, r)
    End Function

    <Extension()> Public Function send(ByVal this As UdpClient,
                                       ByVal d() As Byte,
                                       ByVal len As UInt32,
                                       Optional ByVal r As ref(Of UInt32) = Nothing) As event_comb
        Return send(this, Function(ac) this.BeginSend(d, CInt(len), ac, Nothing), r)
    End Function

    <Extension()> Public Function send(ByVal this As UdpClient,
                                       ByVal d() As Byte,
                                       Optional ByVal r As ref(Of UInt32) = Nothing) As event_comb
        Return send(this, d, array_size(d), r)
    End Function

    <Extension()> Public Function send(ByVal this As UdpClient,
                                       ByVal d() As Byte,
                                       ByVal len As UInt32,
                                       ByVal host As String,
                                       ByVal port As UInt16,
                                       Optional ByVal r As ref(Of UInt32) = Nothing) As event_comb
        Return send(this, Function(ac) this.BeginSend(d, CInt(len), host, CInt(port), ac, Nothing), r)
    End Function

    <Extension()> Public Function send(ByVal this As UdpClient,
                                       ByVal d() As Byte,
                                       ByVal host As String,
                                       ByVal port As UInt16,
                                       Optional ByVal r As ref(Of UInt32) = Nothing) As event_comb
        Return send(this, d, array_size(d), host, port, r)
    End Function

    <Extension()> Public Function receive(ByVal this As UdpClient,
                                          Optional ByVal r As ref(Of Byte()) = Nothing,
                                          Optional ByVal ep As ref(Of IPEndPoint) = Nothing) _
                                         As event_comb
        Dim ec As event_comb = Nothing
        Dim p As ref(Of pair(Of Byte(), IPEndPoint)) = Nothing
        Return New event_comb(Function() As Boolean
                                  If this Is Nothing Then
                                      Return False
                                  End If
                                  p = New ref(Of pair(Of Byte(), IPEndPoint))()
                                  ec = event_comb_async_operation.ctor(
                                           Function(ac As AsyncCallback) As IAsyncResult
                                               Return this.BeginReceive(ac, Nothing)
                                           End Function,
                                           Function(ar As IAsyncResult) As pair(Of Byte(), IPEndPoint)
                                               Dim rep As IPEndPoint = Nothing
                                               Dim rtn() As Byte = this.EndReceive(ar, rep)
                                               Return pair.emplace_of(rtn, rep)
                                           End Function,
                                           p)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(r, (+p).first) AndAlso
                                         eva(ep, (+p).second) AndAlso
                                         goto_end()
                              End Function)
    End Function
End Module
