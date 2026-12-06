
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class string_serializer_test
    <test>
    Private Shared Sub vector_case()
        Dim v As vector(Of String) = vector.of("a", "b", "c")
        Dim s As String = Nothing
        assertion.is_true(string_serializer.to_str(v, s))
        assertion.equal(s, "a,b,c")
        Dim v2 As vector(Of String) = Nothing
        assertion.is_true(string_serializer.from_str(s, v2))
        assertion.equal(v2, v)
    End Sub

    <test>
    Private Shared Sub set_case()
        Dim v As [set](Of String) = [set].of("a", "b", "c")
        Dim s As String = Nothing
        assertion.is_true(string_serializer.to_str(v, s))
        assertion.equal(s, "a,b,c")
        Dim v2 As [set](Of String) = Nothing
        assertion.is_true(string_serializer.from_str(s, v2))
        assertion.equal(v2, v)
    End Sub

    <test>
    Private Shared Sub map_case()
        Dim m As map(Of String, Int32) = map.of(pair.of("a", 1), pair.of("b", 2), pair.of("c", 3))
        Dim s As String = Nothing
        assertion.is_true(string_serializer.to_str(m, s))
        assertion.equal(s, "a:1,b:2,c:3")
        Dim m2 As map(Of String, Int32) = Nothing
        assertion.is_true(string_serializer.from_str(s, m2))
        assertion.equal(m2, m)
    End Sub

    Private NotInheritable Class custom_uri_type
        Public ReadOnly v As Int32

        Shared Sub New()
            uri_serializer.register(Of custom_uri_type)(Sub(ByVal i As custom_uri_type, ByVal o As StringWriter)
                                                            o.Write("custom:")
                                                            o.Write(i.v)
                                                        End Sub)
            uri_serializer.register(Of custom_uri_type)(Function(ByVal i As StringReader,
                                                                 ByRef o As custom_uri_type) As Boolean
                                                            Dim s As String = i.ReadToEnd()
                                                            If Not s.StartsWith("custom:") Then
                                                                Return False
                                                            End If
                                                            Dim parsed As Int32 = 0
                                                            If Not Int32.TryParse(s.Substring("custom:".Length), parsed) Then
                                                                Return False
                                                            End If
                                                            o = New custom_uri_type(parsed)
                                                            Return True
                                                        End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class failing_bytes_type
        Shared Sub New()
            bytes_serializer.fixed.register(Of failing_bytes_type)(
                Function(ByVal i As failing_bytes_type, ByVal o As MemoryStream) As Boolean
                    Return False
                End Function,
                Function(ByVal i As MemoryStream, ByRef o As failing_bytes_type) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    Private NotInheritable Class failing_uri_type
        Shared Sub New()
            uri_serializer(Of failing_uri_type).register(
                Function(ByVal i As failing_uri_type, ByVal o As StringWriter) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    <test>
    Private Shared Sub uri_serializer_register_and_fallback_failure_propagation()
        Dim s As String = Nothing
        assertion.equal(uri_serializer.to_str(New custom_uri_type(123)), "custom:123")
        Dim u As custom_uri_type = Nothing
        assertion.is_true(uri_serializer.from_str("custom:123", u))
        assertion.is_not_null(u)
        assertion.equal(u.v, 123)

        assertion.is_true(string_serializer.to_str(New custom_uri_type(456), s))
        assertion.equal(s, "custom:456")
        Dim u2 As custom_uri_type = Nothing
        assertion.is_true(string_serializer.from_str("custom:456", u2))
        assertion.is_not_null(u2)
        assertion.equal(u2.v, 456)

        Using sw As New StringWriter()
            assertion.is_false(uri_serializer.to_str(New failing_bytes_type(), sw))
        End Using
        assertion.is_false(string_serializer.to_str(New failing_bytes_type(), s))
        assertion.is_false(string_serializer.to_str(New failing_uri_type(), s))

        Using sw As New StringWriter()
            assertion.is_true(uri_serializer.to_str(DirectCast(Nothing, String), sw))
            Dim decoded As String = "non-null"
            assertion.is_true(uri_serializer.from_str(sw.ToString(), decoded))
            assertion.equal(decoded, "")
        End Using
    End Sub

    <test>
    Private Shared Sub container_from_str_preserves_output_on_failure()
        Dim keep_v As vector(Of Int32) = vector.of(42)
        Dim v As vector(Of Int32) = keep_v
        assertion.is_false(string_serializer.from_str("1,bad,3", v))
        assertion.reference_equal(v, keep_v)
        assertion.equal(v, vector.of(42))

        Dim keep_s As [set](Of String) = [set].of("keep")
        Dim s As [set](Of String) = keep_s
        assertion.is_false(string_serializer.from_str("a,a", s))
        assertion.reference_equal(s, keep_s)
        assertion.equal(s, [set].of("keep"))
    End Sub

    Private NotInheritable Class partial_reader_type
        Public ReadOnly v As Int32

        Shared Sub New()
            string_serializer.register(Of partial_reader_type)(
                Function(ByVal i As StringReader, ByRef o As partial_reader_type) As Boolean
                    Dim ch As Int32 = i.Read()
                    If ch = AscW("a"c) Then
                        o = New partial_reader_type(1)
                        Return True
                    End If
                    o = New partial_reader_type(-1)
                    Return False
                End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <test>
    Private Shared Sub from_str_preserves_output_on_failure_and_trailing_chars()
        Dim iv As Int32 = 42
        assertion.is_false(string_serializer.from_str("abc", iv))
        assertion.equal(iv, 42)
        Using sr As New StringReader("abc")
            assertion.is_false(string_serializer.from_str(sr, iv))
            assertion.equal(iv, 42)
            assertion.equal(sr.position(), CUInt(0))
        End Using

        Dim bv As Boolean = True
        assertion.is_false(string_serializer.from_str("notabool", bv))
        assertion.is_true(bv)
        Using sr As New StringReader("notabool")
            assertion.is_false(string_serializer.from_str(sr, bv))
            assertion.is_true(bv)
            assertion.equal(sr.position(), CUInt(0))
        End Using

        Dim dv As Double = 3.5
        assertion.is_false(string_serializer.from_str("notadouble", dv))
        assertion.equal(dv, 3.5)
        Using sr As New StringReader("notadouble")
            assertion.is_false(string_serializer.from_str(sr, dv))
            assertion.equal(dv, 3.5)
            assertion.equal(sr.position(), CUInt(0))
        End Using

        Dim keep_p As New partial_reader_type(77)
        Dim p As partial_reader_type = keep_p
        assertion.is_false(string_serializer.from_str("a_extra", p))
        assertion.reference_equal(p, keep_p)
        assertion.is_false(string_serializer.from_str("x", p))
        assertion.reference_equal(p, keep_p)
        Using sr As New StringReader("x")
            assertion.is_false(string_serializer.from_str(sr, p))
            assertion.reference_equal(p, keep_p)
            assertion.equal(sr.position(), CUInt(0))
        End Using
        assertion.is_true(string_serializer.from_str("a", p))
        assertion.is_not_null(p)
        assertion.equal(p.v, 1)
    End Sub

    Private NotInheritable Class failing_string_1arg_type
        Shared Sub New()
            string_serializer.register(
                Function(ByVal i As failing_string_1arg_type, ByVal o As StringWriter) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    Private NotInheritable Class failing_string_2arg_type
        Shared Sub New()
            string_serializer.register(
                Function(ByVal i As failing_string_2arg_type, ByVal o As StringWriter) As Boolean
                    Return False
                End Function,
                Function(ByVal i As StringReader, ByRef o As failing_string_2arg_type) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    Private NotInheritable Class failing_uri_inferred_type
        Shared Sub New()
            uri_serializer.register(
                Function(ByVal i As failing_uri_inferred_type, ByVal o As StringWriter) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    <test>
    Private Shared Sub register_func_overloads_propagate_failure()
        Dim s As String = Nothing
        assertion.is_false(string_serializer.to_str(New failing_string_1arg_type(), s))
        assertion.is_false(string_serializer.to_str(vector.emplace_of(New failing_string_1arg_type()), s))
        assertion.is_false(string_serializer.to_str(pair.emplace_of("k", New failing_string_1arg_type()), s))

        assertion.is_false(string_serializer.to_str(New failing_string_2arg_type(), s))
        assertion.is_false(string_serializer.to_str(vector.emplace_of(New failing_string_2arg_type()), s))
        assertion.is_false(string_serializer.to_str(pair.emplace_of("k", New failing_string_2arg_type()), s))

        Using sw As New StringWriter()
            assertion.is_false(uri_serializer.to_str(New failing_uri_inferred_type(), sw))
        End Using
    End Sub

    Private NotInheritable Class unregistered_type
    End Class

    Private NotInheritable Class json_only_type
        Public ReadOnly v As Int32

        Shared Sub New()
            json_serializer.register(Of json_only_type)(
                Sub(ByVal i As json_only_type, ByVal o As StringWriter)
                    o.Write("json:")
                    o.Write(i.v)
                End Sub)
            json_serializer.register(Of json_only_type)(
                Function(ByVal i As StringReader, ByRef o As json_only_type) As Boolean
                    Dim s As String = i.ReadToEnd()
                    If Not s.StartsWith("json:") Then
                        Return False
                    End If
                    Dim parsed As Int32 = 0
                    If Not Int32.TryParse(s.Substring("json:".Length()), parsed) Then
                        Return False
                    End If
                    o = New json_only_type(parsed)
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <test>
    Private Shared Sub unregistered_type_returns_false_and_json_only_falls_back()
        Dim encoded_empty_json As String = "/" + uri.path_encoder.encode(bytes_serializer.to_bytes("{}"))
        Dim s As String = "keep"
        assertion.is_false(string_serializer.to_str(New unregistered_type(), s))
        assertion.equal(s, "keep")

        Dim sentinel As New unregistered_type()
        Dim u As unregistered_type = sentinel
        assertion.is_false(string_serializer.from_str(encoded_empty_json, u))
        assertion.reference_equal(u, sentinel)

        Using sw As New StringWriter()
            assertion.is_false(uri_serializer.to_str(New unregistered_type(), sw))
            assertion.equal(sw.ToString(), "")
        End Using
        assertion.is_false(uri_serializer.from_str(encoded_empty_json, u))
        assertion.reference_equal(u, sentinel)

        Dim j As New json_only_type(77)
        Dim j_from_bytes As json_only_type = Nothing
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(j), j_from_bytes))
        If assertion.is_not_null(j_from_bytes) Then
            assertion.equal(j_from_bytes.v, 77)
        End If

        Dim j_uri As String = Nothing
        Using sw As New StringWriter()
            assertion.is_true(uri_serializer.to_str(j, sw))
            j_uri = sw.ToString()
        End Using
        Dim j_from_uri As json_only_type = Nothing
        assertion.is_true(uri_serializer.from_str(j_uri, j_from_uri))
        If assertion.is_not_null(j_from_uri) Then
            assertion.equal(j_from_uri.v, 77)
        End If

        Dim j_str As String = Nothing
        assertion.is_true(string_serializer.to_str(j, j_str))
        Dim j_from_str As json_only_type = Nothing
        assertion.is_true(string_serializer.from_str(j_str, j_from_str))
        If assertion.is_not_null(j_from_str) Then
            assertion.equal(j_from_str.v, 77)
        End If
    End Sub

    <test>
    Private Shared Sub pair_empty_first_and_second_round_trip()
        Dim cases()() As String = {
            New String() {"", "abc", ":abc"},
            New String() {"abc", "", "abc:"},
            New String() {"", "", ":"}
        }
        For Each c() As String In cases
            Dim s As String = Nothing
            assertion.is_true(string_serializer.to_str(pair.emplace_of(c(0), c(1)), s))
            assertion.equal(s, c(2))
            Dim p As pair(Of String, String) = Nothing
            assertion.is_true(string_serializer.from_str(s, p))
            If assertion.is_not_null(p) Then
                assertion.equal(p.first, c(0))
                assertion.equal(p.second, c(1))
            End If

            assertion.is_true(string_serializer.to_str(const_pair.emplace_of(c(0), c(1)), s))
            assertion.equal(s, c(2))
            Dim cp As const_pair(Of String, String) = Nothing
            assertion.is_true(string_serializer.from_str(s, cp))
            If assertion.is_not_null(cp) Then
                assertion.equal(cp.first, c(0))
                assertion.equal(cp.second, c(1))
            End If

            assertion.is_true(string_serializer.to_str(first_const_pair.emplace_of(c(0), c(1)), s))
            assertion.equal(s, c(2))
            Dim fcp As first_const_pair(Of String, String) = Nothing
            assertion.is_true(string_serializer.from_str(s, fcp))
            If assertion.is_not_null(fcp) Then
                assertion.equal(fcp.first, c(0))
                assertion.equal(fcp.second, c(1))
            End If
        Next

        Dim m As New map(Of String, Int32)()
        m("") = 1
        m("b") = 2
        Dim ms As String = Nothing
        assertion.is_true(string_serializer.to_str(m, ms))
        assertion.equal(ms, ":1,b:2")
        Dim m2 As map(Of String, Int32) = Nothing
        assertion.is_true(string_serializer.from_str(ms, m2))
        assertion.equal(m2, m)

        For Each bad As String In {"abc", ""}
            Dim p As pair(Of String, String) = Nothing
            Dim cp As const_pair(Of String, String) = Nothing
            Dim fcp As first_const_pair(Of String, String) = Nothing
            assertion.is_false(string_serializer.from_str(bad, p))
            assertion.is_false(string_serializer.from_str(bad, cp))
            assertion.is_false(string_serializer.from_str(bad, fcp))
        Next

        Dim pis As String = Nothing
        assertion.is_true(string_serializer.to_str(pair.emplace_of(1, 2), pis))
        assertion.equal(pis, "1:2")
        Dim pi As pair(Of Int32, Int32) = Nothing
        assertion.is_false(string_serializer.from_str(":1", pi))
    End Sub

    Private NotInheritable Class reentrant_string_type
        Public ReadOnly v As String

        Shared Sub New()
            string_serializer.register(
                Function(ByVal i As reentrant_string_type, ByVal o As StringWriter) As Boolean
                    o.Write("s:")
                    o.Write(If(i Is Nothing, "null", i.v))
                    Return True
                End Function,
                Function(ByVal i As StringReader, ByRef o As reentrant_string_type) As Boolean
                    Dim s As String = i.ReadToEnd()
                    If Not s.StartsWith("s:") Then
                        Return False
                    End If
                    o = New reentrant_string_type(s.Substring(2))
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As String)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class reentrant_string_to_str_type
        Shared Sub New()
            string_serializer.register(Of reentrant_string_to_str_type)(
                Function(ByVal i As reentrant_string_to_str_type, ByVal o As StringWriter) As Boolean
                    o.Write("sn")
                    Return True
                End Function)
        End Sub
    End Class

    Private NotInheritable Class reentrant_json_type
        Public ReadOnly v As Int32

        Shared Sub New()
            json_serializer.register(Of reentrant_json_type)(
                Function(ByVal i As reentrant_json_type, ByVal o As StringWriter) As Boolean
                    o.Write("j:")
                    o.Write(If(i Is Nothing, -1, i.v))
                    Return True
                End Function)
            json_serializer.register(Of reentrant_json_type)(
                Function(ByVal i As StringReader, ByRef o As reentrant_json_type) As Boolean
                    Dim s As String = i.ReadToEnd()
                    If Not s.StartsWith("j:") Then
                        Return False
                    End If
                    Dim parsed As Int32 = 0
                    If Not Int32.TryParse(s.Substring(2), parsed) Then
                        Return False
                    End If
                    o = New reentrant_json_type(parsed)
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class reentrant_json_to_str_type
        Shared Sub New()
            json_serializer.register(Of reentrant_json_to_str_type)(
                Function(ByVal i As reentrant_json_to_str_type, ByVal o As StringWriter) As Boolean
                    o.Write("jn")
                    Return True
                End Function)
        End Sub
    End Class

    Private NotInheritable Class reentrant_uri_type
        Public ReadOnly v As String

        Shared Sub New()
            uri_serializer.register(Of reentrant_uri_type)(
                Function(ByVal i As reentrant_uri_type, ByVal o As StringWriter) As Boolean
                    o.Write("u:")
                    o.Write(If(i Is Nothing, "null", i.v))
                    Return True
                End Function)
            uri_serializer.register(Of reentrant_uri_type)(
                Function(ByVal i As StringReader, ByRef o As reentrant_uri_type) As Boolean
                    Dim s As String = i.ReadToEnd()
                    If Not s.StartsWith("u:") Then
                        Return False
                    End If
                    o = New reentrant_uri_type(s.Substring(2))
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As String)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class reentrant_uri_to_str_type
        Shared Sub New()
            uri_serializer.register(Of reentrant_uri_to_str_type)(
                Function(ByVal i As reentrant_uri_to_str_type, ByVal o As StringWriter) As Boolean
                    o.Write("un")
                    Return True
                End Function)
        End Sub
    End Class

    <test>
    Private Shared Sub untouched_self_registering_types_do_not_assert_on_first_use()
        Dim sv As reentrant_string_type = Nothing
        assertion.is_true(string_serializer.from_str("s:hello", sv))
        If assertion.is_not_null(sv) Then
            assertion.equal(sv.v, "hello")
        End If
        Dim sout As String = Nothing
        assertion.is_true(string_serializer.to_str(sv, sout))
        assertion.equal(sout, "s:hello")
        assertion.is_true(string_serializer.to_str(DirectCast(Nothing, reentrant_string_to_str_type), sout))
        assertion.equal(sout, "sn")

        Dim ts As string_serializer(Of Object) = Nothing
        If assertion.is_true(type_string_serializer.r.serializer(GetType(reentrant_string_type), ts)) AndAlso
           assertion.is_not_null(ts) Then
            Dim dec As Object = Nothing
            assertion.is_true(ts.from_str("s:rt", dec))
            If assertion.is_true(TypeOf dec Is reentrant_string_type) Then
                assertion.equal(DirectCast(dec, reentrant_string_type).v, "rt")
            End If
            Dim enc As String = Nothing
            assertion.is_true(ts.to_str(dec, enc))
            assertion.equal(enc, "s:rt")
        End If

        Dim jv As reentrant_json_type = Nothing
        assertion.is_true(json_serializer.from_str("j:42", jv))
        If assertion.is_not_null(jv) Then
            assertion.equal(jv.v, 42)
        End If
        assertion.equal(json_serializer.to_str(jv), "j:42")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, reentrant_json_to_str_type)), "jn")

        Dim tj As string_serializer(Of Object) = Nothing
        If assertion.is_true(type_json_serializer.r.serializer(GetType(reentrant_json_type), tj)) AndAlso
           assertion.is_not_null(tj) Then
            Dim dec As Object = Nothing
            assertion.is_true(tj.from_str("j:7", dec))
            If assertion.is_true(TypeOf dec Is reentrant_json_type) Then
                assertion.equal(DirectCast(dec, reentrant_json_type).v, 7)
            End If
            Dim enc As String = Nothing
            assertion.is_true(tj.to_str(dec, enc))
            assertion.equal(enc, "j:7")
        End If

        Dim uv As reentrant_uri_type = Nothing
        assertion.is_true(uri_serializer.from_str("u:ok", uv))
        If assertion.is_not_null(uv) Then
            assertion.equal(uv.v, "ok")
        End If
        Using sw As New StringWriter()
            assertion.is_true(uri_serializer.to_str(uv, sw))
            assertion.equal(sw.ToString(), "u:ok")
        End Using
        Using sw As New StringWriter()
            assertion.is_true(uri_serializer.to_str(DirectCast(Nothing, reentrant_uri_to_str_type), sw))
            assertion.equal(sw.ToString(), "un")
        End Using

        Dim tu As string_serializer(Of Object) = Nothing
        If assertion.is_true(type_resolver(Of string_serializer(Of Object), uri_serializer).r.from_type(
                                 GetType(reentrant_uri_type), tu)) AndAlso
           assertion.is_not_null(tu) Then
            Dim dec As Object = Nothing
            assertion.is_true(tu.from_str("u:rt", dec))
            If assertion.is_true(TypeOf dec Is reentrant_uri_type) Then
                assertion.equal(DirectCast(dec, reentrant_uri_type).v, "rt")
            End If
            Dim enc As String = Nothing
            assertion.is_true(tu.to_str(dec, enc))
            assertion.equal(enc, "u:rt")
        End If

        Dim p64 As pair(Of Int64, Int64) = Nothing
        assertion.is_false(string_serializer.from_str(":1", p64))
        assertion.is_true(string_serializer.from_str("1:2", p64))
        If assertion.is_not_null(p64) Then
            assertion.equal(p64.first, 1L)
            assertion.equal(p64.second, 2L)
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
