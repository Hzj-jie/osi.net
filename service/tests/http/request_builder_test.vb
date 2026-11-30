
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Net
Imports System.Text
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.http

Public NotInheritable Class request_builder_test
    Inherits [case]

    Private Shared Function header_values(ByVal headers As System.Collections.Specialized.NameValueCollection,
                                          ByVal key As String) As vector(Of String)
        Dim r As New vector(Of String)()
        Dim vs() As String = headers.GetValues(key)
        If vs Is Nothing Then
            Return r
        End If
        For i As Int32 = 0 To array_size_i(vs) - 1
            Dim parts() As String = vs(i).Split(","c)
            For j As Int32 = 0 To array_size_i(parts) - 1
                r.emplace_back(parts(j).Trim())
            Next
        Next
        Return r
    End Function

    Public Overrides Function run() As Boolean
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(15))})
        Dim received_a As vector(Of String) = Nothing
        Dim received_b As vector(Of String) = Nothing
        Dim received_obj As vector(Of String) = Nothing
        Dim received_vec As vector(Of String) = Nothing
        Dim received_body As String = Nothing
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                ec = New event_comb(Function() As Boolean
                                        assert(Not ctx Is Nothing)
                                        received_a = header_values(ctx.Request().Headers(), "X-Test-A")
                                        received_b = header_values(ctx.Request().Headers(), "X-Test-B")
                                        received_obj = header_values(ctx.Request().Headers(), "X-Test-Obj")
                                        received_vec = header_values(ctx.Request().Headers(), "X-Test-Vec")
                                        Using ms As New MemoryStream()
                                            ctx.Request().InputStream().CopyTo(ms)
                                            received_body = Encoding.UTF8().GetString(ms.ToArray())
                                        End Using
                                        Dim buff() As Byte = Encoding.UTF8().GetBytes("ok")
                                        ctx.Response().StatusCode() = HttpStatusCode.OK
                                        ctx.Response().StatusDescription() = "OK"
                                        Return waitfor(ctx.Response().write_response(buff,
                                                                                     0,
                                                                                     array_size(buff),
                                                                                     link_status.null)) AndAlso
                                               goto_end()
                                    End Function)
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Dim resp As New client.string_response()
                Dim req As request_builder = request_builder.[New]().
                    with_url(generate_url("localhost", port, "/echo")).
                    with_header("X-Test-A", "1").
                    with_header("X-Test-B", "2").
                    with_header("X-Test-A", "3").
                    with_headers().
                    with_header("X-Test-Obj", 42).
                    with_header("X-Test-Vec", vector.of("x", "y")).
                    with_body("hello", Encoding.UTF8())
                assertion.is_true(async_sync(req.request(resp)))
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.equal(resp.result(), "ok")
                assertion.equal(received_a, vector.of("1", "3"))
                assertion.equal(received_b, vector.of("2"))
                assertion.equal(received_obj, vector.of("42"))
                assertion.equal(received_vec, vector.of("x", "y"))
                assertion.equal(received_body, "hello")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
        Return True
    End Function
End Class
