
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
        Dim received_content_length As Int64 = -1
        Dim received_method As String = Nothing
        Dim received_chunked As Boolean = False
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                ec = New event_comb(Function() As Boolean
                                        assert(Not ctx Is Nothing)
                                        received_a = header_values(ctx.Request().Headers(), "X-Test-A")
                                        received_b = header_values(ctx.Request().Headers(), "X-Test-B")
                                        received_obj = header_values(ctx.Request().Headers(), "X-Test-Obj")
                                        received_vec = header_values(ctx.Request().Headers(), "X-Test-Vec")
                                        received_content_length = ctx.Request().ContentLength64()
                                        received_method = ctx.Request().HttpMethod()
                                        received_chunked = ctx.Request().chunked_transfer()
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
                assertion.equal(received_content_length, 5L)

                Dim piece_resp As New client.string_response()
                Dim slice As New piece(Encoding.UTF8().GetBytes("XXpayloadYY"), 2, 7)
                Dim piece_req As request_builder = request_builder.[New]().
                    with_url(generate_url("localhost", port, "/piece")).
                    with_body(slice)
                assertion.is_true(async_sync(piece_req.request(piece_resp)))
                assertion.equal(piece_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_body, "payload")
                assertion.equal(received_content_length, 7L)

                Dim ms_resp As New client.string_response()
                Using seeked_ms As New MemoryStream(Encoding.UTF8().GetBytes("12345world"))
                    seeked_ms.Position() = 5
                    Dim ms_req As request_builder = request_builder.[New]().
                        with_url(generate_url("localhost", port, "/seeked")).
                        with_body(seeked_ms)
                    assertion.is_true(async_sync(ms_req.request(ms_resp)))
                End Using
                assertion.equal(ms_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_body, "world")
                assertion.equal(received_content_length, 5L)

                Dim null_resp As New client.string_response()
                Dim null_req As request_builder = request_builder.[New]().
                    with_url(generate_url("localhost", port, "/null")).
                    with_body(CType(Nothing, String))
                assertion.is_true(async_sync(null_req.request(null_resp)))
                assertion.equal(null_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_method, "GET")
                assertion.equal(received_body, "")

                Dim empty_post_resp As New client.string_response()
                Dim empty_post_req As request_builder = request_builder.[New]().
                    with_url(generate_url("localhost", port, "/empty-post")).
                    with_method(osi.service.http.constants.request_method.POST)
                assertion.is_true(async_sync(empty_post_req.request(empty_post_resp)))
                assertion.equal(empty_post_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_method, "POST")
                assertion.equal(received_content_length, 0L)
                assertion.is_false(received_chunked)
                assertion.equal(received_body, "")

                Dim empty_str_resp As New client.string_response()
                Dim empty_str_req As request_builder = request_builder.[New]().
                    with_url(generate_url("localhost", port, "/empty-str")).
                    with_body("", Encoding.UTF8())
                assertion.is_true(async_sync(empty_str_req.request(empty_str_resp)))
                assertion.equal(empty_str_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_method, "POST")
                assertion.equal(received_content_length, 0L)
                assertion.is_false(received_chunked)
                assertion.equal(received_body, "")

                Dim empty_ms_resp As New client.string_response()
                Using empty_ms As New MemoryStream()
                    Dim empty_ms_req As request_builder = request_builder.[New]().
                        with_url(generate_url("localhost", port, "/empty-ms")).
                        with_body(empty_ms)
                    assertion.is_true(async_sync(empty_ms_req.request(empty_ms_resp)))
                End Using
                assertion.equal(empty_ms_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_method, "POST")
                assertion.equal(received_content_length, 0L)
                assertion.is_false(received_chunked)
                assertion.equal(received_body, "")

                Dim stream_resp As New client.string_response()
                Using raw_stream As Stream = New BufferedStream(New MemoryStream(Encoding.UTF8().GetBytes("chunked-body")))
                    Dim stream_req As request_builder = request_builder.[New]().
                        with_url(generate_url("localhost", port, "/reset-length")).
                        with_body("hello", Encoding.UTF8()).
                        with_body(raw_stream)
                    assertion.is_true(async_sync(stream_req.request(stream_resp)))
                End Using
                assertion.equal(stream_resp.status(), HttpStatusCode.OK)
                assertion.equal(received_method, "POST")
                assertion.is_true(received_chunked)
                assertion.equal(received_content_length, -1L)
                assertion.equal(received_body, "chunked-body")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
        Return True
    End Function
End Class
