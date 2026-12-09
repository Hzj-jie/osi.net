
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Globalization
Imports System.Net
Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.formation

Public Module _headers_extension
    Private ReadOnly request_header_names() As String
    Private ReadOnly response_header_names() As String

    Private Function build_header_names(Of T)(ByVal [set] As Action(Of WebHeaderCollection, T)) As String()
        Dim vs() As T = DirectCast([Enum].GetValues(GetType(T)), T())
        assert(Not isemptyarray(vs))
        Dim r(vs.Length() - 1) As String
        For i As Int32 = 0 To vs.Length() - 1
            assert(Convert.ToInt32(vs(i)) = i)
            Dim w As New WebHeaderCollection()
            [set](w, vs(i))
            assert(w.Count() = 1)
            r(i) = w.GetKey(0)
            assert(Not r(i).null_or_empty())
        Next
        Return r
    End Function

    Sub New()
        request_header_names = build_header_names(Of HttpRequestHeader)(
            Sub(ByVal w As WebHeaderCollection, ByVal h As HttpRequestHeader)
                w(h) = ""
            End Sub)
        response_header_names = build_header_names(Of HttpResponseHeader)(
            Sub(ByVal w As WebHeaderCollection, ByVal h As HttpResponseHeader)
                w(h) = ""
            End Sub)
    End Sub

    Private Function header_name(ByVal names() As String, ByVal idx As Int32) As String
        assert(idx >= 0 AndAlso idx < names.Length())
        Dim r As String = names(idx)
        assert(Not r.null_or_empty())
        Return r
    End Function

    <Extension()> Public Function header_name(ByVal i As HttpRequestHeader) As String
        Return header_name(request_header_names, CInt(i))
    End Function

    <Extension()> Public Function header_name(ByVal i As HttpResponseHeader) As String
        Return header_name(response_header_names, CInt(i))
    End Function

    <Extension()> Public Function cast_headers(ByVal i As HttpListenerRequest) As WebHeaderCollection
        If i Is Nothing Then
            Return Nothing
        End If
        Return direct_cast(Of WebHeaderCollection)(i.Headers())
    End Function

    <Extension()> Public Function [get](ByVal i As WebHeaderCollection,
                                        ByVal reqh As HttpRequestHeader,
                                        ByVal resh As HttpResponseHeader) As String
        If i Is Nothing Then
            Return Nothing
        End If

        If i.response_header() Then
            Return i(resh)
        End If

        If i.request_header() Then
            Return i(reqh)
        End If

        Return Nothing
    End Function

    <Extension()> Public Function gzip(ByVal i As WebHeaderCollection) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return strsame(i(HttpResponseHeader.ContentEncoding.header_name()),
                       constants.headers.values.content_encoding.gzip,
                       False)
    End Function

    <Extension()> Public Function gzip(ByVal i As HttpListenerContext) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return gzip(i.Request())
    End Function

    <Extension()> Public Function gzip(ByVal i As HttpListenerRequest) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return gzip(i.cast_headers())
    End Function

    <Extension()> Public Function deflate(ByVal i As WebHeaderCollection) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return strsame(i(HttpResponseHeader.ContentEncoding.header_name()),
                       constants.headers.values.content_encoding.deflate,
                       False)
    End Function

    <Extension()> Public Function deflate(ByVal i As HttpListenerContext) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return deflate(i.Request())
    End Function

    <Extension()> Public Function deflate(ByVal i As HttpListenerRequest) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return deflate(i.cast_headers())
    End Function

    <Extension()> Public Function keep_alive(ByVal i As WebHeaderCollection) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return strsame(i(HttpResponseHeader.KeepAlive.header_name()), constants.headers.values.keep_alive.true, False) OrElse
               strsame(i(HttpResponseHeader.Connection.header_name()), constants.headers.values.connection.keep_alive, False)
    End Function

    <Extension()> Public Function if_modified_since(ByVal i As HttpListenerContext) As Date
        If i Is Nothing Then
            Return Nothing
        End If
        Return if_modified_since(i.Request())
    End Function

    <Extension()> Public Function if_modified_since(ByVal i As HttpListenerRequest) As Date
        If i Is Nothing Then
            Return Nothing
        End If
        Return if_modified_since(i.cast_headers())
    End Function

    <Extension()> Public Function if_modified_since(ByVal i As WebHeaderCollection) As Date
        If i Is Nothing Then
            Return Nothing
        End If
        Return if_modified_since(i(HttpRequestHeader.IfModifiedSince.header_name()))
    End Function

    <Extension()> Public Function if_modified_since(ByVal i As String) As Date
        Dim o As Date = Nothing
        If Date.TryParse(i, o) Then
            Return o
        End If
        Return Nothing
    End Function

    <Extension()> Public Function chunked_transfer(ByVal i As HttpListenerContext) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return chunked_transfer(i.Request())
    End Function

    <Extension()> Public Function chunked_transfer(ByVal i As HttpListenerRequest) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return chunked_transfer(i.cast_headers())
    End Function

    <Extension()> Public Function chunked_transfer(ByVal i As WebHeaderCollection) As Boolean
        If i Is Nothing Then
            Return False
        End If
        Return chunked_transfer(i(HttpResponseHeader.TransferEncoding.header_name()))
    End Function

    <Extension()> Public Function chunked_transfer(ByVal i As String) As Boolean
        Return strsame(i, constants.headers.values.transfer_encoding.chunked, False)
    End Function

    <Extension()> Public Function referer(ByVal i As HttpListenerContext) As String
        If i Is Nothing Then
            Return Nothing
        End If
        Return referer(i.Request())
    End Function

    <Extension()> Public Function referer(ByVal i As HttpListenerRequest) As String
        If i Is Nothing OrElse i.UrlReferrer() Is Nothing Then
            Return Nothing
        End If
        Return i.UrlReferrer().AbsoluteUri()
    End Function

    <Extension()> Public Function range_series(ByVal i As HttpListenerContext) As _
                                              pair(Of String, vector(Of pair(Of Int64, Int64)))
        If i Is Nothing Then
            Return Nothing
        End If
        Return range_series(i.Request())
    End Function

    <Extension()> Public Function range_series(ByVal i As HttpListenerRequest) As _
                                              pair(Of String, vector(Of pair(Of Int64, Int64)))
        If i Is Nothing Then
            Return Nothing
        End If
        Return range_series(i.cast_headers())
    End Function

    <Extension()> Public Function range_series(ByVal i As WebHeaderCollection) As _
                                              pair(Of String, vector(Of pair(Of Int64, Int64)))
        If i Is Nothing Then
            Return Nothing
        End If
        Return range_series(i(HttpRequestHeader.Range.header_name()))
    End Function

    <Extension()> Public Function range_series(ByVal i As String) As _
                                              pair(Of String, vector(Of pair(Of Int64, Int64)))
        If i.null_or_empty() Then
            Return Nothing
        End If
        Dim unit As String = Nothing
        If Not strsep(i, unit, i, constants.headers.patterns.range.unit_range_set_separator) OrElse
           unit.null_or_empty() OrElse
           i.null_or_empty() Then
            Return Nothing
        End If
        For j As Int32 = 0 To unit.Length() - 1
            If Char.IsWhiteSpace(unit(j)) Then
                Return Nothing
            End If
        Next
        Dim vs() As String = Nothing
        vs = i.Split(constants.headers.patterns.range.range_separator_array,
                     StringSplitOptions.RemoveEmptyEntries)
        If isemptyarray(vs) Then
            Return Nothing
        End If

        Dim rs As New vector(Of pair(Of Int64, Int64))()
        For j As Int32 = 0 To vs.Length() - 1
            Dim f As String = Nothing
            Dim s As String = Nothing
            Dim fi As Int64 = 0
            Dim si As Int64 = 0
            If Not strsep(vs(j).Trim(), f, s, constants.headers.patterns.range.range_value_separator) Then
                Return Nothing
            End If
            If f.null_or_empty() Then
                fi = constants.headers.values.range.not_presented
            ElseIf Not Int64.TryParse(f, NumberStyles.None, CultureInfo.InvariantCulture, fi) Then
                Return Nothing
            End If
            If s.null_or_empty() Then
                si = constants.headers.values.range.not_presented
            ElseIf Not Int64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, si) Then
                Return Nothing
            End If
            If fi = constants.headers.values.range.not_presented Then
                If si <= 0 Then
                    Return Nothing
                End If
            ElseIf si <> constants.headers.values.range.not_presented AndAlso fi > si Then
                Return Nothing
            End If
            rs.push_back(pair.of(fi, si))
        Next

        Return pair.of(unit, rs)
    End Function

    ' Returns false if request body is not www-form-urlencoded or the encoder is not supported by the system.
    <Extension()> Public Function is_www_form_urlencoded(ByVal r As HttpListenerRequest,
                                                         Optional ByRef cs As String = Nothing,
                                                         Optional ByRef encoder As Text.Encoding = Nothing) As Boolean
        If r Is Nothing OrElse Not r.HasEntityBody() Then
            Return False
        End If
        Dim ct As String = r.ContentType()
        If ct.null_or_empty() Then
            Return False
        End If
        Dim semi As Int32 = ct.IndexOf(";"c)
        Dim media_type As String = If(semi >= 0, ct.Substring(0, semi), ct).Trim()
        If Not strsame(media_type, constants.headers.values.content_type.request.www_form_urlencoded, False) Then
            Return False
        End If
        Dim parsed_cs As String = Nothing
        Dim parsed_enc As Text.Encoding = Nothing
        If Not parse_charset(ct, parsed_cs) OrElse Not try_get_encoding(parsed_cs, parsed_enc) Then
            Return False
        End If
        cs = parsed_cs
        encoder = parsed_enc
        Return True
    End Function

    <Extension()> Public Function is_www_form_urlencoded(ByVal ctx As HttpListenerContext,
                                                         Optional ByRef charset As String = Nothing,
                                                         Optional ByRef encoder As Text.Encoding = Nothing) As Boolean
        Return Not ctx Is Nothing AndAlso
               is_www_form_urlencoded(ctx.Request(), charset, encoder)
    End Function
End Module
