
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.IO
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.constants

Public Module _proxy
    Private NotInheritable Class proxy_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Sub New()
        ServicePointManager.DefaultConnectionLimit() = max_int32
    End Sub

    Private Function sync_request(ByVal i As HttpListenerContext,
                                  ByVal o As HttpWebRequest,
                                  ByVal comm As link_status) As event_comb
        Dim ec As event_comb = Nothing
        Dim closed As New ref(Of singleentry)()
        Dim close_input As Action = Sub()
                                        If closed.p.mark_in_use() AndAlso Not i Is Nothing Then
                                            Try
                                                i.Request().InputStream().Close()
                                            Catch
                                            End Try
                                        End If
                                    End Sub
        Return New proxy_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If i Is Nothing OrElse
                       o Is Nothing OrElse
                       comm Is Nothing Then
                        Return False
                    End If
                    o.Method() = i.Request().HttpMethod()
                    If Not i.copy_headers_to(o) Then
                        Return False
                    ElseIf i.Request().HasEntityBody() Then
                        If i.chunked_transfer() OrElse i.Request().ContentLength64() < 0 Then
                            ec = o.write_request_body(i.Request().InputStream(),
                                                      comm,
                                                      comm,
                                                      False)
                        Else
                            ec = o.write_request_body(i.Request().InputStream(),
                                                      CULng(i.Request().ContentLength64()),
                                                      comm,
                                                      comm,
                                                      False)
                        End If
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        Return goto_end()
                    End If
                End Function,
                Function() As Boolean
                    close_input()
                    Return ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                    close_input()
                End If
            End Sub)
    End Function

    Private Function sync_response(ByVal i As HttpWebRequest,
                                   ByVal o As HttpListenerContext,
                                   ByVal comm As link_status) As event_comb
        Dim r As ref(Of HttpWebResponse) = Nothing
        Dim ec As event_comb = Nothing
        Dim closed As New ref(Of singleentry)()
        Dim cleanup As Action(Of Boolean, Boolean) =
            Sub(ByVal abort_req As Boolean, ByVal abort_resp As Boolean)
                If closed.p.mark_in_use() Then
                    If abort_req AndAlso Not i Is Nothing Then
                        Try
                            i.Abort()
                        Catch
                        End Try
                    End If
                    If Not r Is Nothing Then
                        Try
                            r.close()
                        Catch
                        End Try
                    End If
                    If Not o Is Nothing Then
                        Try
                            o.shutdown(abort:=abort_resp)
                        Catch
                        End Try
                    End If
                End If
            End Sub
        Return New proxy_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If i Is Nothing OrElse o Is Nothing OrElse comm Is Nothing Then
                        Return False
                    Else
                        r = New ref(Of HttpWebResponse)()
                        ec = i.get_response(r)
                        Return waitfor(ec, comm.timeout_ms) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso
                       Not (+r) Is Nothing AndAlso
                       (+r).copy_headers_to(o) Then
                        o.Response().StatusCode() = CInt((+r).StatusCode())
                        If Not (+r).StatusDescription().null_or_empty() Then
                            o.Response().StatusDescription() = (+r).StatusDescription()
                        End If
                        ec = (+r).read_response_body(o.Response().OutputStream(),
                                                     comm,
                                                     comm)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        cleanup(Not ec.end_result(), True)
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    Dim ok As Boolean = ec.end_result()
                    cleanup(False, Not ok)
                    Return ok AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                cleanup(True, True)
            End Sub)
    End Function

    Public Function proxy(ByVal i As HttpListenerContext,
                          ByVal o As String,
                          Optional ByVal request_comm As link_status = Nothing,
                          Optional ByVal response_comm As link_status = Nothing) As event_comb
        Dim request As HttpWebRequest = Nothing
        Dim ec As event_comb = Nothing
        Dim handed_to_response As Boolean = False
        Dim shutdown_done As New ref(Of singleentry)()
        Dim abort_downstream As Action = Sub()
                                             If shutdown_done.p.mark_in_use() Then
                                                 If Not request Is Nothing Then
                                                     Try
                                                         request.Abort()
                                                     Catch
                                                     End Try
                                                 End If
                                                 If Not i Is Nothing Then
                                                     Try
                                                         i.shutdown(abort:=True)
                                                     Catch
                                                     End Try
                                                 End If
                                             End If
                                         End Sub
        Return New proxy_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If i Is Nothing Then
                        Return False
                    End If
                    If o.null_or_empty() Then
                        abort_downstream()
                        Return False
                    End If
                    If request_comm Is Nothing Then
                        request_comm = link_status.request
                    End If
                    If try_create_http_web_request(o, request) Then
                        ec = sync_request(i, request, request_comm)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        abort_downstream()
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    If ec.end_result() Then
                        If response_comm Is Nothing Then
                            response_comm = link_status.response
                        End If
                        handed_to_response = True
                        ec = sync_response(request, i, response_comm)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        abort_downstream()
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
                If Not handed_to_response Then
                    abort_downstream()
                End If
            End Sub)
    End Function
End Module
