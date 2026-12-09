
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class headers_extension_test
    Private Shared Sub verify_request(ByVal listener As HttpListener,
                                      ByVal port As UInt16,
                                      ByVal raw As String,
                                      ByVal check As Action(Of HttpListenerContext))
        Dim ctx_task As Threading.Tasks.Task(Of HttpListenerContext) = listener.GetContextAsync()
        Using client As New TcpClient("127.0.0.1", port)
            Dim b() As Byte = Encoding.ASCII.GetBytes(raw)
            client.GetStream().Write(b, 0, b.Length)
            client.GetStream().Flush()
            Dim ctx As HttpListenerContext = ctx_task.GetAwaiter().GetResult()
            check(ctx)
            ctx.Response().Close()
        End Using
    End Sub

    <test>
    Private Shared Sub referer_returns_nothing_when_header_missing()
        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            verify_request(listener,
                           port,
                           "GET / HTTP/1.1" & vbCrLf & "Host: 127.0.0.1" & vbCrLf & "Connection: close" & vbCrLf & vbCrLf,
                           Sub(ctx As HttpListenerContext)
                               assertion.is_null(ctx.Request().referer())
                               assertion.is_null(ctx.referer())
                           End Sub)

            verify_request(listener,
                           port,
                           "GET / HTTP/1.1" & vbCrLf & "Host: 127.0.0.1" & vbCrLf & "Referer: http://example.com/a" & vbCrLf & "Connection: close" & vbCrLf & vbCrLf,
                           Sub(ctx As HttpListenerContext)
                               assertion.equal(ctx.Request().referer(), "http://example.com/a")
                               assertion.equal(ctx.referer(), "http://example.com/a")
                           End Sub)

            listener.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub range_series_parses_valid_and_rejects_negative_zero_suffix_and_inverted_bounds()
        Dim r As pair(Of String, vector(Of pair(Of Int64, Int64))) = Nothing

        r = "bytes=0-0".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(0L, 0L))
            End If
        End If

        r = "bytes=0-10, 20-30".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), CUInt(2)) Then
                assertion.equal(r.second(0), pair.of(0L, 10L))
                assertion.equal(r.second(1), pair.of(20L, 30L))
            End If
        End If

        r = "bytes=5-".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(5L, constants.headers.values.range.not_presented))
            End If
        End If

        r = "bytes=-5".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(constants.headers.values.range.not_presented, 5L))
            End If
        End If

        Dim h As New WebHeaderCollection()
        h(HttpRequestHeader.Range) = "bytes=1-2"
        r = h.range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(1L, 2L))
            End If
        End If

        Dim invalid() As String = {
            "bytes=-",
            "bytes=-0",
            "bytes=0--0",
            "bytes=0--1",
            "bytes=--5",
            "bytes=-1-5",
            "bytes=10-5",
            "bytes=0--2147483648",
            "bytes=--2147483648",
            "bytes=+0-5",
            "bytes=0-+5",
            "bytes=0-10,10-5",
            "=0-10",
            "   =0-10",
            " bytes=0-10",
            "bytes =0-10",
            "by tes=0-10"
        }
        For Each s As String In invalid
            assertion.is_null(s.range_series(), s)
        Next
    End Sub

    <test>
    Private Shared Sub parse_charset_and_encoding_handles_rfc_content_type_variants()
        Dim cs As String = Nothing
        Dim enc As Encoding = Nothing

        Dim valid() As System.Tuple(Of String, String, String) = {
            System.Tuple.Create("text/html; charset=utf-8", "utf-8", "utf-8"),
            System.Tuple.Create("text/html; CHARSET=UTF-8", "UTF-8", "utf-8"),
            System.Tuple.Create("text/html; charset=utf-8; boundary=foo", "utf-8", "utf-8"),
            System.Tuple.Create("text/html; boundary=foo; charset=iso-8859-1; q=1", "iso-8859-1", "iso-8859-1"),
            System.Tuple.Create("text/html; charset=""utf-8""", "utf-8", "utf-8"),
            System.Tuple.Create("text/html; charset = ""utf-8"" ; boundary=bar", "utf-8", "utf-8"),
            System.Tuple.Create("text/html; charset = utf-8", "utf-8", "utf-8")
        }
        For Each item As System.Tuple(Of String, String, String) In valid
            cs = Nothing
            enc = Nothing
            assertion.is_true(item.Item1.parse_charset(cs), item.Item1)
            assertion.equal(cs, item.Item2, item.Item1)
            assertion.is_true(item.Item1.parse_encoding(enc), item.Item1)
            If assertion.is_not_null(enc, item.Item1) Then
                assertion.is_true(strsame(enc.WebName(), item.Item3, False), item.Item1)
            End If
        Next

        Dim invalid() As String = {
            Nothing,
            "",
            "text/html",
            "text/html; charset=",
            "text/html; charset=""""",
            "text/html; charset=   ; boundary=foo",
            "text/html; xcharset=utf-8"
        }
        For Each s As String In invalid
            cs = "stale"
            enc = Nothing
            assertion.is_false(s.parse_charset(cs), If(s, "<null>"))
            assertion.is_false(s.parse_encoding(enc), If(s, "<null>"))
        Next
    End Sub

    <test>
    Private Shared Sub parse_charset_and_www_form_urlencoded_handles_leading_equals_parameters()
        Dim invalid() As String = {
            "=utf-8",
            "text/html;=utf-8",
            "application/x-www-form-urlencoded;=utf-8"
        }
        For Each s As String In invalid
            Dim cs As String = "stale"
            Dim enc As Encoding = Nothing
            assertion.is_false(s.parse_charset(cs), s)
            assertion.equal(cs, "stale", s)
            assertion.is_false(s.parse_encoding(enc), s)
            assertion.is_null(enc, s)
        Next

        Dim valid() As String = {
            "text/html;=foo;charset=utf-8",
            "application/x-www-form-urlencoded;=foo;charset=utf-8"
        }
        For Each s As String In valid
            Dim cs As String = Nothing
            Dim enc As Encoding = Nothing
            assertion.is_true(s.parse_charset(cs), s)
            assertion.equal(cs, "utf-8", s)
            assertion.is_true(s.parse_encoding(enc), s)
            If assertion.is_not_null(enc, s) Then
                assertion.is_true(strsame(enc.WebName(), "utf-8", False), s)
            End If
        Next

        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            verify_request(listener,
                           port,
                           "POST / HTTP/1.1" & vbCrLf &
                           "Host: 127.0.0.1" & vbCrLf &
                           "Content-Type: application/x-www-form-urlencoded;=utf-8" & vbCrLf &
                           "Content-Length: 3" & vbCrLf &
                           "Connection: close" & vbCrLf & vbCrLf &
                           "a=1",
                           Sub(ctx As HttpListenerContext)
                               Dim cs As String = "stale"
                               Dim enc As Encoding = Nothing
                               assertion.is_false(ctx.is_www_form_urlencoded(cs, enc))
                               assertion.equal(cs, "stale")
                               assertion.is_null(enc)
                           End Sub)

            verify_request(listener,
                           port,
                           "POST / HTTP/1.1" & vbCrLf &
                           "Host: 127.0.0.1" & vbCrLf &
                           "Content-Type: application/x-www-form-urlencoded;=foo;charset=utf-8" & vbCrLf &
                           "Content-Length: 3" & vbCrLf &
                           "Connection: close" & vbCrLf & vbCrLf &
                           "a=1",
                           Sub(ctx As HttpListenerContext)
                               Dim cs As String = Nothing
                               Dim enc As Encoding = Nothing
                               assertion.is_true(ctx.is_www_form_urlencoded(cs, enc))
                               assertion.equal(cs, "utf-8")
                               If assertion.is_not_null(enc) Then
                                   assertion.is_true(strsame(enc.WebName(), "utf-8", False))
                               End If
                           End Sub)

            listener.Stop()
        End Using
    End Sub

    Private Shared Function send_raw_http(ByVal port As UInt16,
                                          ByVal raw As String) As String
        Using client As New TcpClient("127.0.0.1", port)
            Dim b() As Byte = Encoding.ASCII.GetBytes(raw)
            Dim stream As NetworkStream = client.GetStream()
            stream.Write(b, 0, b.Length())
            stream.Flush()
            Using ms As New MemoryStream()
                stream.CopyTo(ms)
                Return Encoding.UTF8.GetString(ms.ToArray())
            End Using
        End Using
    End Function

    <test>
    Private Shared Sub proxy_forwards_known_and_unknown_length_post_bodies()
        Dim backend_port As UInt16 = rnd_port()
        Dim proxy_port As UInt16 = rnd_port()
        Dim backend_url As String = strcat("http://127.0.0.1:", backend_port, "/")
        Using backend As New HttpListener(),
              front As New HttpListener()
            backend.Prefixes.Add(backend_url)
            front.Prefixes.Add(strcat("http://127.0.0.1:", proxy_port, "/"))
            backend.Start()
            front.Start()

            Dim handle_one As Action(Of Boolean) =
                Sub(ByVal expect_unknown_len As Boolean)
                    Dim backend_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Dim bctx As HttpListenerContext = backend.GetContext()
                            Try
                                Using sr As New StreamReader(bctx.Request().InputStream(), Encoding.UTF8)
                                    Dim body As String = sr.ReadToEnd()
                                    Dim resp() As Byte = Encoding.UTF8.GetBytes("echo:" & body)
                                    bctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                                    bctx.Response().ContentLength64() = resp.Length()
                                    bctx.Response().OutputStream().Write(resp, 0, resp.Length())
                                End Using
                            Finally
                                bctx.Response().Close()
                            End Try
                        End Sub)
                    Dim front_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Dim fctx As HttpListenerContext = front.GetContext()
                            If expect_unknown_len Then
                                fctx.Request().Headers().Remove("Transfer-Encoding")
                                assertion.is_true(fctx.Request().HasEntityBody())
                                assertion.is_false(fctx.chunked_transfer())
                                assertion.less(fctx.Request().ContentLength64(), 0L)
                            End If
                            assertion.is_true(async_sync(proxy(fctx, backend_url)))
                        End Sub)
                    Dim resp_text As String = Nothing
                    If expect_unknown_len Then
                        resp_text = send_raw_http(proxy_port,
                                                  "POST / HTTP/1.1" & vbCrLf &
                                                  "Host: 127.0.0.1" & vbCrLf &
                                                  "Transfer-Encoding: chunked" & vbCrLf &
                                                  "Connection: close" & vbCrLf &
                                                  vbCrLf &
                                                  "d" & vbCrLf &
                                                  "unknown-body!" & vbCrLf &
                                                  "0" & vbCrLf &
                                                  vbCrLf)
                        assertion.is_true(resp_text.Contains("echo:unknown-body!"), resp_text)
                    Else
                        resp_text = send_raw_http(proxy_port,
                                                  "POST / HTTP/1.1" & vbCrLf &
                                                  "Host: 127.0.0.1" & vbCrLf &
                                                  "Content-Length: 11" & vbCrLf &
                                                  "Connection: close" & vbCrLf &
                                                  vbCrLf &
                                                  "known-body!")
                        assertion.is_true(resp_text.Contains("echo:known-body!"), resp_text)
                    End If
                    front_task.GetAwaiter().GetResult()
                    backend_task.GetAwaiter().GetResult()
                End Sub

            handle_one(False)
            handle_one(True)

            front.Stop()
            backend.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub header_helpers_work_on_request_and_response_collections()
        ' Request-typed WebHeaderCollection (locked to HttpRequestHeader).
        Dim req_gzip As New WebHeaderCollection()
        req_gzip(HttpRequestHeader.ContentEncoding) = "gzip"
        req_gzip(HttpRequestHeader.Connection) = "keep-alive"
        req_gzip(HttpRequestHeader.TransferEncoding) = "chunked"
        assertion.is_true(req_gzip.gzip())
        assertion.is_false(req_gzip.deflate())
        assertion.is_true(req_gzip.keep_alive())
        assertion.is_true(req_gzip.chunked_transfer())

        Dim req_deflate As New WebHeaderCollection()
        req_deflate(HttpRequestHeader.ContentEncoding) = "deflate"
        req_deflate(HttpRequestHeader.KeepAlive) = "true"
        assertion.is_false(req_deflate.gzip())
        assertion.is_true(req_deflate.deflate())
        assertion.is_true(req_deflate.keep_alive())
        assertion.is_false(req_deflate.chunked_transfer())

        ' Response-typed WebHeaderCollection (locked to HttpResponseHeader).
        Dim resp_gzip As New WebHeaderCollection()
        resp_gzip(HttpResponseHeader.ContentEncoding) = "gzip"
        resp_gzip(HttpResponseHeader.Connection) = "keep-alive"
        resp_gzip(HttpResponseHeader.TransferEncoding) = "chunked"
        assertion.is_true(resp_gzip.gzip())
        assertion.is_false(resp_gzip.deflate())
        assertion.is_true(resp_gzip.keep_alive())
        assertion.is_true(resp_gzip.chunked_transfer())

        Dim resp_deflate As New WebHeaderCollection()
        resp_deflate(HttpResponseHeader.ContentEncoding) = "deflate"
        resp_deflate(HttpResponseHeader.KeepAlive) = "true"
        assertion.is_false(resp_deflate.gzip())
        assertion.is_true(resp_deflate.deflate())
        assertion.is_true(resp_deflate.keep_alive())
        assertion.is_false(resp_deflate.chunked_transfer())

        ' Real HttpListenerRequest / HttpListenerContext headers.
        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            verify_request(listener,
                           port,
                           "POST / HTTP/1.1" & vbCrLf &
                           "Host: 127.0.0.1" & vbCrLf &
                           "Content-Encoding: gzip" & vbCrLf &
                           "Transfer-Encoding: chunked" & vbCrLf &
                           "Connection: keep-alive" & vbCrLf &
                           vbCrLf &
                           "0" & vbCrLf & vbCrLf,
                           Sub(ctx As HttpListenerContext)
                               assertion.is_true(ctx.gzip())
                               assertion.is_true(ctx.Request().gzip())
                               assertion.is_false(ctx.deflate())
                               assertion.is_false(ctx.Request().deflate())
                               assertion.is_true(ctx.Request().cast_headers().keep_alive())
                               assertion.is_true(ctx.chunked_transfer())
                               assertion.is_true(ctx.Request().chunked_transfer())
                           End Sub)

            verify_request(listener,
                           port,
                           "GET / HTTP/1.1" & vbCrLf &
                           "Host: 127.0.0.1" & vbCrLf &
                           "Content-Encoding: deflate" & vbCrLf &
                           "Connection: close" & vbCrLf & vbCrLf,
                           Sub(ctx As HttpListenerContext)
                               assertion.is_false(ctx.gzip())
                               assertion.is_true(ctx.deflate())
                               assertion.is_true(ctx.Request().deflate())
                               assertion.is_false(ctx.Request().cast_headers().keep_alive())
                               assertion.is_false(ctx.chunked_transfer())
                           End Sub)

            listener.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub copy_headers_to_handles_negative_response_content_length()
        Dim backend_port As UInt16 = rnd_port()
        Dim front_port As UInt16 = rnd_port()
        Dim backend_url As String = strcat("http://127.0.0.1:", backend_port, "/")
        Dim raw_backend As New TcpListener(IPAddress.Loopback, backend_port)
        raw_backend.Start()
        Try
            Using front As New HttpListener()
                front.Prefixes.Add(strcat("http://127.0.0.1:", front_port, "/"))
                front.Start()

                Dim verify_case As Action(Of String, String, String) =
                    Sub(ByVal raw_resp_str As String, ByVal hdr_name As String, ByVal hdr_val As String)
                        Dim backend_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                            Sub()
                                Using client As TcpClient = raw_backend.AcceptTcpClient()
                                    Dim ns As NetworkStream = client.GetStream()
                                    Dim buf(1023) As Byte
                                    ns.Read(buf, 0, buf.Length)
                                    Dim raw_resp() As Byte = Encoding.ASCII.GetBytes(raw_resp_str)
                                    ns.Write(raw_resp, 0, raw_resp.Length)
                                    ns.Flush()
                                End Using
                            End Sub)
                        Dim front_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                            Sub()
                                Dim fctx As HttpListenerContext = front.GetContext()
                                Try
                                    Dim req As HttpWebRequest = Nothing
                                    assertion.is_true(try_create_http_web_request(backend_url, req))
                                    Dim r As New ref(Of HttpWebResponse)()
                                    assertion.is_true(async_sync(req.get_response(r)))
                                    If assertion.is_not_null(+r) Then
                                        Try
                                            assertion.less((+r).ContentLength(), 0L)
                                            assertion.is_false((+r).Headers().chunked_transfer())
                                            assertion.is_true((+r).copy_headers_to(fctx))
                                            assertion.equal(fctx.Response().Headers()(hdr_name), hdr_val)
                                        Finally
                                            r.close()
                                        End Try
                                    End If
                                Finally
                                    fctx.Response().Close()
                                End Try
                            End Sub)
                        send_raw_http(front_port,
                                      "GET / HTTP/1.1" & vbCrLf &
                                      "Host: 127.0.0.1" & vbCrLf &
                                      "Connection: close" & vbCrLf & vbCrLf)
                        front_task.GetAwaiter().GetResult()
                        backend_task.GetAwaiter().GetResult()
                    End Sub

                verify_case("HTTP/1.0 200 OK" & vbCrLf &
                            "Connection: close" & vbCrLf &
                            "X-Test: close-delimited" & vbCrLf &
                            vbCrLf &
                            "close-delimited-body",
                            "X-Test",
                            "close-delimited")
                verify_case("HTTP/1.1 204 No Content" & vbCrLf &
                            "Connection: close" & vbCrLf &
                            "X-Test: no-content" & vbCrLf &
                            vbCrLf,
                            "X-Test",
                            "no-content")

                front.Stop()
            End Using
        Finally
            raw_backend.Stop()
        End Try
    End Sub

    <test>
    Private Shared Sub proxy_preserves_backend_status_code_and_body()
        Dim backend_port As UInt16 = rnd_port()
        Dim proxy_port As UInt16 = rnd_port()
        Dim backend_url As String = strcat("http://127.0.0.1:", backend_port, "/")
        Using backend As New HttpListener(),
              front As New HttpListener()
            backend.Prefixes.Add(backend_url)
            front.Prefixes.Add(strcat("http://127.0.0.1:", proxy_port, "/"))
            backend.Start()
            front.Start()

            Dim cases() As System.Tuple(Of Int32, String, String) = {
                System.Tuple.Create(CInt(HttpStatusCode.Created), "Created", "created-body"),
                System.Tuple.Create(CInt(HttpStatusCode.NotFound), "Not Found", "missing-body"),
                System.Tuple.Create(CInt(HttpStatusCode.InternalServerError), "Internal Server Error", "error-body")
            }
            For Each item As System.Tuple(Of Int32, String, String) In cases
                Dim code As Int32 = item.Item1
                Dim desc As String = item.Item2
                Dim body As String = item.Item3
                Dim backend_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Dim bctx As HttpListenerContext = backend.GetContext()
                        Try
                            Dim resp() As Byte = Encoding.UTF8.GetBytes(body)
                            bctx.Response().StatusCode() = code
                            bctx.Response().StatusDescription() = desc
                            bctx.Response().ContentLength64() = resp.Length()
                            bctx.Response().OutputStream().Write(resp, 0, resp.Length())
                        Finally
                            bctx.Response().Close()
                        End Try
                    End Sub)
                Dim front_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Dim fctx As HttpListenerContext = front.GetContext()
                        assertion.is_true(async_sync(proxy(fctx, backend_url)))
                    End Sub)
                Dim resp_text As String = send_raw_http(proxy_port,
                                                        "GET / HTTP/1.1" & vbCrLf &
                                                        "Host: 127.0.0.1" & vbCrLf &
                                                        "Connection: close" & vbCrLf & vbCrLf)
                assertion.is_true(resp_text.StartsWith(strcat("HTTP/1.1 ", code, " ", desc)), resp_text)
                assertion.is_true(resp_text.Contains(body), resp_text)
                front_task.GetAwaiter().GetResult()
                backend_task.GetAwaiter().GetResult()
            Next

            front.Stop()
            backend.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub read_response_body_and_proxy_handle_unknown_content_length()
        Dim backend_port As UInt16 = rnd_port()
        Dim proxy_port As UInt16 = rnd_port()
        Dim backend_url As String = strcat("http://127.0.0.1:", backend_port, "/")
        Dim raw_backend As New TcpListener(IPAddress.Loopback, backend_port)
        raw_backend.Start()
        Try
            Dim serve_raw As Func(Of String, Threading.Tasks.Task) =
                Function(ByVal raw_resp_str As String) As Threading.Tasks.Task
                    Return Threading.Tasks.Task.Run(
                        Sub()
                            Using c As TcpClient = raw_backend.AcceptTcpClient()
                                Dim ns As NetworkStream = c.GetStream()
                                Dim buf(1023) As Byte
                                ns.Read(buf, 0, buf.Length)
                                Dim raw_resp() As Byte = Encoding.ASCII.GetBytes(raw_resp_str)
                                ns.Write(raw_resp, 0, raw_resp.Length)
                                ns.Flush()
                            End Using
                        End Sub)
                End Function

            Dim close_resp As String = "HTTP/1.0 200 OK" & vbCrLf &
                                       "Connection: close" & vbCrLf &
                                       "X-Mode: close" & vbCrLf &
                                       vbCrLf &
                                       "close-delimited-body"
            Dim no_content_resp As String = "HTTP/1.1 204 No Content" & vbCrLf &
                                            "Connection: close" & vbCrLf &
                                            "X-Mode: empty" & vbCrLf &
                                            vbCrLf

            ' 1. Direct read_response_body on HTTP/1.0 close-delimited 200 and HTTP/1.1 204.
            Dim verify_read_body As Action(Of String, String) =
                Sub(ByVal raw_resp_str As String, ByVal expected_body As String)
                    Dim backend_task As Threading.Tasks.Task = serve_raw(raw_resp_str)
                    Dim req As HttpWebRequest = Nothing
                    assertion.is_true(try_create_http_web_request(backend_url, req))
                    Dim r As New ref(Of HttpWebResponse)()
                    assertion.is_true(async_sync(req.get_response(r)))
                    If assertion.is_not_null(+r) Then
                        Try
                            assertion.less((+r).ContentLength(), 0L)
                            assertion.is_false((+r).Headers().chunked_transfer())
                            Using ms As New MemoryStream()
                                Dim read_len As New ref(Of UInt64)(CULng(999))
                                assertion.is_true(async_sync((+r).read_response_body(ms,
                                                                                     link_status.null,
                                                                                     link_status.null,
                                                                                     read_len)))
                                assertion.equal(+read_len, CULng(expected_body.Length()))
                                assertion.equal(Encoding.ASCII.GetString(ms.ToArray()), expected_body)
                            End Using
                        Finally
                            r.close()
                        End Try
                    End If
                    backend_task.GetAwaiter().GetResult()
                End Sub

            verify_read_body(close_resp, "close-delimited-body")
            verify_read_body(no_content_resp, "")

            ' 2. End-to-end proxy on HTTP/1.0 close-delimited 200 and HTTP/1.1 204.
            Using front As New HttpListener()
                front.Prefixes.Add(strcat("http://127.0.0.1:", proxy_port, "/"))
                front.Start()

                Dim verify_proxy As Action(Of String, String, String, String) =
                    Sub(ByVal raw_resp_str As String,
                        ByVal expected_status As String,
                        ByVal expected_header As String,
                        ByVal expected_body As String)
                        Dim backend_task As Threading.Tasks.Task = serve_raw(raw_resp_str)
                        Dim front_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                            Sub()
                                Dim fctx As HttpListenerContext = front.GetContext()
                                assertion.is_true(async_sync(proxy(fctx, backend_url)))
                            End Sub)
                        Dim resp_text As String = send_raw_http(proxy_port,
                                                                "GET / HTTP/1.1" & vbCrLf &
                                                                "Host: 127.0.0.1" & vbCrLf &
                                                                "Connection: close" & vbCrLf & vbCrLf)
                        assertion.is_true(resp_text.StartsWith(expected_status), resp_text)
                        assertion.is_true(resp_text.Contains(expected_header), resp_text)
                        If Not expected_body.null_or_empty() Then
                            assertion.is_true(resp_text.Contains(expected_body), resp_text)
                        End If
                        front_task.GetAwaiter().GetResult()
                        backend_task.GetAwaiter().GetResult()
                    End Sub

                verify_proxy(close_resp, "HTTP/1.1 200 OK", "X-Mode: close", "close-delimited-body")
                verify_proxy(no_content_resp, "HTTP/1.1 204 No Content", "X-Mode: empty", "")

                front.Stop()
            End Using
        Finally
            raw_backend.Stop()
        End Try
    End Sub

    <test>
    Private Shared Sub is_www_form_urlencoded_matches_exact_media_type_and_preserves_outputs()
        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            Dim check_case As Action(Of String, Boolean, String, String) =
                Sub(ByVal content_type As String,
                    ByVal expected As Boolean,
                    ByVal expected_cs As String,
                    ByVal expected_enc_name As String)
                    Dim server_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Dim ctx As HttpListenerContext = listener.GetContext()
                            Try
                                Dim cs As String = "keep_cs"
                                Dim enc As Encoding = Encoding.ASCII
                                assertion.equal(ctx.Request().is_www_form_urlencoded(cs, enc), expected, content_type)
                                If expected Then
                                    assertion.equal(cs, expected_cs, content_type)
                                    If assertion.is_not_null(enc, content_type) Then
                                        assertion.is_true(strsame(enc.WebName(), expected_enc_name, False), content_type)
                                    End If
                                Else
                                    assertion.equal(cs, "keep_cs", content_type)
                                    assertion.reference_equal(enc, Encoding.ASCII, content_type)
                                End If
                                ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                                ctx.Response().ContentLength64() = 0
                            Finally
                                ctx.Response().Close()
                            End Try
                        End Sub)
                    send_raw_http(port,
                                  "POST / HTTP/1.1" & vbCrLf &
                                  "Host: 127.0.0.1" & vbCrLf &
                                  "Content-Type: " & content_type & vbCrLf &
                                  "Content-Length: 3" & vbCrLf &
                                  "Connection: close" & vbCrLf &
                                  vbCrLf &
                                  "a=1")
                    server_task.GetAwaiter().GetResult()
                End Sub

            check_case("application/x-www-form-urlencoded; charset=utf-8", True, "utf-8", "utf-8")
            check_case("  APPLICATION/X-WWW-FORM-URLENCODED ; charset=UTF-8", True, "UTF-8", "utf-8")
            check_case("application/x-www-form-urlencoded-custom; charset=utf-8", False, Nothing, Nothing)
            check_case("application/x-www-form-urlencoded; charset=no-such-encoding-xyz", False, Nothing, Nothing)

            listener.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub proxy_aborts_downstream_on_backend_failure()
        Dim proxy_port As UInt16 = rnd_port()
        Dim closed_port As UInt16 = rnd_port()
        Dim truncated_port As UInt16 = rnd_port()
        Dim proxy_url As String = strcat("http://127.0.0.1:", proxy_port, "/")
        Using front As New HttpListener()
            front.Prefixes.Add(proxy_url)
            front.Start()

            Dim ls As New link_status(seconds_to_milliseconds(2))
            Dim unreachable_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                Sub()
                    Dim fctx As HttpListenerContext = front.GetContext()
                    assertion.is_false(async_sync(proxy(fctx,
                                                        strcat("http://127.0.0.1:", closed_port, "/"),
                                                        ls,
                                                        ls)))
                End Sub)
            Using assertion.timelimited_operation(0, 5000)
                Using tcp As New TcpClient("127.0.0.1", proxy_port)
                    tcp.ReceiveTimeout = 2000
                    Dim ns As NetworkStream = tcp.GetStream()
                    Dim req() As Byte = Encoding.ASCII.GetBytes(
                        strcat("GET / HTTP/1.1", vbCrLf,
                               "Host: 127.0.0.1:", proxy_port, vbCrLf,
                               vbCrLf))
                    ns.Write(req, 0, req.Length)
                    Dim buf(4095) As Byte
                    Dim closed As Boolean = False
                    Try
                        While ns.Read(buf, 0, buf.Length) > 0
                        End While
                        closed = True
                    Catch ex As IO.IOException
                        Dim se As SocketException = TryCast(ex.InnerException, SocketException)
                        closed = Not se Is Nothing AndAlso se.SocketErrorCode <> SocketError.TimedOut
                    End Try
                    assertion.is_true(closed)
                End Using
            End Using
            unreachable_task.GetAwaiter().GetResult()

            Dim raw_backend As New TcpListener(IPAddress.Loopback, truncated_port)
            raw_backend.Start()
            Try
                Dim backend_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Using accepted As TcpClient = raw_backend.AcceptTcpClient()
                            Dim ns As NetworkStream = accepted.GetStream()
                            Dim buf(1023) As Byte
                            ns.Read(buf, 0, buf.Length)
                            Dim payload() As Byte = Encoding.ASCII.GetBytes(
                                "HTTP/1.1 200 OK" & vbCrLf &
                                "Content-Length: 100" & vbCrLf &
                                "Connection: close" & vbCrLf &
                                vbCrLf &
                                "hello")
                            ns.Write(payload, 0, payload.Length)
                            ns.Flush()
                        End Using
                    End Sub)
                Dim trunc_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Dim fctx As HttpListenerContext = front.GetContext()
                        assertion.is_false(async_sync(proxy(fctx,
                                                            strcat("http://127.0.0.1:", truncated_port, "/"),
                                                            ls,
                                                            ls)))
                    End Sub)
                Dim resp2 As New client.string_response()
                Using assertion.timelimited_operation(0, 5000)
                    assertion.is_false(async_sync(request_builder.[New]().
                                                      with_url(proxy_url).
                                                      request(resp2)))
                End Using
                trunc_task.GetAwaiter().GetResult()
                backend_task.GetAwaiter().GetResult()
            Finally
                raw_backend.Stop()
            End Try

            front.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub copy_headers_to_and_proxy_do_not_duplicate_range_header()
        Dim cases() As pair(Of String, String) = {
            pair.emplace_of("bytes=0-10", "bytes=0-10"),
            pair.emplace_of("bytes=0-10, 20-30", "bytes=0-10,20-30"),
            pair.emplace_of("bytes=5-", "bytes=5-"),
            pair.emplace_of("bytes=-5", "bytes=-5")
        }

        Dim direct_port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", direct_port, "/"))
            listener.Start()

            For Each tc As pair(Of String, String) In cases
                Dim server_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Dim ctx As HttpListenerContext = listener.GetContext()
                        Try
                            Dim out_req As HttpWebRequest = Nothing
                            assertion.is_true(try_create_http_web_request("http://127.0.0.1/", out_req), tc.first)
                            assertion.is_true(ctx.Request().copy_headers_to(out_req), tc.first)
                            assertion.equal(out_req.Headers()("Range"), tc.second, tc.first)
                            ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                            ctx.Response().ContentLength64() = 0
                        Finally
                            ctx.Response().Close()
                        End Try
                    End Sub)
                send_raw_http(direct_port,
                              "GET / HTTP/1.1" & vbCrLf &
                              "Host: 127.0.0.1" & vbCrLf &
                              "Range: " & tc.first & vbCrLf &
                              "Connection: close" & vbCrLf &
                              vbCrLf)
                server_task.GetAwaiter().GetResult()
            Next

            Dim overflow_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                Sub()
                    Dim ctx As HttpListenerContext = listener.GetContext()
                    Try
                        Dim out_req As HttpWebRequest = Nothing
                        assertion.is_true(try_create_http_web_request("http://127.0.0.1/", out_req))
                        assertion.is_false(ctx.Request().copy_headers_to(out_req))
                        assertion.is_null(out_req.Headers()("Range"))
                        ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                        ctx.Response().ContentLength64() = 0
                    Finally
                        ctx.Response().Close()
                    End Try
                End Sub)
            send_raw_http(direct_port,
                          "GET / HTTP/1.1" & vbCrLf &
                          "Host: 127.0.0.1" & vbCrLf &
                          "Range: bytes=0-10, 0-3000000000" & vbCrLf &
                          "Connection: close" & vbCrLf &
                          vbCrLf)
            overflow_task.GetAwaiter().GetResult()

            listener.Stop()
        End Using

        Dim front_port As UInt16 = rnd_port()
        Dim back_port As UInt16 = rnd_port()
        Dim back_url As String = strcat("http://127.0.0.1:", back_port, "/")
        Using front As New HttpListener(), back As New HttpListener()
            front.Prefixes.Add(strcat("http://127.0.0.1:", front_port, "/"))
            back.Prefixes.Add(back_url)
            front.Start()
            back.Start()

            Dim ls As New link_status(seconds_to_milliseconds(2))
            For Each tc As pair(Of String, String) In cases
                Dim received_range As String = Nothing
                Dim back_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Dim bctx As HttpListenerContext = back.GetContext()
                        Try
                            received_range = bctx.Request().Headers()("Range")
                            bctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                            bctx.Response().ContentLength64() = 0
                        Finally
                            bctx.Response().Close()
                        End Try
                    End Sub)
                Dim proxy_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Dim fctx As HttpListenerContext = front.GetContext()
                        assertion.is_true(async_sync(proxy(fctx, back_url, ls, ls)), tc.first)
                    End Sub)
                send_raw_http(front_port,
                              "GET / HTTP/1.1" & vbCrLf &
                              "Host: 127.0.0.1" & vbCrLf &
                              "Range: " & tc.first & vbCrLf &
                              "Connection: close" & vbCrLf &
                              vbCrLf)
                proxy_task.GetAwaiter().GetResult()
                back_task.GetAwaiter().GetResult()
                assertion.equal(received_range, tc.second, tc.first)
            Next

            front.Stop()
            back.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub proxy_aborts_downstream_on_invalid_target_and_sync_request_failure()
        assertion.is_false(async_sync(proxy(Nothing, "http://127.0.0.1/")))

        Dim proxy_port As UInt16 = rnd_port()
        Dim closed_port As UInt16 = rnd_port()
        Using front As New HttpListener()
            front.Prefixes.Add(strcat("http://127.0.0.1:", proxy_port, "/"))
            front.Start()

            Dim ls As New link_status(seconds_to_milliseconds(2))
            Dim assert_aborts As Action(Of String, String) =
                Sub(ByVal target_url As String, ByVal raw_request As String)
                    Dim proxy_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Dim fctx As HttpListenerContext = front.GetContext()
                            assertion.is_false(async_sync(proxy(fctx, target_url, ls, ls)))
                        End Sub)
                    Using assertion.timelimited_operation(0, 5000)
                        Using tcp As New TcpClient("127.0.0.1", proxy_port)
                            tcp.ReceiveTimeout = 2000
                            Dim ns As NetworkStream = tcp.GetStream()
                            Dim req() As Byte = Encoding.ASCII.GetBytes(raw_request)
                            ns.Write(req, 0, req.Length)
                            Dim buf(4095) As Byte
                            Dim closed As Boolean = False
                            Try
                                While ns.Read(buf, 0, buf.Length) > 0
                                End While
                                closed = True
                            Catch ex As IO.IOException
                                Dim se As SocketException = TryCast(ex.InnerException, SocketException)
                                closed = Not se Is Nothing AndAlso se.SocketErrorCode <> SocketError.TimedOut
                            End Try
                            assertion.is_true(closed)
                        End Using
                    End Using
                    proxy_task.GetAwaiter().GetResult()
                End Sub

            assert_aborts(strcat("http://127.0.0.1:", closed_port, "/"),
                          strcat("POST / HTTP/1.1", vbCrLf,
                                 "Host: 127.0.0.1:", proxy_port, vbCrLf,
                                 "Content-Length: 5", vbCrLf,
                                 vbCrLf,
                                 "hello"))
            assert_aborts("",
                          strcat("GET / HTTP/1.1", vbCrLf,
                                 "Host: 127.0.0.1:", proxy_port, vbCrLf,
                                 vbCrLf))
            assert_aborts("://not-a-url",
                          strcat("GET / HTTP/1.1", vbCrLf,
                                 "Host: 127.0.0.1:", proxy_port, vbCrLf,
                                 vbCrLf))
            assert_aborts(strcat("http://127.0.0.1:", closed_port, "/"),
                          strcat("GET / HTTP/1.1", vbCrLf,
                                 "Host: 127.0.0.1:", proxy_port, vbCrLf,
                                 "Range: bytes=0-10, 0-3000000000", vbCrLf,
                                 vbCrLf))

            front.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub proxy_external_cancel_aborts_upstream_and_downstream()
        Dim read_closed As Func(Of NetworkStream, Boolean) =
            Function(ByVal ns As NetworkStream) As Boolean
                Dim buf(4095) As Byte
                Try
                    While ns.Read(buf, 0, buf.Length) > 0
                    End While
                    Return True
                Catch ex As IO.IOException
                    Dim se As SocketException = TryCast(ex.InnerException, SocketException)
                    Return Not se Is Nothing AndAlso se.SocketErrorCode <> SocketError.TimedOut
                End Try
            End Function
        Dim read_http_headers As Action(Of NetworkStream) =
            Sub(ByVal ns As NetworkStream)
                Dim sb As New StringBuilder()
                Dim buf(255) As Byte
                While sb.ToString().IndexOf(vbCrLf & vbCrLf, StringComparison.Ordinal) < 0
                    Dim n As Int32 = ns.Read(buf, 0, buf.Length)
                    If n <= 0 Then
                        Return
                    End If
                    sb.Append(Encoding.ASCII.GetString(buf, 0, n))
                End While
            End Sub

        Dim proxy_port As UInt16 = rnd_port()
        Using front As New HttpListener()
            front.Prefixes.Add(strcat("http://127.0.0.1:", proxy_port, "/"))
            front.Start()
            Dim ls As New link_status(2500)

            ' 1. Cancel while upstream stalls before response headers.
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim upstream As New TcpListener(IPAddress.Loopback, 0)
                upstream.Start()
                Dim up_port As Int32 = DirectCast(upstream.LocalEndpoint, IPEndPoint).Port
                Using up_accepted As New Threading.ManualResetEvent(False),
                      release_up As New Threading.ManualResetEvent(False)
                    Dim up_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Using uc As TcpClient = upstream.AcceptTcpClient()
                                uc.ReceiveTimeout = 5000
                                Dim uns As NetworkStream = uc.GetStream()
                                read_http_headers(uns)
                                up_accepted.Set()
                                release_up.WaitOne(5000)
                            End Using
                        End Sub)
                    Dim proxy_ec As event_comb = Nothing
                    Using ec_started As New Threading.ManualResetEvent(False)
                        Dim accept_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                            Sub()
                                Dim fctx As HttpListenerContext = front.GetContext()
                                proxy_ec = proxy(fctx, strcat("http://127.0.0.1:", up_port, "/"), ls, ls)
                                assert_begin(proxy_ec)
                                ec_started.Set()
                            End Sub)
                        Try
                            Using assertion.timelimited_operation(0, 1500)
                                Using tcp As New TcpClient("127.0.0.1", proxy_port)
                                    tcp.ReceiveTimeout = 1500
                                    Dim ns As NetworkStream = tcp.GetStream()
                                    Dim req() As Byte = Encoding.ASCII.GetBytes(
                                        strcat("GET / HTTP/1.1", vbCrLf,
                                               "Host: 127.0.0.1:", proxy_port, vbCrLf,
                                               vbCrLf))
                                    ns.Write(req, 0, req.Length)
                                    assertion.is_true(ec_started.WaitOne(1000))
                                    assertion.is_true(up_accepted.WaitOne(1000))
                                    If use_timeout Then
                                        proxy_ec.cancellation_control.timeout(30)
                                    Else
                                        proxy_ec.cancel()
                                    End If
                                    assertion.is_true(sleep_wait_until(Function() proxy_ec.end(), 1, 1000))
                                    assertion.is_false(proxy_ec.end_result())
                                    assertion.is_true(read_closed(ns))
                                End Using
                            End Using
                            accept_task.GetAwaiter().GetResult()
                        Finally
                            release_up.Set()
                            upstream.Stop()
                            Try
                                up_task.Wait(5000)
                            Catch
                            End Try
                        End Try
                    End Using
                End Using
            Next

            ' 2. Cancel while downstream stalls mid-POST request body (chunked and fixed Content-Length).
            For Each body_header As String In New String() {"Transfer-Encoding: chunked", "Content-Length: 100"}
                Dim post_upstream As New TcpListener(IPAddress.Loopback, 0)
                post_upstream.Start()
                Dim post_up_port As Int32 = DirectCast(post_upstream.LocalEndpoint, IPEndPoint).Port
                Dim post_up_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Try
                            Using uc As TcpClient = post_upstream.AcceptTcpClient()
                                uc.ReceiveTimeout = 5000
                                read_closed(uc.GetStream())
                            End Using
                        Catch
                        End Try
                    End Sub)
                Dim post_ec As event_comb = Nothing
                Using post_started As New Threading.ManualResetEvent(False)
                    Dim post_accept_task As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                        Sub()
                            Dim fctx As HttpListenerContext = front.GetContext()
                            post_ec = proxy(fctx, strcat("http://127.0.0.1:", post_up_port, "/"), ls, ls)
                            assert_begin(post_ec)
                            post_started.Set()
                        End Sub)
                    Try
                        Using assertion.timelimited_operation(0, 1500)
                            Using tcp As New TcpClient("127.0.0.1", proxy_port)
                                tcp.ReceiveTimeout = 1500
                                Dim ns As NetworkStream = tcp.GetStream()
                                Dim req() As Byte = Encoding.ASCII.GetBytes(
                                    strcat("POST / HTTP/1.1", vbCrLf,
                                           "Host: 127.0.0.1:", proxy_port, vbCrLf,
                                           body_header, vbCrLf,
                                           vbCrLf))
                                ns.Write(req, 0, req.Length)
                                ns.Flush()
                                assertion.is_true(post_started.WaitOne(1000))
                                sleep(50)
                                post_ec.cancel()
                                assertion.is_true(sleep_wait_until(Function() post_ec.end(), 1, 1000))
                                assertion.is_false(post_ec.end_result())
                                assertion.is_true(read_closed(ns))
                            End Using
                        End Using
                        post_accept_task.GetAwaiter().GetResult()
                    Finally
                        post_upstream.Stop()
                        Try
                            post_up_task.Wait(5000)
                        Catch
                        End Try
                    End Try
                End Using
            Next

            front.Stop()
        End Using
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 3000)
    End Sub

    <test>
    Private Shared Sub header_name_maps_all_request_and_response_headers()
        Dim req_seen As New System.Collections.Generic.HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each h As HttpRequestHeader In [Enum].GetValues(GetType(HttpRequestHeader))
            Dim name As String = h.header_name()
            assertion.is_false(name.null_or_empty(), h.ToString())
            assertion.is_true(req_seen.Add(name), h.ToString())
        Next

        Dim resp_seen As New System.Collections.Generic.HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each h As HttpResponseHeader In [Enum].GetValues(GetType(HttpResponseHeader))
            Dim name As String = h.header_name()
            assertion.is_false(name.null_or_empty(), h.ToString())
            assertion.is_true(resp_seen.Add(name), h.ToString())
        Next

        assertion.equal(HttpRequestHeader.Referer.header_name(), "Referer")
        assertion.equal(HttpRequestHeader.Range.header_name(), "Range")
        assertion.equal(HttpRequestHeader.Expect.header_name(), "Expect")
        assertion.equal(HttpRequestHeader.IfModifiedSince.header_name(), "If-Modified-Since")
        assertion.equal(HttpRequestHeader.Host.header_name(), "Host")
        assertion.equal(HttpRequestHeader.Date.header_name(), "Date")
        assertion.equal(HttpRequestHeader.ContentType.header_name(), "Content-Type")
        assertion.equal(HttpRequestHeader.ContentLength.header_name(), "Content-Length")
        assertion.equal(HttpRequestHeader.UserAgent.header_name(), "User-Agent")
        assertion.equal(HttpRequestHeader.ContentEncoding.header_name(), "Content-Encoding")
        assertion.equal(HttpResponseHeader.ContentEncoding.header_name(), "Content-Encoding")
        assertion.equal(HttpRequestHeader.TransferEncoding.header_name(), "Transfer-Encoding")
        assertion.equal(HttpResponseHeader.TransferEncoding.header_name(), "Transfer-Encoding")
        assertion.equal(HttpRequestHeader.KeepAlive.header_name(), "Keep-Alive")
        assertion.equal(HttpResponseHeader.KeepAlive.header_name(), "Keep-Alive")
        assertion.equal(HttpRequestHeader.Connection.header_name(), "Connection")
        assertion.equal(HttpResponseHeader.Connection.header_name(), "Connection")

        assertion.equal(CInt(HttpRequestHeader.CacheControl), 0)
        assertion.equal(CInt(HttpResponseHeader.CacheControl), 0)
        assertion.equal(CInt(HttpRequestHeader.LastModified), 19)
        assertion.equal(CInt(HttpResponseHeader.LastModified), 19)
        For i As Int32 = 0 To 19
            assertion.equal(DirectCast(i, HttpRequestHeader).header_name(),
                            DirectCast(i, HttpResponseHeader).header_name(),
                            i)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
