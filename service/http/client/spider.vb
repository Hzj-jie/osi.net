
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Net
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.service.http.constants

Partial Public NotInheritable Class client
    Private Shared Function spider_consume(ByVal url As String,
                                           ByVal request_method As request_method,
                                           ByVal request_headers As map(Of String, vector(Of String)),
                                           ByVal request_body As Stream,
                                           ByVal request_length As UInt64,
                                           ByVal result As response,
                                           ByVal request_comm As link_status,
                                           ByVal response_comm As link_status) As event_comb
        Dim ec As event_comb = Nothing
        Dim r As stream_response = Nothing
        Return New suspending_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = New stream_response(Stream.Null)
                    ec = request(url,
                                 request_method,
                                 request_headers,
                                 request_body,
                                 request_length,
                                 r,
                                 request_comm,
                                 response_comm)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso
                       response.from(result, r) Then
                        Return goto_end()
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

    Private Shared Function spider_not_consume(ByVal url As String,
                                               ByVal request_method As request_method,
                                               ByVal request_headers As map(Of String, vector(Of String)),
                                               ByVal request_body As Stream,
                                               ByVal request_length As UInt64,
                                               ByVal result As response,
                                               ByVal request_comm As link_status,
                                               ByVal response_comm As link_status) As event_comb
        Dim ec As event_comb = Nothing
        Dim r As ref(Of HttpWebResponse) = Nothing
        Dim closed As New ref(Of singleentry)()
        Dim close_r As Action = Sub()
                                    If closed.p.mark_in_use() AndAlso Not r Is Nothing Then
                                        Try
                                            r.close()
                                        Catch
                                        End Try
                                    End If
                                End Sub
        Return New suspending_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = New ref(Of HttpWebResponse)()
                    ec = request(url,
                                 request_method,
                                 request_headers,
                                 request_body,
                                 request_length,
                                 r,
                                 request_comm,
                                 response_comm)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Dim ok As Boolean = ec.end_result() AndAlso
                                        response.from(result, +r)
                    close_r()
                    Return ok AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_r()
            End Sub)
    End Function

    Public Shared Function spider(ByVal url As String,
                                  ByVal request_method As request_method,
                                  ByVal request_headers As map(Of String, vector(Of String)),
                                  ByVal request_body As Stream,
                                  ByVal request_length As UInt64,
                                  ByVal result As response,
                                  Optional ByVal request_comm As link_status = Nothing,
                                  Optional ByVal response_comm As link_status = Nothing,
                                  Optional ByVal consume_data As Boolean = False) As event_comb
        Return If(consume_data,
                  spider_consume(url,
                                 request_method,
                                 request_headers,
                                 request_body,
                                 request_length,
                                 result,
                                 request_comm,
                                 response_comm),
                  spider_not_consume(url,
                                     request_method,
                                     request_headers,
                                     request_body,
                                     request_length,
                                     result,
                                     request_comm,
                                     response_comm))
    End Function
End Class
