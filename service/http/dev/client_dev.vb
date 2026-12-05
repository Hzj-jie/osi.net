
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.service.convertor
Imports osi.service.transmitter

Public Class client_dev
    Protected Shared ReadOnly attribute As trait
    Protected ReadOnly send_link_status As link_status
    Protected ReadOnly receive_link_status As link_status
    Protected ReadOnly host As String
    Protected ReadOnly port As UInt16
    Private ReadOnly id As String

    Shared Sub New()
        attribute = trait.[New]().
                        with_transmit_mode(trait.mode_t.send_receive).
                        with_concurrent_operation(False)
    End Sub

    Public Sub New(ByVal host As String,
                   ByVal port As UInt16,
                   Optional ByVal send_link_status As link_status = Nothing,
                   Optional ByVal receive_link_status As link_status = Nothing)
        Me.host = host
        Me.port = port
        Me.send_link_status = send_link_status
        Me.receive_link_status = receive_link_status
        Me.id = strcat(Me.GetType().Name(), "@", host, ":", port)
    End Sub

    Public Sub New(ByVal host As IPAddress,
                   ByVal port As UInt16,
                   Optional ByVal send_link_status As link_status = Nothing,
                   Optional ByVal receive_link_status As link_status = Nothing)
        Me.New(Convert.ToString(host), port, send_link_status, receive_link_status)
    End Sub

    Public Sub New(ByVal remote As IPEndPoint,
                   Optional ByVal send_link_status As link_status = Nothing,
                   Optional ByVal receive_link_status As link_status = Nothing)
        Me.New(If(remote Is Nothing, [default](Of IPAddress).null, remote.Address()),
               If(remote Is Nothing, uint16_0, CUShort(remote.Port())),
               send_link_status,
               receive_link_status)
    End Sub

    'for configuration or arguments
    Public Sub New(ByVal host As String,
                   ByVal port As String,
                   ByVal connect_timeout_ms As String,
                   ByVal response_timeout_ms As String,
                   ByVal buff_size As String,
                   ByVal rate_sec As String,
                   ByVal max_content_length As String)
        Me.New(host,
               port.to(Of UInt16)(),
               New link_status(connect_timeout_ms,
                               buff_size,
                               rate_sec,
                               max_content_length),
               New link_status(response_timeout_ms,
                               buff_size,
                               rate_sec,
                               max_content_length))
    End Sub

    Private NotInheritable Class client_dev_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Public Function question(Of R As {client.response, New})(ByVal sr As Func(Of R, event_comb),
                                                             ByVal on_success As Func(Of R, Boolean)) As event_comb
        Dim ec As event_comb = Nothing
        Dim result As R = Nothing
        Return New client_dev_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If sr Is Nothing Then
                        Return False
                    Else
                        result = New R()
                        ec = sr(result)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           result.status() = HttpStatusCode.OK AndAlso
                           Not result.headers() Is Nothing AndAlso
                           strsame(result.headers()(HttpResponseHeader.ContentType),
                                   constants.commander_content_type,
                                   strlen(constants.commander_content_type),
                                   False) AndAlso
                           (on_success Is Nothing OrElse on_success(result)) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function question(Of R As {client.response, New})(ByVal sr As Func(Of R, event_comb)) As event_comb
        Return question(sr, Nothing)
    End Function

    Protected Shared Function identity(ByVal c As client_dev) As String
        assert(Not c Is Nothing)
        Return c.id
    End Function

    Protected Shared Sub close(ByVal c As client_dev)
    End Sub

    Protected Shared Function validate(ByVal c As client_dev) As Boolean
        Return True
    End Function
End Class
