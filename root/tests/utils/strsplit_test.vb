
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

Public NotInheritable Class strsplit_test
    Inherits [case]

    Private NotInheritable Class case_t
        Public ReadOnly str As String
        Public ReadOnly separators() As String
        Public ReadOnly surround_strs() As pair(Of String, String)
        Public ReadOnly ignore_empty_entity As Boolean
        Public ReadOnly ignore_surround_strs As Boolean
        Public ReadOnly case_sensitive As Boolean
        Public ReadOnly [return] As Boolean
        Public ReadOnly results() As String

        Public Sub New(ByVal str As String,
                       ByVal separators() As String,
                       ByVal surround_strs() As pair(Of String, String),
                       ByVal ignore_empty_entity As Boolean,
                       ByVal ignore_surround_strs As Boolean,
                       ByVal case_sensitive As Boolean,
                       ByVal [return] As Boolean,
                       ByVal results() As String)
            Me.str = str
            Me.separators = separators
            Me.surround_strs = surround_strs
            Me.ignore_empty_entity = ignore_empty_entity
            Me.ignore_surround_strs = ignore_surround_strs
            Me.case_sensitive = case_sensitive
            Me.return = [return]
            Me.results = results
        End Sub
    End Class

    Private Shared ReadOnly predefined_cases As vector(Of case_t)

    Shared Sub New()
        predefined_cases = New vector(Of case_t)()
        predefined_cases.emplace_back(New case_t("a b ""c d"" ",
                                                 {" "},
                                                 {pair.emplace_of("""", """")},
                                                 True,
                                                 True,
                                                 True,
                                                 True,
                                                 {"a", "b", "c d"}))
        predefined_cases.emplace_back(New case_t("a b ""c d"" ",
                                                 {" "},
                                                 {pair.emplace_of("""", """")},
                                                 True,
                                                 False,
                                                 True,
                                                 True,
                                                 {"a", "b", """c d"""}))
        predefined_cases.emplace_back(New case_t(" a b c d  ",
                                                 {" "},
                                                 {pair.emplace_of("""", """")},
                                                 False,
                                                 True,
                                                 True,
                                                 True,
                                                 {"", "a", "b", "c", "d", "", ""}))
        predefined_cases.emplace_back(New case_t("a b ""c d",
                                                 {" "},
                                                 {pair.emplace_of("""", """")},
                                                 False,
                                                 False,
                                                 True,
                                                 True,
                                                 {"a", "b", """c d"}))
        predefined_cases.emplace_back(New case_t(" a  b  c  d ",
                                                 {" "},
                                                 {},
                                                 False,
                                                 False,
                                                 True,
                                                 True,
                                                 {"", "a", "", "b", "", "c", "", "d", ""}))
        predefined_cases.emplace_back(New case_t("   ",
                                                 {" "},
                                                 {},
                                                 True,
                                                 True,
                                                 True,
                                                 True,
                                                 {}))
        predefined_cases.emplace_back(New case_t("aSEPbcsepde",
                                                 {"sep"},
                                                 {},
                                                 True,
                                                 True,
                                                 False,
                                                 True,
                                                 {"a", "bc", "de"}))
        predefined_cases.emplace_back(New case_t("<B>x y</B> z",
                                                 {" "},
                                                 {pair.emplace_of("<b>", "</b>")},
                                                 True,
                                                 False,
                                                 False,
                                                 True,
                                                 {"<B>x y</B>", "z"}))
        predefined_cases.emplace_back(New case_t("a <Tag>b c</tAg> d",
                                                 {" "},
                                                 {pair.emplace_of("<tag>", "</tag>")},
                                                 True,
                                                 False,
                                                 False,
                                                 True,
                                                 {"a", "<Tag>b c</tAg>", "d"}))
        predefined_cases.emplace_back(New case_t("<B>x y",
                                                 {" "},
                                                 {pair.emplace_of("<b>", "</b>")},
                                                 True,
                                                 False,
                                                 False,
                                                 True,
                                                 {"<B>x y"}))
    End Sub

    Private Shared Function run_case(ByVal c As case_t) As Boolean
        Dim v As vector(Of String) = Nothing
        assert(Not c Is Nothing)
        assertion.equal(c.return,
                     strsplit(c.str,
                              c.separators,
                              c.surround_strs,
                              v,
                              c.ignore_empty_entity,
                              c.ignore_surround_strs,
                              c.case_sensitive))
        assertion.array_equal(c.results, +v)
        Return True
    End Function

    Private Shared Function contains(ByVal s As String, ByVal a() As String) As Boolean
        assert(Not s Is Nothing)
        For i As Int32 = 0 To array_size_i(a) - 1
            If s.Contains(a(i)) Then
                Return True
            End If
        Next
        Return False
    End Function

    Private Shared Function contains(ByVal s As String, ByVal a() As pair(Of String, String)) As Boolean
        assert(Not s Is Nothing)
        For i As Int32 = 0 To array_size_i(a) - 1
            assert(Not a(i) Is Nothing)
            If s.Contains(a(i).first) OrElse
               s.Contains(a(i).second) Then
                Return True
            End If
        Next
        Return False
    End Function

    Private Shared Function rnd_in(ByVal a() As String) As String
        assert(Not isemptyarray(a))
        Return a(rnd_int(0, array_size_i(a)))
    End Function

    Private Shared Function generate_independed_piece(ByVal separators() As String,
                                                      ByVal surround_strs() As pair(Of String, String)) As String
        While True
            Dim s As String = rnd_en_chars(rnd_int(0, 30))
            If Not contains(s, separators) AndAlso
               Not contains(s, surround_strs) Then
                Return s
            End If
        End While
        assert(False)
        Return Nothing
    End Function

    Private Shared Function generate_surrounded_random_piece(ByVal separators() As String,
                                                             ByVal surround_strs() As pair(Of String, String)) As String
        assert(Not isemptyarray(separators) AndAlso
               Not isemptyarray(surround_strs))
        Dim id As Int32 = rnd_int(0, array_size_i(surround_strs))
        Dim r As String = surround_strs(id).first
        For i As Int32 = 0 To 10
            r += generate_independed_piece(separators,
                                           surround_strs)
            If rnd_bool() Then
                r += rnd_in(separators)
            End If
            If rnd_bool() Then
                Dim t As Int32 = id
                While t = id
                    t = rnd_int(0, array_size_i(surround_strs))
                End While
                If rnd_bool() Then
                    r += surround_strs(t).first
                Else
                    r += surround_strs(t).second
                End If
            End If
        Next
        r += surround_strs(id).second
        Return r
    End Function

    Private Shared Function generate_random_piece(ByVal separators() As String,
                                                  ByVal surround_strs() As pair(Of String, String)) As String
        If rnd_bool() Then
            Return generate_independed_piece(separators,
                                             surround_strs)
        End If
        If rnd_bool() Then
            Return generate_surrounded_random_piece(separators,
                                                    surround_strs)
        End If
        If rnd_bool() Then
            Return generate_independed_piece(separators,
                                             surround_strs) +
                   generate_surrounded_random_piece(separators,
                                                    surround_strs)
        End If
        If rnd_bool() Then
            Return generate_surrounded_random_piece(separators,
                                                    surround_strs) +
                   generate_independed_piece(separators,
                                             surround_strs)
        End If
        If rnd_bool() Then
            Return generate_independed_piece(separators,
                                             surround_strs) +
                   generate_surrounded_random_piece(separators,
                                                    surround_strs) +
                   generate_independed_piece(separators,
                                             surround_strs)
        End If
        Return generate_surrounded_random_piece(separators,
                                                surround_strs) +
               generate_independed_piece(separators,
                                         surround_strs) +
               generate_surrounded_random_piece(separators,
                                                surround_strs)
    End Function

    Private Shared Function generate_random_run_case(ByVal separators() As String,
                                                     ByVal surround_strs() As pair(Of String, String)) As case_t
        Dim v As vector(Of String) = Nothing
        Dim s As String = Nothing
        v = New vector(Of String)()
        For i As Int32 = 0 To 100
            v.emplace_back(generate_random_piece(separators,
                                                 surround_strs))
            s += v.back()
            s += rnd_in(separators)
        Next
        v.emplace_back("")
        Return New case_t(s,
                          separators,
                          surround_strs,
                          False,
                          False,
                          True,
                          True,
                          +v)
    End Function

    Private Shared Function run_random_cases(ByVal separators() As String,
                                             ByVal surround_strs() As pair(Of String, String)) As Boolean
        For i As Int32 = 0 To 1024 - 1
            If Not run_case(generate_random_run_case(separators,
                                                     surround_strs)) Then
                Return False
            End If
        Next
        Return True
    End Function

    Private Shared Function run_random_cases_1() As Boolean
        Dim sps() As String = Nothing
        ReDim sps(strlen_i(space_chars) - 1)
        For i As Int32 = 0 To strlen_i(space_chars) - 1
            sps(i) = Convert.ToString(space_chars(i))
        Next
        Return run_random_cases(sps,
                                {pair.emplace_of(Convert.ToString(character.quote),
                                                   Convert.ToString(character.quote)),
                                 pair.emplace_of(Convert.ToString(character.single_quotation),
                                                   Convert.ToString(character.single_quotation)),
                                 pair.emplace_of(Convert.ToString(character.backquote),
                                                   Convert.ToString(character.backquote))})
    End Function

    Private Shared Function run_random_cases() As Boolean
        Return run_random_cases_1()
    End Function

    Private Shared Function run_predefined_cases() As Boolean
        assert(Not predefined_cases Is Nothing AndAlso
               Not predefined_cases.empty())
        For i As UInt32 = 0 To predefined_cases.size() - uint32_1
            If Not run_case(predefined_cases(i)) Then
                Return False
            End If
        Next
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return run_predefined_cases() AndAlso
               run_random_cases()
    End Function
End Class

<test>
Public NotInheritable Class split_from_test
    <test>
    Private Shared Sub rejects_empty_whitespace_and_empty_quote_inputs()
        Dim invalid_inputs() As String = {Nothing, "", "   ", vbTab + "  ", """"""}
        For Each s As String In invalid_inputs
            Dim orig_s As vector(Of String) = vector.emplace_of("keep")
            Dim out_s As vector(Of String) = orig_s
            assertion.is_false(out_s.split_from(s))
            assertion.reference_equal(out_s, orig_s)
            assertion.array_equal(+out_s, {"keep"})
            assertion.is_null(out_s.split_from_or_null(s))

            Dim orig_i As vector(Of Int32) = vector.emplace_of(42)
            Dim out_i As vector(Of Int32) = orig_i
            assertion.is_false(out_i.split_from(s))
            assertion.reference_equal(out_i, orig_i)
            assertion.array_equal(+out_i, {42})
            assertion.is_null(out_i.split_from_or_null(s))
        Next

        Dim ok_s As vector(Of String) = Nothing
        assertion.is_true(ok_s.split_from("a ""b c"""))
        assertion.array_equal(+ok_s, {"a", "b c"})

        Dim ok_i As vector(Of Int32) = Nothing
        assertion.is_true(ok_i.split_from("1 2 3"))
        assertion.array_equal(+ok_i, {1, 2, 3})
    End Sub

    <test>
    Private Shared Sub typed_split_from_preserves_output_on_mid_list_parse_failure()
        Dim orig As vector(Of Int32) = vector.emplace_of(10, 20)
        Dim out As vector(Of Int32) = orig
        assertion.is_false(out.split_from("1 2 bad"))
        assertion.reference_equal(out, orig)
        assertion.array_equal(+out, {10, 20})

        Dim empty_out As vector(Of Int32) = Nothing
        assertion.is_false(empty_out.split_from("1 2 bad"))
        assertion.is_null(empty_out)
    End Sub

    Private Sub New()
    End Sub
End Class
