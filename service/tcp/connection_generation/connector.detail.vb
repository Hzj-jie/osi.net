
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utils
Imports osi.root.procedure
Imports osi.service.dns

Partial Public NotInheritable Class connector
    Private NotInheritable Class connector_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Private Function connect(ByVal add As IPAddress, ByVal r As ref(Of TcpClient)) As event_comb
        assert(Not add Is Nothing)
        assert(Not p Is Nothing)
        assert(p.is_outgoing)
        Dim ec As event_comb = Nothing
        Dim c As TcpClient = Nothing
        Dim accepted As ref(Of Boolean) = Nothing
        Dim handed_over As Boolean = False
        Dim shutdown_once As New ref(Of singleentry)()
        Dim shutdown_c As Action = Sub()
                                       If Not handed_over AndAlso
                                          Not c Is Nothing AndAlso
                                          shutdown_once.p.mark_in_use() Then
                                           c.shutdown()
                                       End If
                                   End Sub
        Return New connector_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    c = New TcpClient(p.address_family)
                    c.set_no_delay(True)
                    ec = _tcpclient.connect(c, New IPEndPoint(add, p.port))
                    If Not waitfor(ec, p.connecting_timeout_ms) Then
                        shutdown_c()
                        Return False
                    End If
                    Return goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end() Then
                        ec.cancel()
                    End If
                    If ec.end_result() Then
                        accepted = New ref(Of Boolean)()
                        ec = powerpoint.challenger.[New](p, c)(accepted)
                        If Not waitfor(ec) Then
                            shutdown_c()
                            Return False
                        End If
                        Return goto_next()
                    Else
                        If tcp_trace Then
                            raise_error(error_type.warning,
                                        "failed to connect to ",
                                        p.identity)
                        End If
                        shutdown_c()
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    assert(Not c Is Nothing)
                    If ec.end_result() AndAlso +accepted AndAlso eva(r, c) Then
                        If r Is Nothing Then
                            shutdown_c()
                        Else
                            handed_over = True
                        End If
                        Return goto_end()
                    End If
                    shutdown_c()
                    Return False
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                shutdown_c()
            End Sub)
    End Function

    Private Function connect(ByVal r As ref(Of TcpClient)) As event_comb
        assert(Not p Is Nothing)
        assert(p.is_outgoing)
        Dim ec As event_comb = Nothing
        Dim add As ref(Of IPAddress) = Nothing
        Return New connector_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    add = New ref(Of IPAddress)()
                    ec = If(p.ipv4,
                            dns_cache.resolve_ipv4(p.host_or_ip, add),
                            dns_cache.resolve_ipv6(p.host_or_ip, add))
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso Not (+add) Is Nothing Then
                        ec = connect(+add, r)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        If tcp_trace Then
                            raise_error(error_type.warning,
                                        "failed to resolve host or ip ",
                                        p.host_or_ip,
                                        " to ip address for ",
                                        p.identity)
                        End If
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Private Function connect(ByVal r As ref(Of ref_client)) As event_comb
        Dim ec As event_comb = Nothing
        Dim c As ref(Of TcpClient) = Nothing
        Dim handed_over As Boolean = False
        Dim shutdown_once As New ref(Of singleentry)()
        Dim shutdown_c As Action = Sub()
                                       If Not handed_over AndAlso
                                          Not c Is Nothing AndAlso
                                          Not c.empty() AndAlso
                                          shutdown_once.p.mark_in_use() Then
                                           Call (+c).shutdown()
                                       End If
                                   End Sub
        Return New connector_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    c = New ref(Of TcpClient)()
                    ec = connect(c)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso assert(Not c.empty()) AndAlso eva(r, New ref_client(p, +c)) Then
                        If r Is Nothing Then
                            shutdown_c()
                        Else
                            handed_over = True
                        End If
                        Return goto_end()
                    End If
                    shutdown_c()
                    Return False
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                shutdown_c()
            End Sub)
    End Function
End Class
