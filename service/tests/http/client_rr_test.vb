
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.IO.Compression
Imports System.Net
Imports System.Runtime.CompilerServices
Imports System.Text
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

Public Class client_rr_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.equal(generate_url("abc", 80, ""), "http://abc")
        assertion.equal(generate_url("abc", 80, Nothing), "http://abc")
        assertion.equal(generate_url("abc", 81, ""), "http://abc:81")
        assertion.equal(generate_url("abc", 81, Nothing), "http://abc:81")
        assertion.equal(generate_url("abc", 80, "abc"), "http://abc/abc")
        assertion.equal(generate_url("abc", 81, "abc"), "http://abc:81/abc")
        assertion.equal(generate_url("::1", 80, ""), "http://[::1]")
        assertion.equal(generate_url("::1", 80, "abc"), "http://[::1]/abc")
        assertion.equal(generate_url("::1", 8080, ""), "http://[::1]:8080")
        assertion.equal(generate_url("::1", 8080, "/abc"), "http://[::1]:8080/abc")
        assertion.equal(generate_url("2001:db8::1", 8080, "abc"), "http://[2001:db8::1]:8080/abc")
        assertion.equal(generate_url("[::1]", 80, ""), "http://[::1]")
        assertion.equal(generate_url("[::1]", 8080, "/abc"), "http://[::1]:8080/abc")
        For Each url As String In {generate_url("::1", 80, ""),
                                   generate_url("::1", 8080, "/abc"),
                                   generate_url("2001:db8::1", 8080, "abc"),
                                   generate_url("[::1]", 8080, "/abc")}
            Dim parsed As System.Uri = Nothing
            assertion.is_true(System.Uri.TryCreate(url, UriKind.Absolute, parsed), url)
            Dim req As HttpWebRequest = Nothing
            assertion.is_true(try_create_http_web_request(url, req), url)
            assertion.is_not_null(req, url)
        Next
        Return True
    End Function
End Class

<test>
Public NotInheritable Class client_rr_behavior_test
    Private NotInheritable Class slow_read_stream
        Inherits Stream

        Private ReadOnly data() As Byte
        Private ReadOnly unblock As ManualResetEvent
        Private ReadOnly done As ManualResetEvent
        Public ReadOnly entered As New atomic_int()
        Private pos As Int32

        Public Sub New(ByVal data() As Byte, ByVal unblock As ManualResetEvent, ByVal done As ManualResetEvent)
            Me.data = data
            Me.unblock = unblock
            Me.done = done
        End Sub

        Public Overrides ReadOnly Property CanRead() As Boolean
            Get
                Return True
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property Length() As Int64
            Get
                Return data.Length()
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                Return pos
            End Get
            Set(ByVal value As Int64)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            entered.increment()
            Try
                unblock.WaitOne(CInt(seconds_to_milliseconds(5)))
                Dim n As Int32 = Math.Min(count, data.Length() - pos)
                If n > 0 Then
                    System.Array.Copy(data, pos, buffer, offset, n)
                    pos += n
                End If
                Return n
            Finally
                done.Set()
            End Try
        End Function

        Public Overrides Function Seek(ByVal offset As Int64, ByVal origin As SeekOrigin) As Int64
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Int64)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            Throw New NotSupportedException()
        End Sub
    End Class

    <test>
    Private Shared Sub write_request_body_counted_respects_receive_rate_sec()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(5))})
        Dim received_body() As Byte = Nothing
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                Dim body_ref As New ref(Of Byte())()
                Dim rec As event_comb = Nothing
                ec = New event_comb(Function() As Boolean
                                        rec = ctx.Request().read_request_body(body_ref, link_status.null)
                                        Return waitfor(rec, seconds_to_milliseconds(5)) AndAlso goto_next()
                                    End Function,
                                    Function() As Boolean
                                        received_body = +body_ref
                                        ctx.Response().StatusCode() = HttpStatusCode.OK
                                        ctx.Response().StatusDescription() = "OK"
                                        Return goto_end()
                                    End Function)
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
            Dim unblock As New ManualResetEvent(False)
            Dim done As New ManualResetEvent(False)
            Try
                Dim payload() As Byte = {10, 20, 30, 40, 50, 60, 70, 80}
#Disable Warning SYSLIB0014
                Dim slow_req As HttpWebRequest = CType(WebRequest.Create(strcat("http://localhost:", port, "/")), HttpWebRequest)
#Enable Warning SYSLIB0014
                slow_req.Method() = "POST"
                Dim slow As New slow_read_stream(payload, unblock, done)
                Try
                    assertion.is_false(async_sync(slow_req.write_request_body(slow,
                                                                              CULng(payload.Length()),
                                                                              CUInt(payload.Length()),
                                                                              uint32_0,
                                                                              max_uint32,
                                                                              True)))
                Finally
                    unblock.Set()
                    If +slow.entered > 0 Then
                        done.WaitOne(CInt(seconds_to_milliseconds(5)))
                    End If
                    slow.Dispose()
                End Try

#Disable Warning SYSLIB0014
                Dim fast_req As HttpWebRequest = CType(WebRequest.Create(strcat("http://localhost:", port, "/")), HttpWebRequest)
#Enable Warning SYSLIB0014
                fast_req.Method() = "POST"
                Dim fast As New MemoryStream(payload)
                assertion.is_true(async_sync(fast_req.write_request_body(fast,
                                                                         CULng(payload.Length()),
                                                                         CUInt(payload.Length()),
                                                                         uint32_0,
                                                                         uint32_0,
                                                                         True)))
                Dim resp As New ref(Of WebResponse)()
                If assertion.is_true(async_sync(fast_req.get_response(resp), seconds_to_milliseconds(5))) AndAlso
                   assertion.is_not_null(+resp) Then
                    resp.get().Close()
                    assertion.array_equal(received_body, payload)
                End If
            Finally
                unblock.Set()
                s.stop(CUInt(seconds_to_milliseconds(30)))
                unblock.Close()
                done.Close()
            End Try
        End If
    End Sub

    <test>
    Private Shared Sub read_from_string_validates_bounds_for_nothing()
        Dim target As New Object()
        Dim set_len_called As Boolean = False
        Dim last_len As Int64 = -1
        Dim fetch_called As Boolean = False
        Dim set_len As Action(Of Object, Int64) = Sub(o As Object, l As Int64)
                                                      set_len_called = True
                                                      last_len = l
                                                  End Sub
        Dim fetch As Func(Of Object, ref(Of Stream), event_comb) = Function(o As Object, r As ref(Of Stream)) As event_comb
                                                                       fetch_called = True
                                                                       Return event_comb.failed()
                                                                   End Function

        assertion.is_false(async_sync(read_from_string(DirectCast(Nothing, String),
                                                       CUInt(5),
                                                       CUInt(3),
                                                       Nothing,
                                                       target,
                                                       uint32_0,
                                                       set_len,
                                                       fetch)))
        assertion.is_false(set_len_called)
        assertion.is_false(fetch_called)

        assertion.is_false(async_sync(read_from_string(DirectCast(Nothing, String),
                                                       uint32_0,
                                                       CUInt(1),
                                                       Nothing,
                                                       target,
                                                       uint32_0,
                                                       set_len,
                                                       fetch)))
        assertion.is_false(set_len_called)
        assertion.is_false(fetch_called)

        assertion.is_true(async_sync(read_from_string(DirectCast(Nothing, String),
                                                      uint32_0,
                                                      uint32_0,
                                                      Nothing,
                                                      target,
                                                      uint32_0,
                                                      set_len,
                                                      fetch)))
        assertion.is_true(set_len_called)
        assertion.equal(last_len, int64_0)
        assertion.is_false(fetch_called)
    End Sub

    <test>
    Private Shared Sub read_from_bytes_validates_bounds_before_send()
        Dim target As New Object()
        Dim buf() As Byte = {1, 2, 3, 4}
        Dim set_len_called As Boolean = False
        Dim last_len As Int64 = -1
        Dim fetch_called As Boolean = False
        Dim written() As Byte = Nothing
        Dim set_len As Action(Of Object, Int64) = Sub(o As Object, l As Int64)
                                                      set_len_called = True
                                                      last_len = l
                                                  End Sub
        Dim ms As MemoryStream = Nothing
        Dim fetch As Func(Of Object, ref(Of Stream), event_comb) = Function(o As Object, r As ref(Of Stream)) As event_comb
                                                                       fetch_called = True
                                                                       ms = New MemoryStream()
                                                                       Return New event_comb(Function() As Boolean
                                                                                                 r.set(ms)
                                                                                                 Return goto_end()
                                                                                             End Function)
                                                                   End Function

        assertion.is_false(async_sync(read_from_bytes(buf, CUInt(5), uint64_0, target, uint32_0, set_len, fetch)))
        assertion.is_false(async_sync(read_from_bytes(buf, CUInt(2), CULng(3), target, uint32_0, set_len, fetch)))
        assertion.is_false(async_sync(read_from_bytes(buf, uint32_0, CULng(max_uint32) + uint64_1, target, uint32_0, set_len, fetch)))
        assertion.is_false(async_sync(read_from_bytes(DirectCast(Nothing, Byte()), uint32_0, uint64_1, target, uint32_0, set_len, fetch)))
        assertion.is_false(async_sync(read_from_bytes(DirectCast(Nothing, Byte()), CUInt(1), uint64_0, target, uint32_0, set_len, fetch)))
        assertion.is_false(set_len_called)
        assertion.is_false(fetch_called)

        assertion.is_true(async_sync(read_from_bytes(DirectCast(Nothing, Byte()), uint32_0, uint64_0, target, uint32_0, set_len, fetch)))
        assertion.is_true(set_len_called)
        assertion.equal(last_len, int64_0)
        assertion.is_false(fetch_called)

        set_len_called = False
        last_len = -1
        assertion.is_true(async_sync(read_from_bytes(buf, CUInt(1), CULng(2), target, uint32_0, set_len, fetch)))
        assertion.is_true(set_len_called)
        assertion.equal(last_len, CLng(2))
        assertion.is_true(fetch_called)
        If assertion.is_not_null(ms) Then
            written = ms.ToArray()
            assertion.array_equal(written, New Byte() {2, 3})
        End If
    End Sub

    <test>
    Private Shared Sub write_to_stream_resets_result_on_zero_content_length()
        Dim result As New ref(Of UInt64)(CULng(42))
        Using out_ms As New MemoryStream()
            assertion.is_true(async_sync(write_to_stream(New Object(),
                                                         out_ms,
                                                         CUInt(64),
                                                         uint32_0,
                                                         uint32_0,
                                                         uint64_0,
                                                         result,
                                                         Function(x As Object) As WebHeaderCollection
                                                             Return New WebHeaderCollection()
                                                         End Function,
                                                         Function(x As Object) As Stream
                                                             Return New MemoryStream()
                                                         End Function,
                                                         Function(x As Object) As Int64
                                                             Return int64_0
                                                         End Function)))
        End Using
        assertion.equal(+result, uint64_0)
    End Sub

    <test>
    Private Shared Sub write_to_stream_fixed_length_preserves_result_on_failure()
        Dim headers_fn As Func(Of Object, WebHeaderCollection) =
            Function(x As Object) As WebHeaderCollection
                Return New WebHeaderCollection()
            End Function

        ' Non-writable destination stream
        Dim result As New ref(Of UInt64)(CULng(77))
        Using src As New MemoryStream(New Byte() {1, 2, 3, 4, 5}),
              dst As New MemoryStream(New Byte(15) {}, writable:=False)
            assertion.is_false(async_sync(write_to_stream(New Object(),
                                                          dst,
                                                          CUInt(64),
                                                          uint32_0,
                                                          uint32_0,
                                                          uint64_0,
                                                          result,
                                                          headers_fn,
                                                          Function(x As Object) As Stream
                                                              Return src
                                                          End Function,
                                                          Function(x As Object) As Int64
                                                              Return 5L
                                                          End Function)))
        End Using
        assertion.equal(+result, CULng(77))

        ' Closed input stream
        result.set(CULng(88))
        Using src As New MemoryStream(New Byte() {1, 2, 3, 4, 5}),
              dst As New MemoryStream()
            src.Close()
            assertion.is_false(async_sync(write_to_stream(New Object(),
                                                          dst,
                                                          CUInt(64),
                                                          uint32_0,
                                                          uint32_0,
                                                          uint64_0,
                                                          result,
                                                          headers_fn,
                                                          Function(x As Object) As Stream
                                                              Return src
                                                          End Function,
                                                          Function(x As Object) As Int64
                                                              Return 5L
                                                          End Function),
                                          seconds_to_milliseconds(10)))
        End Using
        assertion.equal(+result, CULng(88))

        ' Successful fixed-length copy updates result accurately
        result.set(CULng(99))
        Using src As New MemoryStream(New Byte() {10, 20, 30, 40, 50}),
              dst As New MemoryStream()
            assertion.is_true(async_sync(write_to_stream(New Object(),
                                                         dst,
                                                         CUInt(64),
                                                         uint32_0,
                                                         uint32_0,
                                                         uint64_0,
                                                         result,
                                                         headers_fn,
                                                         Function(x As Object) As Stream
                                                             Return src
                                                         End Function,
                                                         Function(x As Object) As Int64
                                                             Return 5L
                                                         End Function)))
            assertion.array_equal(dst.ToArray(), New Byte() {10, 20, 30, 40, 50})
        End Using
        assertion.equal(+result, CULng(5))
    End Sub

    <test>
    Private Shared Sub parse_response_body_handles_malformed_and_valid_gzip()
        Dim h As New WebHeaderCollection()
        h.Add(HttpResponseHeader.ContentEncoding, "gzip")
        h.Add(HttpResponseHeader.ContentType, "text/plain; charset=utf-8")

        Using malformed As New MemoryStream(New Byte() {1, 2, 3, 4, 5})
            Dim decoded As String = Nothing
            assertion.is_false(parse_response_body(h, malformed, decoded))
            assertion.is_null(decoded)
        End Using

        Const expected As String = "hello gzip world"
        Using compressed As New MemoryStream()
            Using gz As New GZipStream(compressed, CompressionMode.Compress, True)
                Dim raw() As Byte = Encoding.UTF8.GetBytes(expected)
                gz.Write(raw, 0, raw.Length())
            End Using
            compressed.Position() = 0
            Dim decoded As String = Nothing
            assertion.is_true(parse_response_body(h, compressed, decoded))
            assertion.equal(decoded, expected)
        End Using
    End Sub

    <test>
    Private Shared Sub parse_response_body_handles_malformed_and_valid_deflate()
        Dim h_gz As New WebHeaderCollection()
        h_gz.Add(HttpResponseHeader.ContentEncoding, "gzip")
        assertion.is_true(h_gz.gzip())
        assertion.is_false(h_gz.deflate())

        Dim h As New WebHeaderCollection()
        h.Add(HttpResponseHeader.ContentEncoding, "deflate")
        h.Add(HttpResponseHeader.ContentType, "text/plain; charset=utf-8")
        assertion.is_false(h.gzip())
        assertion.is_true(h.deflate())

        Using malformed As New MemoryStream(New Byte() {&HFF, &HFF, &HFF, &HFF, &HFF})
            Dim decoded As String = Nothing
            assertion.is_false(parse_response_body(h, malformed, decoded))
            assertion.is_null(decoded)
        End Using

        Const expected As String = "hello deflate world"
        Using compressed As New MemoryStream()
            Using ds As New DeflateStream(compressed, CompressionMode.Compress, True)
                Dim raw() As Byte = Encoding.UTF8.GetBytes(expected)
                ds.Write(raw, 0, raw.Length())
            End Using
            compressed.Position() = 0
            Dim decoded As String = Nothing
            assertion.is_true(parse_response_body(h, compressed, decoded))
            assertion.equal(decoded, expected)
        End Using

        Dim h_meta As New WebHeaderCollection()
        h_meta.Add(HttpResponseHeader.ContentEncoding, "deflate")
        Dim expected_meta As String = "<meta charset=""utf-8"">caf" & ChrW(&HE9) & " deflate"
        Using compressed_meta As New MemoryStream()
            Using ds As New DeflateStream(compressed_meta, CompressionMode.Compress, True)
                Dim raw() As Byte = Encoding.UTF8.GetBytes(expected_meta)
                ds.Write(raw, 0, raw.Length())
            End Using
            compressed_meta.Position() = 0
            Dim enc As Encoding = Nothing
            Dim is_gzip As Boolean = False
            Dim is_deflate As Boolean = False
            If assertion.is_true(parse_response_encoding(h_meta, compressed_meta, enc, is_gzip, is_deflate)) AndAlso
               assertion.is_not_null(enc) Then
                assertion.is_true(strsame(enc.WebName(), "utf-8", False))
            End If
            assertion.is_false(is_gzip)
            assertion.is_true(is_deflate)

            compressed_meta.Position() = 0
            Dim decoded As String = Nothing
            assertion.is_true(parse_response_body(h_meta, compressed_meta, decoded))
            assertion.equal(decoded, expected_meta)
        End Using
    End Sub

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function create_ms_from_wrapper(ByVal payload As String) As MemoryStream
        Dim r As New client.memory_stream_response()
        Dim raw() As Byte = Encoding.UTF8.GetBytes(payload)
        r.ms.Write(raw, 0, raw.Length())
        r.ms.Position() = 0
        Return r.ms
    End Function

    <test>
    Private Shared Sub memory_stream_response_survives_wrapper_gc()
        Const expected As String = "memory stream survives gc"
        Using ms As MemoryStream = create_ms_from_wrapper(expected)
            GC.Collect()
            GC.WaitForPendingFinalizers()
            GC.Collect()

            assertion.is_true(ms.CanRead())
            assertion.equal(ms.Length(), CLng(Encoding.UTF8.GetByteCount(expected)))
            assertion.equal(ms.Seek(0, SeekOrigin.Begin), 0L)
            Dim buf(CInt(ms.Length()) - 1) As Byte
            assertion.equal(ms.Read(buf, 0, buf.Length()), buf.Length())
            assertion.equal(Encoding.UTF8.GetString(buf), expected)
        End Using

        Dim port As UInt16 = rnd_port()
        Dim url As String = strcat("http://127.0.0.1:", port, "/")
        Using listener As New HttpListener()
            listener.Prefixes.Add(url)
            listener.Start()
            Dim server_task As Tasks.Task = Tasks.Task.Run(
                Sub()
                    Dim ctx As HttpListenerContext = listener.GetContext()
                    Dim raw() As Byte = Encoding.UTF8.GetBytes(expected)
                    ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                    ctx.Response().ContentLength64() = raw.Length()
                    ctx.Response().OutputStream().Write(raw, 0, raw.Length())
                    ctx.Response().Close()
                End Sub)
            Dim status As New ref(Of HttpStatusCode)()
            Dim headers As New ref(Of WebHeaderCollection)()
            Dim result As New ref(Of MemoryStream)()
            assertion.is_true(async_sync(client.request(url,
                                                        osi.service.http.constants.request_method.GET,
                                                        Nothing,
                                                        Nothing,
                                                        uint64_0,
                                                        status,
                                                        headers,
                                                        result)))
            server_task.GetAwaiter().GetResult()
            listener.Stop()

            GC.Collect()
            GC.WaitForPendingFinalizers()
            GC.Collect()

            If assertion.is_not_null(+result) Then
                Using ms As MemoryStream = (+result)
                    assertion.is_true(ms.CanRead())
                    assertion.equal(ms.Length(), CLng(Encoding.UTF8.GetByteCount(expected)))
                    assertion.equal(ms.Seek(0, SeekOrigin.Begin), 0L)
                    Dim buf(CInt(ms.Length()) - 1) As Byte
                    assertion.equal(ms.Read(buf, 0, buf.Length()), buf.Length())
                    assertion.equal(Encoding.UTF8.GetString(buf), expected)
                End Using
            End If
        End Using
    End Sub

    <test>
    Private Shared Sub client_request_discards_body_for_null_memory_stream_or_stream_result()
        Dim port As UInt16 = rnd_port()
        Dim url As String = strcat("http://127.0.0.1:", port, "/")
        Dim handled As Int32 = 0
        Using listener As New HttpListener()
            listener.Prefixes.Add(url)
            listener.Start()
            Dim server_task As Tasks.Task = Tasks.Task.Run(
                Sub()
                    Dim raw() As Byte = Encoding.UTF8.GetBytes("discarded-body")
                    For i As Int32 = 0 To 2
                        Dim ctx As HttpListenerContext = listener.GetContext()
                        Try
                            Interlocked.Increment(handled)
                            ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                            ctx.Response().Headers()("X-Reply") = "ok"
                            ctx.Response().ContentLength64() = raw.Length()
                            ctx.Response().OutputStream().Write(raw, 0, raw.Length())
                        Finally
                            ctx.Response().Close()
                        End Try
                    Next
                End Sub)
            Try
                assertion.is_true(async_sync(client.request(url, DirectCast(Nothing, client.memory_stream_response))))

                Dim sr As New client.stream_response(Nothing)
                assertion.is_true(async_sync(client.request(url,
                                                            osi.service.http.constants.request_method.GET,
                                                            Nothing,
                                                            Nothing,
                                                            uint64_0,
                                                            sr)))
                assertion.equal(sr.status(), HttpStatusCode.OK)
                assertion.equal(sr.headers()("X-Reply"), "ok")

                assertion.is_true(async_sync(client.request(url,
                                                            osi.service.http.constants.request_method.GET,
                                                            Nothing,
                                                            Nothing,
                                                            uint64_0,
                                                            DirectCast(Nothing, client.stream_response))))
                server_task.GetAwaiter().GetResult()
                assertion.equal(handled, 3)
            Finally
                listener.Stop()
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub client_request_string_response_skips_buffering_for_null_and_handles_failure()
        Dim port As UInt16 = rnd_port()
        Dim url As String = strcat("http://127.0.0.1:", port, "/")
        Dim handled As Int32 = 0
        Dim payload As String = "ignored-string-body-exceeding-limit"
        Using listener As New HttpListener()
            listener.Prefixes.Add(url)
            listener.Start()
            Dim server_task As Tasks.Task = Tasks.Task.Run(
                Sub()
                    Dim raw() As Byte = Encoding.UTF8.GetBytes(payload)
                    For i As Int32 = 0 To 2
                        Dim ctx As HttpListenerContext = listener.GetContext()
                        Try
                            Interlocked.Increment(handled)
                            ctx.Response().StatusCode() = CInt(HttpStatusCode.OK)
                            ctx.Response().ContentLength64() = raw.Length()
                            ctx.Response().OutputStream().Write(raw, 0, raw.Length())
                        Finally
                            ctx.Response().Close()
                        End Try
                    Next
                End Sub)
            Try
                Dim tiny_limit As New link_status(seconds_to_milliseconds(5), max_content_length:=CULng(4))
                ' Null string_response must skip buffering the body (succeeding even under a 4-byte max_content_length).
                assertion.is_true(async_sync(client.request(url,
                                                            osi.service.http.constants.request_method.GET,
                                                            Nothing,
                                                            Nothing,
                                                            uint64_0,
                                                            DirectCast(Nothing, client.string_response),
                                                            Nothing,
                                                            tiny_limit)))

                ' Non-null string_response fails cleanly when body exceeds max_content_length.
                Dim failed_sr As New client.string_response()
                assertion.is_false(async_sync(client.request(url,
                                                             osi.service.http.constants.request_method.GET,
                                                             Nothing,
                                                             Nothing,
                                                             uint64_0,
                                                             failed_sr,
                                                             Nothing,
                                                             tiny_limit)))
                assertion.is_null(failed_sr.result())

                ' Non-null string_response succeeds and decodes body normally.
                Dim ok_sr As New client.string_response()
                assertion.is_true(async_sync(client.request(url,
                                                            osi.service.http.constants.request_method.GET,
                                                            Nothing,
                                                            Nothing,
                                                            uint64_0,
                                                            ok_sr)))
                assertion.equal(ok_sr.result(), payload)

                server_task.GetAwaiter().GetResult()
                assertion.equal(handled, 3)

                ' Immediate failure (invalid/empty URL) with non-null string_response returns False cleanly.
                Dim empty_url_sr As New client.string_response()
                assertion.is_false(async_sync(client.request("",
                                                             osi.service.http.constants.request_method.GET,
                                                             Nothing,
                                                             Nothing,
                                                             uint64_0,
                                                             empty_url_sr)))
            Finally
                listener.Stop()
            End Try
        End Using
    End Sub

    Private NotInheritable Class tracking_stream
        Inherits MemoryStream

        Public closed As Boolean

        Public Sub New(ByVal data() As Byte)
            MyBase.New(data)
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            closed = True
            MyBase.Dispose(disposing)
        End Sub
    End Class

    <test>
    Private Shared Sub read_from_stream_counted_validates_null_and_closes_on_zero_count()
        Dim target As New Object()
        Dim set_len_called As Boolean = False
        Dim last_len As Int64 = -1
        Dim fetch_called As Boolean = False
        Dim set_len As Action(Of Object, Int64) = Sub(o As Object, l As Int64)
                                                      set_len_called = True
                                                      last_len = l
                                                  End Sub
        Dim fetch As Func(Of Object, ref(Of Stream), event_comb) = Function(o As Object, r As ref(Of Stream)) As event_comb
                                                                       fetch_called = True
                                                                       Return event_comb.failed()
                                                                   End Function

        assertion.is_false(async_sync(read_from_stream(DirectCast(Nothing, Stream),
                                                       target,
                                                       uint64_0,
                                                       CUInt(64),
                                                       uint32_0,
                                                       uint32_0,
                                                       set_len,
                                                       fetch,
                                                       True)))
        assertion.is_false(async_sync(read_from_stream(DirectCast(Nothing, Stream),
                                                       target,
                                                       CULng(4),
                                                       CUInt(64),
                                                       uint32_0,
                                                       uint32_0,
                                                       set_len,
                                                       fetch,
                                                       True)))
        assertion.is_false(set_len_called)
        assertion.is_false(fetch_called)

        Dim s_close As New tracking_stream(New Byte() {1, 2, 3})
        assertion.is_true(async_sync(read_from_stream(s_close,
                                                      target,
                                                      uint64_0,
                                                      CUInt(64),
                                                      uint32_0,
                                                      uint32_0,
                                                      set_len,
                                                      fetch,
                                                      True)))
        assertion.is_true(set_len_called)
        assertion.equal(last_len, int64_0)
        assertion.is_false(fetch_called)
        assertion.is_true(s_close.closed)

        set_len_called = False
        last_len = -1
        Dim s_keep As New tracking_stream(New Byte() {1, 2, 3})
        Try
            assertion.is_true(async_sync(read_from_stream(s_keep,
                                                          target,
                                                          uint64_0,
                                                          CUInt(64),
                                                          uint32_0,
                                                          uint32_0,
                                                          set_len,
                                                          fetch,
                                                          False)))
            assertion.is_true(set_len_called)
            assertion.equal(last_len, int64_0)
            assertion.is_false(fetch_called)
            assertion.is_false(s_keep.closed)
        Finally
            s_keep.Dispose()
        End Try

        set_len_called = False
        Dim s_null_target As New tracking_stream(New Byte() {1, 2, 3})
        Try
            assertion.is_false(async_sync(read_from_stream(s_null_target,
                                                           DirectCast(Nothing, Object),
                                                           uint64_0,
                                                           CUInt(64),
                                                           uint32_0,
                                                           uint32_0,
                                                           set_len,
                                                           fetch,
                                                           True)))
            assertion.is_false(set_len_called)
            assertion.is_false(s_null_target.closed)
        Finally
            s_null_target.Dispose()
        End Try
    End Sub

    <test>
    Private Shared Sub write_to_stream_enforces_max_content_length_for_chunked_and_unknown_length()
        Dim chunked_headers As New WebHeaderCollection()
        chunked_headers.Add("Transfer-Encoding", "chunked")
        Dim plain_headers As New WebHeaderCollection()
        Dim payload_exact() As Byte = Encoding.ASCII().GetBytes("0123456789")
        Dim payload_over() As Byte = Encoding.ASCII().GetBytes("0123456789X")
        Dim modes() As tuple(Of WebHeaderCollection, Int64) = {
            tuple.emplace_of(chunked_headers, -1L),
            tuple.emplace_of(plain_headers, -1L)
        }
        Dim buff_sizes() As UInt32 = {CUInt(4), CUInt(10), CUInt(32)}

        For Each mode As tuple(Of WebHeaderCollection, Int64) In modes
            For Each buff_size As UInt32 In buff_sizes
                For Each track_result As Boolean In {True, False}
                    Using src As New MemoryStream(payload_exact), dst As New MemoryStream()
                        Dim got As ref(Of UInt64) = If(track_result, New ref(Of UInt64)(CULng(99)), Nothing)
                        assertion.is_true(async_sync(write_to_stream(src,
                                                                     dst,
                                                                     buff_size,
                                                                     uint32_0,
                                                                     uint32_0,
                                                                     CULng(payload_exact.Length()),
                                                                     got,
                                                                     Function(ByVal s As Stream) As WebHeaderCollection
                                                                         Return mode.first()
                                                                     End Function,
                                                                     Function(ByVal s As Stream) As Stream
                                                                         Return s
                                                                     End Function,
                                                                     Function(ByVal s As Stream) As Int64
                                                                         Return mode.second()
                                                                     End Function)))
                        assertion.array_equal(dst.ToArray(), payload_exact)
                        If track_result Then
                            assertion.equal(+got, CULng(payload_exact.Length()))
                        End If
                    End Using

                    Using src As New MemoryStream(payload_over), dst As New MemoryStream()
                        Dim got As ref(Of UInt64) = If(track_result, New ref(Of UInt64)(CULng(99)), Nothing)
                        assertion.is_false(async_sync(write_to_stream(src,
                                                                      dst,
                                                                      buff_size,
                                                                      uint32_0,
                                                                      uint32_0,
                                                                      CULng(payload_exact.Length()),
                                                                      got,
                                                                      Function(ByVal s As Stream) As WebHeaderCollection
                                                                          Return mode.first()
                                                                      End Function,
                                                                      Function(ByVal s As Stream) As Stream
                                                                          Return s
                                                                      End Function,
                                                                      Function(ByVal s As Stream) As Int64
                                                                          Return mode.second()
                                                                      End Function)))
                        assertion.less_or_equal(dst.Length(), CLng(payload_exact.Length()))
                        If buff_size > CUInt(payload_exact.Length()) Then
                            assertion.equal(dst.Length(), 0L)
                        End If
                        If track_result Then
                            assertion.equal(+got, CULng(dst.Length()))
                        End If
                    End Using
                Next
            Next

            For Each limit As UInt64 In {uint64_0, max_uint64}
                Using src As New MemoryStream(payload_over), dst As New MemoryStream()
                    Dim got As New ref(Of UInt64)()
                    assertion.is_true(async_sync(write_to_stream(src,
                                                                 dst,
                                                                 CUInt(4),
                                                                 uint32_0,
                                                                 uint32_0,
                                                                 limit,
                                                                 got,
                                                                 Function(ByVal s As Stream) As WebHeaderCollection
                                                                     Return mode.first()
                                                                 End Function,
                                                                 Function(ByVal s As Stream) As Stream
                                                                     Return s
                                                                 End Function,
                                                                 Function(ByVal s As Stream) As Int64
                                                                     Return mode.second()
                                                                 End Function)))
                    assertion.array_equal(dst.ToArray(), payload_over)
                    assertion.equal(+got, CULng(payload_over.Length()))
                End Using
            Next
        Next
    End Sub

    <test>
    Private Shared Sub send_and_read_from_stream_reject_count_exceeding_max_int64()
        Dim target As New Object()
        Dim set_len_called As Boolean = False
        Dim fetch_called As Boolean = False
        Dim set_len As Action(Of Object, Int64) = Sub(ByVal o As Object, ByVal l As Int64)
                                                      set_len_called = True
                                                  End Sub
        Dim fetch As Func(Of Object, ref(Of Stream), event_comb) = Function(ByVal o As Object, ByVal r As ref(Of Stream)) As event_comb
                                                                       fetch_called = True
                                                                       Return event_comb.failed()
                                                                   End Function
        Dim send_to As Func(Of Stream, UInt64, event_comb) = Function(ByVal s As Stream, ByVal l As UInt64) As event_comb
                                                                 Return event_comb.failed()
                                                             End Function
        Using ms As New MemoryStream(New Byte() {1, 2, 3})
            For Each cnt As UInt64 In {CULng(max_int64) + uint64_1, max_uint64}
                assertion.is_false(async_sync(_rr.send(target, cnt, set_len, fetch, send_to)))
                assertion.is_false(async_sync(read_from_stream(ms, target, cnt, 64UI, uint32_0, uint32_0, set_len, fetch, False)))
            Next
        End Using
        assertion.is_false(set_len_called)
        assertion.is_false(fetch_called)
    End Sub

    <test>
    Private Shared Sub string_response_preserves_metadata_and_result_when_body_parse_fails()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(5))})
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                If strsame(ctx.Request().Url().AbsolutePath(), "/ok", False) Then
                    ctx.Response().StatusCode() = HttpStatusCode.OK
                    ctx.Response().StatusDescription() = "OK"
                    ctx.Response().Headers().Add("X-Test", "good")
                    ctx.Response().ContentType() = "text/plain; charset=utf-8"
                    Dim ok_bytes() As Byte = Encoding.UTF8.GetBytes("hello-ok")
                    ec = ctx.Response().write_response(ok_bytes, uint32_0, array_size(ok_bytes), link_status.unlimited)
                Else
                    ctx.Response().StatusCode() = HttpStatusCode.Created
                    ctx.Response().StatusDescription() = "CREATED"
                    ctx.Response().Headers().Add("X-Test", "bad")
                    ctx.Response().Headers().Add(HttpResponseHeader.ContentEncoding, "gzip")
                    ctx.Response().ContentType() = "text/plain; charset=utf-8"
                    Dim bad_bytes() As Byte = {1, 2, 3, 4, 5}
                    ec = ctx.Response().write_response(bad_bytes, uint32_0, array_size(bad_bytes), link_status.unlimited)
                End If
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
            Try
                Dim resp As New client.string_response()
                assertion.is_true(async_sync(request_builder.[New]().
                                                 with_url(generate_url("localhost", port, "/ok")).
                                                 request(resp)))
                Dim orig_headers As WebHeaderCollection = resp.headers()
                Dim orig_uri As System.Uri = resp.response_uri()
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.equal(resp.headers()("X-Test"), "good")
                assertion.equal(resp.result(), "hello-ok")

                assertion.is_false(async_sync(request_builder.[New]().
                                                  with_url(generate_url("localhost", port, "/bad-gzip")).
                                                  request(resp)))
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.reference_equal(resp.headers(), orig_headers)
                assertion.equal(resp.headers()("X-Test"), "good")
                assertion.equal(resp.response_uri(), orig_uri)
                assertion.equal(resp.result(), "hello-ok")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(15)))
            End Try
        End If
    End Sub

    <test>
    Private Shared Sub stream_response_preserves_metadata_when_read_response_body_fails()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(5))})
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                If strsame(ctx.Request().Url().AbsolutePath(), "/ok", False) Then
                    ctx.Response().StatusCode() = HttpStatusCode.OK
                    ctx.Response().StatusDescription() = "OK"
                    ctx.Response().Headers().Add("X-Test", "good")
                    Dim ok_bytes() As Byte = Encoding.ASCII.GetBytes("ok")
                    ec = ctx.Response().write_response(ok_bytes, uint32_0, array_size(ok_bytes), link_status.unlimited)
                Else
                    ctx.Response().StatusCode() = HttpStatusCode.Created
                    ctx.Response().StatusDescription() = "CREATED"
                    ctx.Response().Headers().Add("X-Test", "big")
                    Dim big_bytes(63) As Byte
                    ec = ctx.Response().write_response(big_bytes, uint32_0, array_size(big_bytes), link_status.unlimited)
                End If
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
            Try
                Using ms As New MemoryStream()
                    Dim resp As New client.stream_response(ms)
                    assertion.is_true(async_sync(client.request(generate_url("localhost", port, "/ok"),
                                                                constants.request_method.GET,
                                                                Nothing,
                                                                Nothing,
                                                                uint64_0,
                                                                resp)))
                    Dim orig_headers As WebHeaderCollection = resp.headers()
                    Dim orig_uri As System.Uri = resp.response_uri()
                    assertion.equal(resp.status(), HttpStatusCode.OK)
                    assertion.equal(resp.headers()("X-Test"), "good")

                    assertion.is_false(async_sync(client.request(generate_url("localhost", port, "/too-big"),
                                                                 constants.request_method.GET,
                                                                 Nothing,
                                                                 Nothing,
                                                                 uint64_0,
                                                                 resp,
                                                                 Nothing,
                                                                 New link_status(seconds_to_milliseconds(5),
                                                                                 max_content_length:=CULng(8)))))
                    assertion.equal(resp.status(), HttpStatusCode.OK)
                    assertion.reference_equal(resp.headers(), orig_headers)
                    assertion.equal(resp.headers()("X-Test"), "good")
                    assertion.equal(resp.response_uri(), orig_uri)
                End Using
            Finally
                s.stop(CUInt(seconds_to_milliseconds(15)))
            End Try
        End If
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class rr_cancel_test
    Private NotInheritable Class blocking_rr_stream
        Inherits Stream

        Private ReadOnly can_read_flag As Boolean
        Private ReadOnly can_write_flag As Boolean
        Public ReadOnly started As New ManualResetEvent(False)
        Public ReadOnly gate As New ManualResetEvent(False)
        Public ReadOnly done As New ManualResetEvent(False)
        Public ReadOnly close_count As New atomic_int()
        Public ReadOnly dispose_count As New atomic_int()

        Public Sub New(ByVal can_read_flag As Boolean, ByVal can_write_flag As Boolean)
            Me.can_read_flag = can_read_flag
            Me.can_write_flag = can_write_flag
        End Sub

        Public Overrides ReadOnly Property CanRead() As Boolean
            Get
                Return can_read_flag
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return can_write_flag
            End Get
        End Property

        Public Overrides ReadOnly Property Length() As Int64
            Get
                Throw New NotSupportedException()
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                Throw New NotSupportedException()
            End Get
            Set(ByVal value As Int64)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            started.Set()
            gate.WaitOne(10000)
            done.Set()
            Return 0
        End Function

        Public Overrides Function Seek(ByVal offset As Int64, ByVal origin As SeekOrigin) As Int64
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Int64)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            started.Set()
            gate.WaitOne(10000)
            done.Set()
        End Sub

        Public Overrides Sub Close()
            close_count.increment()
            MyBase.Close()
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            dispose_count.increment()
            MyBase.Dispose(disposing)
        End Sub

        Public Sub release_events()
            started.Close()
            gate.Close()
            done.Close()
        End Sub
    End Class

    Private Shared Function blocking_ec(ByVal started As osi.root.event.signal_event,
                                        ByVal gate As osi.root.event.signal_event) As event_comb
        Return New event_comb(Function() As Boolean
                                  started.mark()
                                  Return waitfor(gate) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Sub cancel_or_timeout(ByVal ec As event_comb, ByVal use_timeout As Boolean)
        If use_timeout Then
            ec.cancellation_control.timeout(30)
        Else
            ec.cancel()
        End If
    End Sub

    <test>
    Private Shared Sub write_helpers_forward_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' write_to_stream (fixed and chunked).
            For Each content_len As Int64 In New Int64() {4, -1}
                Dim src As New blocking_rr_stream(True, False)
                Using dst As New MemoryStream()
                    Dim res As New ref(Of UInt64)(77UL)
                    Try
                        Dim ec As event_comb = write_to_stream(
                            New Object(),
                            dst,
                            16UI,
                            0UI,
                            0UI,
                            0UL,
                            res,
                            Function(ByVal x As Object) As WebHeaderCollection
                                Return New WebHeaderCollection()
                            End Function,
                            Function(ByVal x As Object) As Stream
                                Return src
                            End Function,
                            Function(ByVal x As Object) As Int64
                                Return content_len
                            End Function)
                        assert_begin(ec)
                        assertion.is_true(src.started.WaitOne(2000))
                        cancel_or_timeout(ec, use_timeout)
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                        assertion.is_false(ec.end_result())
                        assertion.more(+src.close_count, 0)
                        If content_len > 0 Then
                            assertion.equal(+res, 77UL)
                        End If
                    Finally
                        src.gate.Set()
                        If src.started.WaitOne(0) Then
                            assertion.is_true(src.done.WaitOne(5000))
                        End If
                        src.release_events()
                    End Try
                End Using
            Next

            ' write_to_bytes.
            Dim src_b As New blocking_rr_stream(True, False)
            Dim bytes_sentinel() As Byte = {9}
            Dim bytes_ref As New ref(Of Byte())(bytes_sentinel)
            Try
                Dim ec As event_comb = write_to_bytes(
                    New Object(),
                    bytes_ref,
                    16UI,
                    0UI,
                    0UL,
                    Function(ByVal x As Object) As WebHeaderCollection
                        Return New WebHeaderCollection()
                    End Function,
                    Function(ByVal x As Object) As Stream
                        Return src_b
                    End Function,
                    Function(ByVal x As Object) As Int64
                        Return 4
                    End Function)
                assert_begin(ec)
                assertion.is_true(src_b.started.WaitOne(2000))
                cancel_or_timeout(ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.more(+src_b.close_count, 0)
                assertion.reference_equal(+bytes_ref, bytes_sentinel)
            Finally
                src_b.gate.Set()
                If src_b.started.WaitOne(0) Then
                    assertion.is_true(src_b.done.WaitOne(5000))
                End If
                src_b.release_events()
            End Try

            ' write_to_string.
            Dim src_s As New blocking_rr_stream(True, False)
            Dim str_ref As New ref(Of String)("keep")
            Try
                Dim ec As event_comb = write_to_string(
                    New Object(),
                    str_ref,
                    Encoding.UTF8,
                    16UI,
                    0UI,
                    0UL,
                    Function(ByVal x As Object) As WebHeaderCollection
                        Return New WebHeaderCollection()
                    End Function,
                    Function(ByVal x As Object) As Stream
                        Return src_s
                    End Function,
                    Function(ByVal x As Object) As Int64
                        Return 4
                    End Function)
                assert_begin(ec)
                assertion.is_true(src_s.started.WaitOne(2000))
                cancel_or_timeout(ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.more(+src_s.close_count, 0)
                assertion.equal(+str_ref, "keep")
            Finally
                src_s.gate.Set()
                If src_s.started.WaitOne(0) Then
                    assertion.is_true(src_s.done.WaitOne(5000))
                End If
                src_s.release_events()
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub send_and_read_helpers_forward_cancel_and_close_unhanded_stream()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' read_from_string cancels fetch_stream and closes pre-populated stream once.
            Dim g_rs As New osi.root.event.signal_event()
            Dim os_rs As New blocking_rr_stream(False, True)
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim ec As event_comb = read_from_string(
                    "abcd",
                    0UI,
                    4UI,
                    Encoding.ASCII,
                    New Object(),
                    0UI,
                    Sub(ByVal x As Object, ByVal l As Int64)
                    End Sub,
                    Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                        osi.root.utils.eva(os, DirectCast(os_rs, Stream))
                        Dim fe As event_comb = blocking_ec(started, g_rs)
                        inner.set(fe)
                        Return fe
                    End Function)
                assert_begin(ec)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner).pending(), 1, 2000))
                cancel_or_timeout(ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
                assertion.is_false((+inner).end_result())
                assertion.equal(+os_rs.close_count, 2)
            Finally
                g_rs.mark()
                os_rs.release_events()
            End Try

            ' send cancelled during fetch_stream closes pre-populated os once and skips send_to.
            Dim g_s1 As New osi.root.event.signal_event()
            Dim os_s1 As New blocking_rr_stream(False, True)
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim send_to_called As Boolean = False
                Dim ec As event_comb = _rr.send(
                    New Object(),
                    4UL,
                    Sub(ByVal x As Object, ByVal l As Int64)
                    End Sub,
                    Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                        osi.root.utils.eva(os, DirectCast(os_s1, Stream))
                        Dim fe As event_comb = blocking_ec(started, g_s1)
                        inner.set(fe)
                        Return fe
                    End Function,
                    Function(ByVal s As Stream, ByVal l As UInt64) As event_comb
                        send_to_called = True
                        Return event_comb.succeeded()
                    End Function)
                assert_begin(ec)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner).pending(), 1, 2000))
                cancel_or_timeout(ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
                assertion.is_false((+inner).end_result())
                assertion.is_false(send_to_called)
                assertion.equal(+os_s1.close_count, 2)
            Finally
                g_s1.mark()
                os_s1.release_events()
            End Try

            ' send cancelled during send_to cancels inner ec without closing handed-off os directly.
            Dim g_s2 As New osi.root.event.signal_event()
            Dim os_s2 As New blocking_rr_stream(False, True)
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim ec As event_comb = _rr.send(
                    New Object(),
                    4UL,
                    Sub(ByVal x As Object, ByVal l As Int64)
                    End Sub,
                    Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                        Return sync_async(Sub()
                                              osi.root.utils.eva(os, DirectCast(os_s2, Stream))
                                          End Sub)
                    End Function,
                    Function(ByVal s As Stream, ByVal l As UInt64) As event_comb
                        Dim se As event_comb = blocking_ec(started, g_s2)
                        inner.set(se)
                        Return se
                    End Function)
                assert_begin(ec)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner).pending(), 1, 2000))
                cancel_or_timeout(ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
                assertion.is_false((+inner).end_result())
                assertion.equal(+os_s2.close_count, 0)
            Finally
                g_s2.mark()
                os_s2.release_events()
            End Try

            ' chunked read_from_stream cancelled during fetch_stream closes pre-populated os once.
            Dim g_c1 As New osi.root.event.signal_event()
            Dim os_c1 As New blocking_rr_stream(False, True)
            Using src_c1 As New MemoryStream(New Byte() {1, 2, 3})
                Try
                    Dim started As New osi.root.event.signal_event()
                    Dim inner As New ref(Of event_comb)()
                    Dim ec As event_comb = read_from_stream(
                        src_c1,
                        New Object(),
                        16UI,
                        0UI,
                        0UI,
                        Sub(ByVal x As Object)
                        End Sub,
                        Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                            osi.root.utils.eva(os, DirectCast(os_c1, Stream))
                            Dim fe As event_comb = blocking_ec(started, g_c1)
                            inner.set(fe)
                            Return fe
                        End Function,
                        Nothing,
                        False)
                    assert_begin(ec)
                    assertion.is_true(started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+inner).pending(), 1, 2000))
                    cancel_or_timeout(ec, use_timeout)
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
                    assertion.is_false((+inner).end_result())
                    assertion.equal(+os_c1.close_count, 2)
                Finally
                    g_c1.mark()
                    os_c1.release_events()
                End Try
            End Using

            ' chunked read_from_stream cancelled during copy_to cancels copy and closes both streams.
            Dim src_c2 As New blocking_rr_stream(True, False)
            Dim os_c2 As New blocking_rr_stream(False, True)
            Try
                Dim ec As event_comb = read_from_stream(
                    src_c2,
                    New Object(),
                    16UI,
                    0UI,
                    0UI,
                    Sub(ByVal x As Object)
                    End Sub,
                    Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                        Return sync_async(Sub()
                                              osi.root.utils.eva(os, DirectCast(os_c2, Stream))
                                          End Sub)
                    End Function,
                    Nothing,
                    True)
                assert_begin(ec)
                assertion.is_true(src_c2.started.WaitOne(2000))
                cancel_or_timeout(ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                assertion.is_false(ec.end_result())
                assertion.more(+src_c2.close_count, 0)
                assertion.more(+os_c2.close_count, 0)
            Finally
                src_c2.gate.Set()
                If src_c2.started.WaitOne(0) Then
                    assertion.is_true(src_c2.done.WaitOne(5000))
                End If
                src_c2.release_events()
                os_c2.release_events()
            End Try
        Next

        ' send closes stream when fetch_stream fails, send_to returns Nothing, or send_to throws.
        Dim os_fail As New blocking_rr_stream(False, True)
        Try
            assertion.is_false(async_sync(_rr.send(
                New Object(),
                4UL,
                Sub(ByVal x As Object, ByVal l As Int64)
                End Sub,
                Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                    osi.root.utils.eva(os, DirectCast(os_fail, Stream))
                    Return event_comb.failed()
                End Function,
                Function(ByVal s As Stream, ByVal l As UInt64) As event_comb
                    Return event_comb.succeeded()
                End Function)))
            assertion.equal(+os_fail.close_count, 2)
        Finally
            os_fail.release_events()
        End Try

        Dim os_null As New blocking_rr_stream(False, True)
        Try
            assertion.is_false(async_sync(_rr.send(
                New Object(),
                4UL,
                Sub(ByVal x As Object, ByVal l As Int64)
                End Sub,
                Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                    osi.root.utils.eva(os, DirectCast(os_null, Stream))
                    Return event_comb.succeeded()
                End Function,
                Function(ByVal s As Stream, ByVal l As UInt64) As event_comb
                    Return Nothing
                End Function)))
            assertion.equal(+os_null.close_count, 2)
        Finally
            os_null.release_events()
        End Try

        Dim os_throw As New blocking_rr_stream(False, True)
        Try
            assertion.is_false(async_sync(_rr.send(
                New Object(),
                4UL,
                Sub(ByVal x As Object, ByVal l As Int64)
                End Sub,
                Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                    osi.root.utils.eva(os, DirectCast(os_throw, Stream))
                    Return event_comb.succeeded()
                End Function,
                Function(ByVal s As Stream, ByVal l As UInt64) As event_comb
                    Throw New InvalidOperationException("injected_rr_send_to_error")
                End Function)))
            assertion.equal(+os_throw.close_count, 2)
        Finally
            os_throw.release_events()
        End Try

        Dim os_cfail As New blocking_rr_stream(False, True)
        Using src_cfail As New MemoryStream(New Byte() {1})
            Try
                assertion.is_false(async_sync(read_from_stream(
                    src_cfail,
                    New Object(),
                    16UI,
                    0UI,
                    0UI,
                    Sub(ByVal x As Object)
                    End Sub,
                    Function(ByVal x As Object, ByVal os As ref(Of Stream)) As event_comb
                        osi.root.utils.eva(os, DirectCast(os_cfail, Stream))
                        Return event_comb.failed()
                    End Function,
                    Nothing,
                    False)))
                assertion.equal(+os_cfail.close_count, 2)
            Finally
                os_cfail.release_events()
            End Try
        End Using

        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class rr_truncated_eof_test
    <test>
    Private Shared Sub fixed_content_length_premature_eof_fails_promptly_while_chunked_succeeds()
        Using assertion.timelimited_operation(0, 2000)
            For Each payload As Byte() In New Byte()() {New Byte() {1, 2, 3}, New Byte() {}}
                Using src As New MemoryStream(payload)
                    Using dst As New MemoryStream()
                        Dim res As New ref(Of UInt64)(99UL)
                        assertion.is_false(async_sync(write_to_stream(
                            New Object(),
                            dst,
                            16UI,
                            0UI,
                            0UI,
                            0UL,
                            res,
                            Function(ByVal x As Object) As WebHeaderCollection
                                Return New WebHeaderCollection()
                            End Function,
                            Function(ByVal x As Object) As Stream
                                Return src
                            End Function,
                            Function(ByVal x As Object) As Int64
                                Return 10
                            End Function)))
                        assertion.equal(+res, 99UL)
                    End Using
                End Using
            Next

            Using src As New MemoryStream(New Byte() {1, 2, 3})
                Using dst As New MemoryStream()
                    Dim res As New ref(Of UInt64)(99UL)
                    Dim hdrs As New WebHeaderCollection()
                    hdrs.Add("Transfer-Encoding", "chunked")
                    assertion.is_true(async_sync(write_to_stream(
                        New Object(),
                        dst,
                        16UI,
                        0UI,
                        0UI,
                        0UL,
                        res,
                        Function(ByVal x As Object) As WebHeaderCollection
                            Return hdrs
                        End Function,
                        Function(ByVal x As Object) As Stream
                            Return src
                        End Function,
                        Function(ByVal x As Object) As Int64
                            Return -1
                        End Function)))
                    assertion.equal(+res, 3UL)
                    assertion.array_equal(dst.ToArray(), New Byte() {1, 2, 3})
                End Using
            End Using
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
