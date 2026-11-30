
Option Explicit On
Option Infer Off
Option Strict On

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

    Private Sub New()
    End Sub
End Class
