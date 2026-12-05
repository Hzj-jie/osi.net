
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Net
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.http.constants

Partial Public NotInheritable Class client
    Public Class string_response
        Inherits response
        Private _result As String

        Public Function result() As String
            Return _result
        End Function

        Friend Shared Shadows Function from(ByVal this As string_response,
                                            ByVal that As memory_stream_response) As Boolean
            If this Is Nothing Then
                Return True
            End If
            assert(Not that Is Nothing)
            Dim s As String = Nothing
            Dim r As Boolean = _client_rr.parse_response_body(that.headers, that.ms, s)
            that.close()
            If Not r OrElse Not response.from(this, that) Then
                Return False
            End If
            this._result = s
            Return True
        End Function

        Friend Shadows Function eva(ByVal status As ref(Of HttpStatusCode),
                                    ByVal headers As ref(Of WebHeaderCollection),
                                    ByVal result As ref(Of String)) As Boolean
            Return MyBase.eva(status, headers) AndAlso
                   _eva.eva(result, Me.result())
        End Function
    End Class

    Public Shared Function request(ByVal url As String,
                                   ByVal request_method As request_method,
                                   ByVal request_headers As map(Of String, vector(Of String)),
                                   ByVal request_body As Stream,
                                   ByVal request_length As UInt64,
                                   ByVal result As string_response,
                                   Optional ByVal request_comm As link_status = Nothing,
                                   Optional ByVal response_comm As link_status = Nothing) As event_comb
        Dim ec As event_comb = Nothing
        Dim r As memory_stream_response = Nothing
        Dim r_closed As New ref(Of singleentry)()
        Dim close_r As Action = Sub()
                                    If Not r Is Nothing AndAlso r_closed.p.mark_in_use() Then
                                        r.close()
                                    End If
                                End Sub
        Return New suspending_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = If(result Is Nothing, Nothing, New memory_stream_response())
                    ec = request(url,
                                 request_method,
                                 request_headers,
                                 request_body,
                                 request_length,
                                 r,
                                 request_comm,
                                 response_comm)
                    If Not waitfor(ec) Then
                        close_r()
                        Return False
                    End If
                    Return goto_next()
                End Function,
                Function() As Boolean
                    Try
                        Return ec.end_result() AndAlso
                               string_response.from(result, r) AndAlso
                               goto_end()
                    Finally
                        close_r()
                    End Try
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_r()
            End Sub)
    End Function
End Class
