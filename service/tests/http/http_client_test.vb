
Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.root.formation
Imports osi.service.http
Imports osi.service.http.constants

Public Class http_client_test
    Inherits [case]

    Private Shared ReadOnly headers(,) As String = {{"header1", "value1.0"},
                                                    {"header1", "value1.1"},
                                                    {"header2", "value2"},
                                                    {"header3", Nothing},
                                                    {"header3", "value3"},
                                                    {"header4", "value4"}}

    Private Shared Sub assert_result_size(ByVal headers(,) As String, ByVal m As map(Of String, vector(Of String)))
        assert(Not m Is Nothing)
        Dim c As UInt32 = 0
        Dim it As map(Of String, vector(Of String)).iterator = m.begin()
        While it <> m.end()
            c += (+it).second.size()
            it += 1
        End While
        assertion.equal(c, array_size(headers))
    End Sub

    Private Shared Sub assert_coverage(ByVal headers(,) As String, ByVal m As map(Of String, vector(Of String)))
        assert(Not m Is Nothing)
        For i As Int32 = 0 To array_size(headers) - 1
            Dim it As map(Of String, vector(Of String)).iterator = m.find(headers(i, 0))
            assertion.is_true(it <> m.end())
            assertion.is_false((+it).first.null_or_empty())
            assertion.is_false((+it).second.empty())
            assertion.is_true((+((+it).second)).has(headers(i, 1)))
        Next
    End Sub

    Private Shared Function run_case(ByVal headers(,) As String) As Boolean
        Dim m As map(Of String, vector(Of String)) = Nothing
        assertion.is_true(headers.to_http_headers(m))
        assert_result_size(headers, m)
        assert_coverage(headers, m)
        Return True
    End Function

    Private Shared Function static_case() As Boolean
        Return run_case(headers)
    End Function

    Private Shared Function random_key() As String
        Return rnd_en_chars(rnd_int(1, 10))
    End Function

    Private Shared Function random_value() As String
        Return rnd_en_chars(rnd_int(0, 10))
    End Function

    Private Shared Function random_headers() As String(,)
        Dim r(,) As String = Nothing
        ReDim r(rnd_int(5, 20), 1)
        For i As Int32 = 0 To array_size(r) - 1
            r(i, 0) = random_key()
            r(i, 1) = random_value()
        Next
        Return r
    End Function

    Private Shared Function random_case() As Boolean
        For i As Int32 = 0 To 1024 * 32 - 1
            If Not run_case(random_headers()) Then
                Return False
            End If
        Next
        Return True
    End Function

    Private Shared Function failure_case() As Boolean
        Dim r(,) As String = Nothing
        Dim m As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(r.to_http_headers(m))
        ReDim r(10, 2)
        assertion.is_false(r.to_http_headers(m))
        ReDim r(10, 1)
        assertion.is_false(r.to_http_headers(m))
        For i As Int32 = 0 To array_size(r) - 1
            r(i, 0) = ""
        Next
        assertion.is_false(r.to_http_headers(m))
        For i As Int32 = 0 To array_size(r) - 1
            r(i, 0) = random_key()
        Next
        r(rnd_int(0, array_size(r) - 1), 0) = ""
        assertion.is_false(r.to_http_headers(m))
        assertion.is_null(m)

        Dim bad_empty(,) As String = {{"valid", "1"}, {"", "2"}}
        Dim bad_null(,) As String = {{"valid", "1"}, {Nothing, "2"}}
        Dim null_out As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(bad_empty.to_http_headers(null_out))
        assertion.is_null(null_out)
        assertion.is_false(bad_null.to_http_headers(null_out))
        assertion.is_null(null_out)

        Dim sentinel As New map(Of String, vector(Of String))()
        sentinel("keep").push_back("orig")
        Dim existing As map(Of String, vector(Of String)) = sentinel
        assertion.is_false(bad_empty.to_http_headers(existing))
        assertion.reference_equal(existing, sentinel)
        assertion.equal(existing.size(), uint32_1)
        assertion.equal(existing("keep"), vector.of("orig"))
        assertion.is_false(bad_null.to_http_headers(existing))
        assertion.reference_equal(existing, sentinel)
        assertion.equal(existing.size(), uint32_1)
        assertion.equal(existing("keep"), vector.of("orig"))
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return static_case() AndAlso
               random_case() AndAlso
               failure_case()
    End Function
End Class

<test>
Public NotInheritable Class http_client_cancel_test
    Private NotInheritable Class notifying_memory_stream
        Inherits MemoryStream

        Private ReadOnly wrote As ManualResetEvent

        Public Sub New(ByVal wrote As ManualResetEvent)
            Me.wrote = wrote
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            MyBase.Write(buffer, offset, count)
            If count > 0 Then
                wrote.Set()
            End If
        End Sub
    End Class

    Private Shared Function wait_peer_close(ByVal ns As NetworkStream) As Boolean
        Dim buf(255) As Byte
        Try
            While ns.Read(buf, 0, buf.Length) > 0
            End While
            Return True
        Catch ex As IOException
            Dim se As SocketException = TryCast(ex.InnerException, SocketException)
            Return Not se Is Nothing AndAlso se.SocketErrorCode <> SocketError.TimedOut
        End Try
    End Function

    Private Shared Sub read_headers(ByVal ns As NetworkStream)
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

    Private Shared Sub verify_stalled_headers_cancel(ByVal start_ec As Func(Of String, link_status, event_comb),
                                                     ByVal use_timeout As Boolean)
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        listener.Start()
        Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
        Using accepted As New ManualResetEvent(False),
              release_server As New ManualResetEvent(False)
            Dim server_task As Tasks.Task = Tasks.Task.Run(
                Sub()
                    Using c As TcpClient = listener.AcceptTcpClient()
                        c.ReceiveTimeout = 5000
                        Dim ns As NetworkStream = c.GetStream()
                        read_headers(ns)
                        accepted.Set()
                        release_server.WaitOne(5000)
                        Try
                            Dim late_resp() As Byte = Encoding.ASCII.GetBytes(
                                strcat("HTTP/1.1 200 OK", vbCrLf,
                                       "Content-Length: 2", vbCrLf,
                                       vbCrLf,
                                       "ok"))
                            ns.Write(late_resp, 0, late_resp.Length)
                            ns.Flush()
                        Catch
                        End Try
                    End Using
                End Sub)
            Try
                Dim ls As New link_status(2500)
                Dim ec As event_comb = start_ec(strcat("http://127.0.0.1:", port, "/"), ls)
                Using assertion.timelimited_operation(0, 1500)
                    assert_begin(ec)
                    assertion.is_true(accepted.WaitOne(1000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 1000))
                    assertion.is_false(ec.end_result())
                End Using
                release_server.Set()
                assertion.is_true(server_task.Wait(5000))
                sleep(20)
            Finally
                release_server.Set()
                listener.Stop()
                Try
                    server_task.Wait(5000)
                Catch
                End Try
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub cancel_and_timeout_abort_stalled_response_stream_and_spider()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim resp_ref As New ref(Of HttpWebResponse)()
            verify_stalled_headers_cancel(
                Function(ByVal url As String, ByVal ls As link_status) As event_comb
                    Return client.request(url, request_method.GET, Nothing, Nothing, 0UL, resp_ref, ls, ls)
                End Function,
                use_timeout)
            assertion.is_true(resp_ref.empty())

            Dim stream_dst As New MemoryStream()
            Dim stream_resp As New client.stream_response(stream_dst)
            verify_stalled_headers_cancel(
                Function(ByVal url As String, ByVal ls As link_status) As event_comb
                    Return client.request(url,
                                          request_method.GET,
                                          Nothing,
                                          Nothing,
                                          0UL,
                                          stream_resp,
                                          ls,
                                          ls)
                End Function,
                use_timeout)
            assertion.equal(stream_dst.Length(), 0L)
            assertion.is_null(stream_resp.headers())

            Dim spider_nc As New client.response()
            verify_stalled_headers_cancel(
                Function(ByVal url As String, ByVal ls As link_status) As event_comb
                    Return client.spider(url,
                                         request_method.GET,
                                         Nothing,
                                         Nothing,
                                         0UL,
                                         spider_nc,
                                         ls,
                                         ls,
                                         consume_data:=False)
                End Function,
                use_timeout)
            assertion.is_null(spider_nc.headers())

            Dim spider_c As New client.response()
            verify_stalled_headers_cancel(
                Function(ByVal url As String, ByVal ls As link_status) As event_comb
                    Return client.spider(url,
                                         request_method.GET,
                                         Nothing,
                                         Nothing,
                                         0UL,
                                         spider_c,
                                         ls,
                                         ls,
                                         consume_data:=True)
                End Function,
                use_timeout)
            assertion.is_null(spider_c.headers())
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 3000)
    End Sub

    <test>
    Private Shared Sub cancel_closes_response_while_reading_stalled_body()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        listener.Start()
        Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
        Using body_started As New ManualResetEvent(False)
            Dim server_task As Tasks.Task(Of Boolean) = Tasks.Task.Run(
                Function() As Boolean
                    Using c As TcpClient = listener.AcceptTcpClient()
                        c.ReceiveTimeout = 5000
                        Dim ns As NetworkStream = c.GetStream()
                        read_headers(ns)
                        Dim partial_resp() As Byte = Encoding.ASCII.GetBytes(
                            strcat("HTTP/1.1 200 OK", vbCrLf,
                                   "Content-Length: 100", vbCrLf,
                                   vbCrLf,
                                   "hello"))
                        ns.Write(partial_resp, 0, partial_resp.Length)
                        ns.Flush()
                        Return wait_peer_close(ns)
                    End Using
                End Function)
            Try
                Dim ls As New link_status(2500)
                Dim dst As New notifying_memory_stream(body_started)
                Dim ec As event_comb = client.request(strcat("http://127.0.0.1:", port, "/"),
                                                      request_method.GET,
                                                      Nothing,
                                                      Nothing,
                                                      0UL,
                                                      New client.stream_response(dst),
                                                      ls,
                                                      ls)
                Using assertion.timelimited_operation(0, 5000)
                    assert_begin(ec)
                    assertion.is_true(body_started.WaitOne(5000))
                    ec.cancel()
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(server_task.GetAwaiter().GetResult())
                End Using
            Finally
                listener.Stop()
                Try
                    server_task.Wait(5000)
                Catch
                End Try
            End Try
        End Using
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 3000)
    End Sub

    <test>
    Private Shared Sub cancel_and_timeout_abort_memory_stream_and_string_responses()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim ms_resp As New client.memory_stream_response()
            Try
                verify_stalled_headers_cancel(
                    Function(ByVal url As String, ByVal ls As link_status) As event_comb
                        Return client.request(url,
                                              request_method.GET,
                                              Nothing,
                                              Nothing,
                                              0UL,
                                              ms_resp,
                                              ls,
                                              ls)
                    End Function,
                    use_timeout)
                assertion.equal(ms_resp.ms.Length(), 0L)
                assertion.is_null(ms_resp.headers())
            Finally
                ms_resp.close()
            End Try

            Dim sentinel_headers As New WebHeaderCollection()
            Dim sentinel_ms As New MemoryStream()
            Try
                Dim status_ref As New ref(Of HttpStatusCode)(HttpStatusCode.Accepted)
                Dim headers_ref As New ref(Of WebHeaderCollection)(sentinel_headers)
                Dim ms_ref As New ref(Of MemoryStream)(sentinel_ms)
                verify_stalled_headers_cancel(
                    Function(ByVal url As String, ByVal ls As link_status) As event_comb
                        Return client.request(url,
                                              request_method.GET,
                                              Nothing,
                                              Nothing,
                                              0UL,
                                              status_ref,
                                              headers_ref,
                                              ms_ref,
                                              ls,
                                              ls)
                    End Function,
                    use_timeout)
                assertion.equal(+status_ref, HttpStatusCode.Accepted)
                assertion.reference_equal(+headers_ref, sentinel_headers)
                assertion.reference_equal(+ms_ref, sentinel_ms)

                verify_stalled_headers_cancel(
                    Function(ByVal url As String, ByVal ls As link_status) As event_comb
                        Return client.request(url,
                                              request_method.GET,
                                              Nothing,
                                              Nothing,
                                              0UL,
                                              status_ref,
                                              headers_ref,
                                              DirectCast(Nothing, ref(Of MemoryStream)),
                                              ls,
                                              ls)
                    End Function,
                    use_timeout)
                assertion.equal(+status_ref, HttpStatusCode.Accepted)
                assertion.reference_equal(+headers_ref, sentinel_headers)
            Finally
                sentinel_ms.Dispose()
            End Try

            Dim str_resp As New client.string_response()
            verify_stalled_headers_cancel(
                Function(ByVal url As String, ByVal ls As link_status) As event_comb
                    Return client.request(url,
                                          request_method.GET,
                                          Nothing,
                                          Nothing,
                                          0UL,
                                          str_resp,
                                          ls,
                                          ls)
                End Function,
                use_timeout)
            assertion.is_null(str_resp.result())
            assertion.is_null(str_resp.headers())
        Next

        For Each test_string As Boolean In New Boolean() {False, True}
            Dim listener As New TcpListener(IPAddress.Loopback, 0)
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            Using partial_sent As New ManualResetEvent(False)
                Dim server_task As Tasks.Task(Of Boolean) = Tasks.Task.Run(
                    Function() As Boolean
                        Using c As TcpClient = listener.AcceptTcpClient()
                            c.ReceiveTimeout = 5000
                            Dim ns As NetworkStream = c.GetStream()
                            read_headers(ns)
                            Dim partial_resp() As Byte = Encoding.ASCII.GetBytes(
                                strcat("HTTP/1.1 200 OK", vbCrLf,
                                       "Content-Length: 100", vbCrLf,
                                       vbCrLf,
                                       "hello"))
                            ns.Write(partial_resp, 0, partial_resp.Length)
                            ns.Flush()
                            partial_sent.Set()
                            Return wait_peer_close(ns)
                        End Using
                    End Function)
                Dim sentinel_ms As New MemoryStream()
                Try
                    Dim ls As New link_status(2500)
                    Dim url As String = strcat("http://127.0.0.1:", port, "/")
                    Dim status_ref As New ref(Of HttpStatusCode)(HttpStatusCode.Created)
                    Dim ms_ref As New ref(Of MemoryStream)(sentinel_ms)
                    Dim str_resp As New client.string_response()
                    Dim ec As event_comb =
                        If(test_string,
                           client.request(url, request_method.GET, Nothing, Nothing, 0UL, str_resp, ls, ls),
                           client.request(url, request_method.GET, Nothing, Nothing, 0UL, status_ref, Nothing, ms_ref, ls, ls))
                    Using assertion.timelimited_operation(0, 5000)
                        assert_begin(ec)
                        assertion.is_true(partial_sent.WaitOne(5000))
                        sleep(30)
                        ec.cancel()
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                        assertion.is_false(ec.end_result())
                        assertion.is_true(server_task.GetAwaiter().GetResult())
                    End Using
                    If test_string Then
                        assertion.is_null(str_resp.result())
                    Else
                        assertion.equal(+status_ref, HttpStatusCode.Created)
                        assertion.reference_equal(+ms_ref, sentinel_ms)
                    End If
                Finally
                    sentinel_ms.Dispose()
                    listener.Stop()
                    Try
                        server_task.Wait(5000)
                    Catch
                    End Try
                End Try
            End Using
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 3000)
    End Sub

    <test>
    Private Shared Sub null_response_ref_closes_connection_and_late_cancel_preserves_transferred_response()
        ' Passing response = Nothing must succeed and promptly close the unread HttpWebResponse / socket.
        Dim listener1 As New TcpListener(IPAddress.Loopback, 0)
        listener1.Start()
        Dim port1 As Int32 = DirectCast(listener1.LocalEndpoint, IPEndPoint).Port
        Dim server_task1 As Tasks.Task(Of Boolean) = Tasks.Task.Run(
            Function() As Boolean
                Using c As TcpClient = listener1.AcceptTcpClient()
                    c.ReceiveTimeout = 5000
                    Dim ns As NetworkStream = c.GetStream()
                    read_headers(ns)
                    Dim partial_resp() As Byte = Encoding.ASCII.GetBytes(
                        strcat("HTTP/1.1 200 OK", vbCrLf,
                               "Content-Length: 100", vbCrLf,
                               vbCrLf,
                               "hello"))
                    ns.Write(partial_resp, 0, partial_resp.Length)
                    ns.Flush()
                    Return wait_peer_close(ns)
                End Using
            End Function)
        Try
            Dim ls As New link_status(2500)
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(client.request(strcat("http://127.0.0.1:", port1, "/"),
                                                            request_method.GET,
                                                            Nothing,
                                                            Nothing,
                                                            0UL,
                                                            DirectCast(Nothing, ref(Of HttpWebResponse)),
                                                            ls,
                                                            ls)))
                assertion.is_true(server_task1.GetAwaiter().GetResult())
            End Using
        Finally
            listener1.Stop()
            Try
                server_task1.Wait(5000)
            Catch
            End Try
        End Try

        ' Non-null response ref receives an open HttpWebResponse that survives a late cancel() after completion.
        Dim listener2 As New TcpListener(IPAddress.Loopback, 0)
        listener2.Start()
        Dim port2 As Int32 = DirectCast(listener2.LocalEndpoint, IPEndPoint).Port
        Dim server_task2 As Tasks.Task = Tasks.Task.Run(
            Sub()
                Using c As TcpClient = listener2.AcceptTcpClient()
                    c.ReceiveTimeout = 5000
                    Dim ns As NetworkStream = c.GetStream()
                    read_headers(ns)
                    Dim full_resp() As Byte = Encoding.ASCII.GetBytes(
                        strcat("HTTP/1.1 200 OK", vbCrLf,
                               "Content-Length: 5", vbCrLf,
                               "Connection: close", vbCrLf,
                               vbCrLf,
                               "world"))
                    ns.Write(full_resp, 0, full_resp.Length)
                    ns.Flush()
                End Using
            End Sub)
        Dim resp_ref As New ref(Of HttpWebResponse)()
        Try
            Dim ls As New link_status(2500)
            Dim ec As event_comb = client.request(strcat("http://127.0.0.1:", port2, "/"),
                                                  request_method.GET,
                                                  Nothing,
                                                  Nothing,
                                                  0UL,
                                                  resp_ref,
                                                  ls,
                                                  ls)
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(ec))
                ec.cancel()
                If assertion.is_not_null(+resp_ref) Then
                    assertion.equal((+resp_ref).StatusCode, HttpStatusCode.OK)
                    Using sr As New StreamReader((+resp_ref).GetResponseStream(), Encoding.ASCII)
                        assertion.equal(sr.ReadToEnd(), "world")
                    End Using
                End If
            End Using
        Finally
            If Not (+resp_ref) Is Nothing Then
                resp_ref.get().Close()
            End If
            listener2.Stop()
            Try
                server_task2.Wait(5000)
            Catch
            End Try
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 3000)
    End Sub

    Private Sub New()
    End Sub
End Class
