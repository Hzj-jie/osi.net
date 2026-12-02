
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Text
Imports System.Web
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation

Public NotInheritable Class url_query
    Private Shared ReadOnly argument_separators() As Char = {constants.uri.argument_separator}
    Private Shared ReadOnly argument_name_value_separator As String = constants.uri.argument_name_value_separator

    ' Parse an input string without question mark, e.g. a=b&c=d.
    ' If result is nothing, this function creates a new object.
    Public Shared Function parse(ByVal input As String,
                                 ByRef result As map(Of String, vector(Of String)),
                                 Optional ByVal e As Encoding = Nothing) As Boolean
        If input.null_or_empty() Then
            Return False
        End If
        If e Is Nothing Then
            e = default_encoding
        End If
        Dim ss() As String = Nothing
        ss = input.Split(argument_separators, StringSplitOptions.RemoveEmptyEntries)
        If isemptyarray(ss) Then
            'odd, should not happen
            Return False
        End If
        Dim parsed As New vector(Of pair(Of String, String))()
        For i As Int32 = 0 To array_size_i(ss) - 1
            If Not ss(i).null_or_empty() Then
                Dim k As String = Nothing
                Dim v As String = Nothing
                If strsep(ss(i), k, v, argument_name_value_separator, False) Then
                    v = HttpUtility.UrlDecode(v, e)
                Else
                    k = ss(i)
                    v = Nothing
                End If
                If k.null_or_empty() Then
                    Return False
                End If
                k = HttpUtility.UrlDecode(k, e)
                parsed.emplace_back(pair.emplace_of(k, v))
            End If
        Next
        If result Is Nothing Then
            result = New map(Of String, vector(Of String))()
        End If
        For i As UInt32 = 0 To parsed.size() - uint32_1
            result(parsed(i).first).emplace_back(parsed(i).second)
        Next
        Return True
    End Function

    Public Shared Function parse(ByVal request As HttpListenerRequest,
                                 ByRef result As map(Of String, vector(Of String)),
                                 Optional ByVal e As Encoding = Nothing) As Boolean
        If request Is Nothing Then
            Return False
        End If
        If request.Url().Query().null_or_empty() Then
            If result Is Nothing Then
                result = New map(Of String, vector(Of String))()
            End If
            Return True
        End If
        Return parse(strmid(request.Url().Query(), strlen(constants.uri.query_mark)), result, e)
    End Function

    Public Shared Function parse_www_form_urlencoded_request_body(
                               ByVal request As HttpListenerRequest,
                               ByVal request_body As piece,
                               ByRef result As map(Of String, vector(Of String)),
                               Optional ByRef charset As String = Nothing,
                               Optional ByRef encoder As Encoding = Nothing) As Boolean
        If request Is Nothing OrElse request_body.null_or_empty() Then
            Return False
        End If

        Dim c As String = Nothing
        Dim e As Encoding = Nothing
        If Not request.is_www_form_urlencoded(c, e) Then
            Return False
        End If

        assert(Not e Is Nothing)
        Dim s As String = Nothing
        Try
            s = e.GetString(+request_body)
        Catch ex As Exception
            raise_error(error_type.user, "Cannot decode input byte array with ", e.WebName(), ", ", ex.details())
            Return False
        End Try

        If Not parse(s, result, e) Then
            Return False
        End If
        charset = c
        encoder = e
        Return True
    End Function
End Class
