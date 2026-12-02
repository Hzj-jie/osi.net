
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

    Private Sub New()
    End Sub
End Class
