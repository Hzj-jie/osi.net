
Imports System.IO
Imports System.IO.Compression
Imports System.Net
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utils
Imports osi.service.http

Public Class web_extension_test
    Inherits [case]

    Private Shared Sub write_stream(ByVal i As MemoryStream, ByVal s As String)
        assert(Not i Is Nothing)
        assert(Not s.null_or_empty())
        i.Seek(0, SeekOrigin.Begin)
        Dim b() As Byte = Nothing
        b = Encoding.UTF8().GetBytes(s)
        assert(array_size(b) > 0)
        i.Write(b, 0, array_size(b))
    End Sub

    Private Shared Sub write_gzip_stream(ByVal i As MemoryStream, ByVal s As String)
        assert(Not i Is Nothing)
        assert(Not s.null_or_empty())
        i.Seek(0, SeekOrigin.Begin)
        Dim b() As Byte = Encoding.UTF8().GetBytes(s)
        Using gs As New GZipStream(i, CompressionMode.Compress, True)
            gs.Write(b, 0, array_size(b))
        End Using
    End Sub

    Private Shared Function encoding_detection_case(
                                ByVal prepare As Action(Of WebHeaderCollection, MemoryStream, EncodingInfo),
                                ByVal gzip As Boolean) As Boolean
        assert(Not prepare Is Nothing)
        Dim h As WebHeaderCollection = Nothing
        Dim ms As MemoryStream = Nothing
        For Each enc As EncodingInfo In Encoding.GetEncodings()
            assert(strsame(enc.Name(), enc.GetEncoding().WebName(), False))
            h = New WebHeaderCollection()
            ms = New MemoryStream()
            prepare(h, ms, enc)
            Dim e As Encoding = Nothing
            Dim g As Boolean = False
            If assertion.is_true(parse_response_encoding(h, ms, e, g)) AndAlso
               assertion.is_not_null(e) Then
                assertion.is_true(strsame(e.WebName(), enc.Name(), False))
            End If
            assertion.equal(g, gzip)
        Next
        Return True
    End Function

    Private Shared Function encoding_detection_from_header_case() As Boolean
        Return encoding_detection_case(Sub(h, ms, e) h(HttpResponseHeader.ContentEncoding) = e.Name(), False) AndAlso
               encoding_detection_case(
                   Sub(h, ms, e)
                       h(HttpResponseHeader.ContentEncoding) = constants.headers.values.content_encoding.gzip
                       h(HttpResponseHeader.ContentType) = "text/html; charset=" + e.Name()
                   End Sub,
                   True)
    End Function

    Private Shared Function some_dumy_data() As String
        Dim o As New StringBuilder()
        o.Append("<DATA>")
        For i As Int32 = 0 To 512 - 1
            If rnd_bool() Then
                o.Append(root.constants.character.sbc0)
            Else
                o.Append("H")
            End If
        Next
        o.Append("</DATA>")
        Return Convert.ToString(o)
    End Function

    Private Shared Function encoding_detection_from_meta_case() As Boolean
        Return encoding_detection_case(
                    Sub(h, ms, e)
                        write_stream(
                            ms,
                            "<meta http-equiv=""Content-Type"" content=""text/html;charset=" +
                            e.Name() +
                            """ />" +
                            some_dumy_data())
                    End Sub,
                    False) AndAlso
                encoding_detection_case(
                    Sub(h, ms, e)
                        h(HttpResponseHeader.ContentEncoding) =
                            constants.headers.values.content_encoding.gzip
                        write_gzip_stream(
                            ms,
                            "<meta http-equiv=""Content-Type"" content=""text/html;charset=" +
                            e.Name() +
                            """ />" +
                            some_dumy_data())
                    End Sub,
                    True) AndAlso
                encoding_detection_case(
                    Sub(h, ms, e)
                        h(HttpResponseHeader.ContentEncoding) =
                            constants.headers.values.content_encoding.gzip
                        write_gzip_stream(
                            ms,
                            "<meta http-equiv=""Content-Type"" content=""text/html;charset=" +
                            e.Name() +
                            """>" +
                            some_dumy_data())
                    End Sub,
                    True)
    End Function

    Private Shared Function encoding_detection_from_pseduo_case() As Boolean
        Return encoding_detection_case(
                    Sub(h, ms, e)
                        write_stream(
                            ms,
                            "<?xml version=""1.0"" encoding=""" + e.Name() + """?>")
                    End Sub,
                    False) AndAlso
                encoding_detection_case(
                    Sub(h, ms, e)
                        h(HttpResponseHeader.ContentEncoding) =
                            constants.headers.values.content_encoding.gzip
                        write_gzip_stream(
                            ms,
                            "<?xml version=""1.0"" encoding=""" + e.Name() + """?>")
                    End Sub,
                    True)
    End Function

    Private Shared Function encoding_detection_greedy_quote_case() As Boolean
        Dim samples() As String = {
            "<meta http-equiv=""Content-Type"" content=""text/html; charset=utf-8"" name=""extra"">",
            "<meta charset=""utf-8"" data-x=""y"">",
            "<?xml version=""1.0"" encoding=""utf-8"" standalone=""yes""?>"
        }
        For Each sample As String In samples
            Dim h As New WebHeaderCollection()
            Dim ms As New MemoryStream()
            write_stream(ms, sample)
            Dim e As Encoding = Nothing
            Dim g As Boolean = False
            If assertion.is_true(parse_response_encoding(h, ms, e, g), sample) AndAlso
               assertion.is_not_null(e, sample) Then
                assertion.is_true(strsame(e.WebName(), "utf-8", False), sample)
            End If
            assertion.is_false(g, sample)
        Next

        Dim non_xml_h As New WebHeaderCollection()
        Dim non_xml_ms As New MemoryStream()
        write_stream(non_xml_ms, "xml version=""1.0"" encoding=""utf-8""")
        Dim non_xml_e As Encoding = Nothing
        Dim non_xml_g As Boolean = False
        assertion.is_false(parse_response_encoding(non_xml_h, non_xml_ms, non_xml_e, non_xml_g))
        Return True
    End Function

    Private Shared Function parse_response_body_gzip_case() As Boolean
        Dim payload As String = "hello gzip response body"

        Dim h1 As New WebHeaderCollection()
        h1(HttpResponseHeader.ContentEncoding) = constants.headers.values.content_encoding.gzip
        h1(HttpResponseHeader.ContentType) = "text/plain; charset=utf-8"
        Dim ms1 As New MemoryStream()
        write_gzip_stream(ms1, payload)
        Dim out1 As String = Nothing
        assertion.is_true(parse_response_body(h1, ms1, out1))
        assertion.equal(out1, payload)

        Dim h2 As New WebHeaderCollection()
        h2(HttpResponseHeader.ContentEncoding) = constants.headers.values.content_encoding.gzip
        Dim ms2 As New MemoryStream()
        write_gzip_stream(ms2, payload)
        Dim out2 As String = Nothing
        assertion.is_true(parse_response_body(h2, ms2, out2))
        assertion.equal(out2, payload)
        Return True
    End Function

    Private Shared Function parse_response_body_leading_bom_case() As Boolean
        Dim samples() As String = {
            ChrW(&HFEFF) + "hello",
            ChrW(&HFEFF) + ChrW(&HFEFF) + "abc"
        }
        For Each payload As String In samples
            Dim h1 As New WebHeaderCollection()
            h1(HttpResponseHeader.ContentType) = "text/plain; charset=utf-8"
            Dim ms1 As New MemoryStream()
            write_stream(ms1, payload)
            Dim out1 As String = Nothing
            assertion.is_true(parse_response_body(h1, ms1, out1))
            assertion.equal(out1, payload)

            Dim h2 As New WebHeaderCollection()
            h2(HttpResponseHeader.ContentEncoding) = constants.headers.values.content_encoding.gzip
            h2(HttpResponseHeader.ContentType) = "text/plain; charset=utf-8"
            Dim ms2 As New MemoryStream()
            write_gzip_stream(ms2, payload)
            Dim out2 As String = Nothing
            assertion.is_true(parse_response_body(h2, ms2, out2))
            assertion.equal(out2, payload)
        Next
        Return True
    End Function

    Private Shared Function rr_bounds_case() As Boolean
        Dim src As New MemoryStream(Encoding.UTF8().GetBytes("0123456789"))
        Dim dst As New MemoryStream()
        assertion.is_false(async_sync(write_to_stream(src,
                                                      dst,
                                                      CUInt(16),
                                                      uint32_0,
                                                      uint32_0,
                                                      CULng(5),
                                                      Nothing,
                                                      Function(x) New WebHeaderCollection(),
                                                      Function(x) x,
                                                      Function(x) x.Length())))

        Dim target As New MemoryStream()
        Dim set_len As Action(Of MemoryStream, Int64) = Sub(x, l)
                                                        End Sub
        Dim fetch_s As Func(Of MemoryStream, ref(Of Stream), event_comb) =
            Function(x, r) New event_comb(Function() As Boolean
                                              Return eva(r, DirectCast(x, Stream)) AndAlso goto_end()
                                          End Function)
        assertion.is_false(async_sync(read_from_string("abc", CUInt(4), CUInt(1), Encoding.UTF8(), target, uint32_0, set_len, fetch_s)))
        assertion.is_false(async_sync(read_from_string("abc", CUInt(2), CUInt(2), Encoding.UTF8(), target, uint32_0, set_len, fetch_s)))
        assertion.is_false(async_sync(read_from_string("abc", CUInt(1), max_uint32, Encoding.UTF8(), target, uint32_0, set_len, fetch_s)))
        Return True
    End Function

    Private Shared Function encoding_detection_case() As Boolean
        Return encoding_detection_from_header_case() AndAlso
               encoding_detection_from_meta_case() AndAlso
               encoding_detection_from_pseduo_case() AndAlso
               encoding_detection_greedy_quote_case() AndAlso
               parse_response_body_gzip_case() AndAlso
               parse_response_body_leading_bom_case() AndAlso
               rr_bounds_case()
    End Function

    Public Overrides Function run() As Boolean
        Return encoding_detection_case()
    End Function
End Class
