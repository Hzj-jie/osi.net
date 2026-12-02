
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Text
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class url_query_test
    <test>
    Private Shared Sub parse_valid_and_empty_key_queries()
        Dim r As map(Of String, vector(Of String)) = Nothing
        assertion.is_true(url_query.parse("a=1&b=2&flag", r))
        assertion.equal(r("a")(0), "1")
        assertion.equal(r("b")(0), "2")
        assertion.is_null(r("flag")(0))

        Dim bad1 As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(url_query.parse("=val", bad1))
        assertion.is_null(bad1)

        Dim bad2 As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(url_query.parse("a=1&=2", bad2))
        assertion.is_null(bad2)

        Dim bad3 As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(url_query.parse("&&&", bad3))
        assertion.is_null(bad3)

        Dim existing As New map(Of String, vector(Of String))()
        existing("k").emplace_back("v")
        assertion.is_false(url_query.parse("a=1&=2", existing))
        assertion.equal(existing.size(), CUInt(1))
        assertion.equal(existing("k"), vector.of("v"))
        assertion.is_false(url_query.parse("&&&", existing))
        assertion.equal(existing.size(), CUInt(1))
        assertion.equal(existing("k"), vector.of("v"))

        assertion.is_true(url_query.parse("k=v2&n=1", existing))
        assertion.equal(existing.size(), CUInt(2))
        assertion.equal(existing("k"), vector.of("v", "v2"))
        assertion.equal(existing("n"), vector.of("1"))
    End Sub

    <test>
    Private Shared Sub parse_request_without_query_initializes_empty_map()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(15))})
        Dim parsed As map(Of String, vector(Of String)) = Nothing
        Dim parse_ok As Boolean = False
        Dim existing As New map(Of String, vector(Of String))()
        existing("k").emplace_back("v")
        Dim parse_existing_ok As Boolean = False
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                ec = New event_comb(Function() As Boolean
                                        parse_ok = url_query.parse(ctx.Request(), parsed)
                                        parse_existing_ok = url_query.parse(ctx.Request(), existing)
                                        ctx.Response().StatusCode() = HttpStatusCode.OK
                                        ctx.Response().StatusDescription() = "OK"
                                        Return goto_end()
                                    End Function)
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Dim resp As New client.string_response()
                assertion.is_true(async_sync(request_builder.[New]().
                                                 with_url(generate_url("localhost", port, "/")).
                                                 request(resp)))
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.is_true(parse_ok)
                assertion.is_not_null(parsed)
                assertion.is_true(parsed.empty())
                assertion.is_true(parse_existing_ok)
                assertion.equal(existing("k")(0), "v")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    <test>
    Private Shared Sub parse_www_form_urlencoded_request_body_preserves_outputs_on_failure()
        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            Dim post_body As Action(Of String, Boolean) =
                Sub(ByVal body As String, ByVal expect_ok As Boolean)
                    Dim server_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Dim ctx As HttpListenerContext = listener.GetContext()
                            Try
                                Dim sentinel_map As New map(Of String, vector(Of String))()
                                sentinel_map("keep").emplace_back("val")
                                Dim res As map(Of String, vector(Of String)) = sentinel_map
                                Dim cs As String = "keep_cs"
                                Dim enc As Encoding = Encoding.ASCII
                                Dim body_piece As New piece(Encoding.UTF8.GetBytes(body))
                                assertion.equal(url_query.parse_www_form_urlencoded_request_body(
                                                    ctx.Request(),
                                                    body_piece,
                                                    res,
                                                    cs,
                                                    enc),
                                                expect_ok,
                                                body)
                                If expect_ok Then
                                    assertion.equal(cs, "utf-8", body)
                                    assertion.is_true(strsame(enc.WebName(), "utf-8", False), body)
                                    assertion.equal(res("a"), vector.of("1"), body)
                                Else
                                    assertion.reference_equal(res, sentinel_map, body)
                                    assertion.equal(res.size(), CUInt(1), body)
                                    assertion.equal(res("keep"), vector.of("val"), body)
                                    assertion.equal(cs, "keep_cs", body)
                                    assertion.reference_equal(enc, Encoding.ASCII, body)
                                End If
                                ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                                ctx.Response().ContentLength64() = 0
                            Finally
                                ctx.Response().Close()
                            End Try
                        End Sub)
                    Dim resp As New client.string_response()
                    assertion.is_true(async_sync(request_builder.[New]().
                                                     with_url(strcat("http://127.0.0.1:", port, "/")).
                                                     with_method(constants.request_method.POST).
                                                     with_header("Content-Type", "application/x-www-form-urlencoded; charset=utf-8").
                                                     with_body(body).
                                                     request(resp),
                                                 seconds_to_milliseconds(15)))
                    server_task.GetAwaiter().GetResult()
                End Sub

            post_body("=bad", False)
            post_body("&&&", False)
            post_body("a=1", True)

            listener.Stop()
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
