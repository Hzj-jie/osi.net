
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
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

    Private Sub New()
    End Sub
End Class
