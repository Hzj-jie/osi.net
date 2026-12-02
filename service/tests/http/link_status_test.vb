
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.http

<test>
Public NotInheritable Class link_status_test
    <test>
    Private Shared Sub create_reads_rate_sec_parameter()
        Dim v As New var("--buff-size=1024 --rate-sec=4096 --max-content-length=8192")
        Dim ls As link_status = link_status.create_server_link_status(v)
        assertion.is_not_null(ls)
        assertion.equal(ls.buff_size, CUInt(1024))
        assertion.equal(ls.rate_sec, CUInt(4096))
        assertion.equal(ls.max_content_length, CULng(8192))
    End Sub

    <test>
    Private Shared Sub unlimited_has_zero_limits_and_allows_large_payload()
        assertion.equal(link_status.unlimited.timeout_ms, CLng(npos))
        assertion.equal(link_status.unlimited.buff_size, constants.default_value.buff_size)
        assertion.equal(link_status.unlimited.rate_sec, uint32_0)
        assertion.equal(link_status.unlimited.max_content_length, uint64_0)
        assertion.reference_equal(link_status.null.this_or_unlimited(), link_status.unlimited)

        Dim ls As link_status = link_status.null.this_or_unlimited()
        Dim payload(CInt(constants.default_value.max_content_length) + 1024 - 1) As Byte
        payload(0) = &H5A
        payload(payload.Length() - 1) = &HA5
        Using ms As New MemoryStream(payload, False)
            Dim headers As New WebHeaderCollection()
            Dim out_bytes As New ref(Of Byte())()
            assertion.is_true(async_sync(write_to_bytes(ms,
                                                        out_bytes,
                                                        ls.buff_size,
                                                        ls.rate_sec,
                                                        ls.max_content_length,
                                                        Function(ByVal s As MemoryStream) As WebHeaderCollection
                                                            Return headers
                                                        End Function,
                                                        Function(ByVal s As MemoryStream) As Stream
                                                            Return s
                                                        End Function,
                                                        Function(ByVal s As MemoryStream) As Int64
                                                            Return s.Length()
                                                        End Function)))
            assertion.is_not_null(+out_bytes)
            assertion.equal((+out_bytes).Length(), payload.Length())
            assertion.equal((+out_bytes)(0), CByte(&H5A))
            assertion.equal((+out_bytes)((+out_bytes).Length() - 1), CByte(&HA5))
        End Using
    End Sub

    <test>
    Private Shared Sub create_server_link_status_uses_response_timeout_and_serves_requests()
        assertion.equal(link_status.create_server_link_status(New var("")).timeout_ms,
                        constants.default_value.response_timeout_ms)
        assertion.equal(link_status.create_server_link_status(New var("--response-timeout-ms=5000")).timeout_ms,
                        5000L)
        assertion.equal(link_status.create_response_link_status(New var("")).timeout_ms,
                        constants.default_value.response_timeout_ms)
        assertion.equal(link_status.create_request_link_status(New var("")).timeout_ms,
                        constants.default_value.connect_timeout_ms)

        Dim port As UInt16 = rnd_port()
        Dim s As server = Nothing
        If assertion.is_true(server.create(New var(strcat("--ports=", port)), s)) AndAlso
           assertion.is_not_null(s) Then
            AddHandler s.context_received,
                Sub(ByVal ctx As server.context)
                    assert_begin(New event_comb(Function() As Boolean
                                                    Return waitfor(50) AndAlso goto_next()
                                                End Function,
                                                Function() As Boolean
                                                    ctx.set_status(HttpStatusCode.OK, "OK")
                                                    Return waitfor(ctx.respond("ok")) AndAlso goto_next()
                                                End Function,
                                                Function() As Boolean
                                                    ctx.finish()
                                                    Return goto_end()
                                                End Function))
                End Sub
            Try
                Dim resp As New client.string_response()
                assertion.is_true(async_sync(request_builder.[New]().
                                                 with_url(strcat("http://localhost:", port, "/ping")).
                                                 request(resp)))
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.equal(resp.result(), "ok")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
