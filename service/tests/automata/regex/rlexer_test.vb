
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.automata
Imports osi.service.automata.rlexer
Imports lexer = osi.service.automata.rlexer

Namespace rlexer
    Public NotInheritable Class rlexer_test
        Inherits [case]

        Private Shared ReadOnly cases() As pair(Of String, String())

        Shared Sub New()
            cases = {make_case("void main(string arg) {  " +
                               "if (isempty(arg)) { __X__ = 100; } else { __X__ = -100; _a = +100;}}",
                               "name", "blank", "name", "start-bracket", "name", "blank", "name", "end-bracket",
                               "blank", "start-paragraph", "blank", "blank", "if-clause", "blank", "start-bracket",
                               "name", "start-bracket", "name", "end-bracket", "end-bracket", "blank",
                               "start-paragraph", "blank", "name", "blank", "equal", "blank", "number", "semi-colon",
                               "blank", "end-paragraph", "blank", "else-clause", "blank", "start-paragraph", "blank",
                               "name", "blank", "equal", "blank", "number", "semi-colon", "blank", "name", "blank",
                               "equal", "blank", "number", "semi-colon", "end-paragraph", "end-paragraph"),
                     make_case("if(100) { _a = +99;_a=99;} else{ x_1= -99;};",
                               "if-clause", "start-bracket", "number", "end-bracket", "blank", "start-paragraph",
                               "blank", "name", "blank", "equal", "blank", "number", "semi-colon", "name", "equal",
                               "number", "semi-colon", "end-paragraph", "blank", "else-clause", "start-paragraph",
                               "blank", "name", "equal", "blank", "number", "semi-colon", "end-paragraph",
                               "semi-colon")}
        End Sub

        Private Shared Function make_case(ByVal doc As String,
                                          ByVal ParamArray types() As String) As pair(Of String, String())
            Return pair.of(doc, types)
        End Function

        Private Shared Function run_case(ByVal r As rule) As Boolean
            assert(Not isemptyarray(cases))
            assert(Not r Is Nothing)
            Dim e As rule.exporter = Nothing
            If Not assertion.is_true(r.export(e)) OrElse Not assertion.is_not_null(e) Then
                Return False
            End If
            Dim l As lexer = e.rlexer
            If assertion.is_not_null(l) Then
                For i As Int32 = 0 To cases.array_size_i() - 1
                    assert(Not cases(i) Is Nothing)
                    Dim v As vector(Of typed_word) = Nothing
                    If assertion.is_true(l.match(cases(i).first, v)) Then
                        assertion.array_equal(v.stream().
                                                map(Function(ByVal w As typed_word) As String
                                                        assert(Not w Is Nothing)
                                                        Return e.str_types(w.type)
                                                    End Function).
                                                to_array(),
                                              cases(i).second)
                    End If
                Next
            End If
            Return True
        End Function

        Private Shared Function empty_rlexer_case() As Boolean
            Dim l As New lexer()
            Dim v As vector(Of typed_word) = Nothing
            assertion.is_false(l.match("abc", v))
            assertion.is_true(l.match("", v))
            Return True
        End Function

        Private Shared Function zero_length_regex_case() As Boolean
            Dim r_a As regex = Nothing
            Dim r_c As regex = Nothing
            assertion.is_true(regex.create("[a]?", r_a))
            assertion.is_true(regex.create("[c]?", r_c))
            Dim rs As vector(Of regex) = vector.emplace_of(r_a, r_c)
            For Each mode As match_choice In {match_choice.greedy, match_choice.first_defined, match_choice.multipath}
                Dim l As New lexer(rs, mode, mode)
                Dim v As vector(Of typed_word) = Nothing
                assertion.is_false(l.match("b", v))

                v = Nothing
                assertion.is_true(l.match("a", v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(1)) Then
                    assertion.equal(v(0).str(), "a")
                    assertion.equal(v(0).type, CUInt(0))
                End If

                v = Nothing
                assertion.is_true(l.match("ac", v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(2)) Then
                    assertion.equal(v(0).str(), "a")
                    assertion.equal(v(0).type, CUInt(0))
                    assertion.equal(v(1).str(), "c")
                    assertion.equal(v(1).type, CUInt(1))
                End If

                v = Nothing
                assertion.is_false(l.match("ab", v))
            Next
            Return True
        End Function

        Private Shared Function create_from_rule_file_case() As Boolean
            Dim l As lexer = Nothing
            If assertion.is_true(lexer.create(rlexer_test_rule_files.rule1, l)) AndAlso
               assertion.is_not_null(l) Then
                Dim v As vector(Of typed_word) = Nothing
                If assertion.is_true(l.match(cases(0).first, v)) AndAlso
                   assertion.is_not_null(v) Then
                    assertion.equal(v.size(), array_size(cases(0).second))
                End If
            End If

            Dim missing As lexer = Nothing
            assertion.is_false(lexer.create(strcat(rlexer_test_rule_files.rule1, ".", guid_str()), missing))
            assertion.is_null(missing)
            Return True
        End Function

        Private Shared Function bounded_greedy_match_case() As Boolean
            Dim r_letters As regex = Nothing
            Dim r_xy As regex = Nothing
            assertion.is_true(regex.create("[a,b,c,d,e,f]+", r_letters))
            assertion.is_true(regex.create("[x,y]+", r_xy))
            Dim rs As vector(Of regex) = vector.emplace_of(r_letters, r_xy)
            For Each tc As match_choice In {match_choice.greedy, match_choice.first_defined}
                Dim l As New lexer(rs, tc, match_choice.greedy)
                Dim v As vector(Of typed_word) = Nothing
                assertion.is_true(l.match("abcdef", CUInt(0), CUInt(3), v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(1)) Then
                    assertion.equal(v(0).str(), "abc")
                    assertion.equal(v(0).type, CUInt(0))
                End If

                v = Nothing
                assertion.is_true(l.match("00abcdef00", CUInt(2), CUInt(5), v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(1)) Then
                    assertion.equal(v(0).str(), "abc")
                    assertion.equal(v(0).type, CUInt(0))
                End If

                v = Nothing
                assertion.is_true(l.match("abxycd", CUInt(0), CUInt(5), v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(3)) Then
                    assertion.equal(v(0).str(), "ab")
                    assertion.equal(v(1).str(), "xy")
                    assertion.equal(v(2).str(), "c")
                End If
            Next
            Return True
        End Function

        Private Shared Function multipath_backtracking_does_not_leak_tokens_case() As Boolean
            Dim r_a As regex = Nothing
            Dim r_b As regex = Nothing
            Dim r_abx As regex = Nothing
            Dim r_c As regex = Nothing
            assertion.is_true(regex.create("[a]", r_a))
            assertion.is_true(regex.create("[b]", r_b))
            assertion.is_true(regex.create("[a][b][x]", r_abx))
            assertion.is_true(regex.create("[c]", r_c))
            Dim rs As vector(Of regex) = vector.emplace_of(r_a, r_b, r_abx, r_c)
            Dim l As New lexer(rs, match_choice.multipath, match_choice.greedy)

            Dim v As vector(Of typed_word) = Nothing
            assertion.is_true(l.match("abxc", v))
            If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(2)) Then
                assertion.equal(v(0).str(), "abx")
                assertion.equal(v(0).type, CUInt(2))
                assertion.equal(v(1).str(), "c")
                assertion.equal(v(1).type, CUInt(3))
            End If

            Dim failed As New vector(Of typed_word)()
            assertion.is_false(l.match("abxz", failed))
            assertion.equal(failed.size(), CUInt(0))
            Return True
        End Function

        Private Shared Function word_multipath_with_first_defined_and_greedy_type_choice_case() As Boolean
            Dim r_ab_opt As regex = Nothing
            Dim r_bc As regex = Nothing
            Dim r_c As regex = Nothing
            Dim r_a As regex = Nothing
            assertion.is_true(regex.create("[a][b]?", r_ab_opt))
            assertion.is_true(regex.create("[b][c]", r_bc))
            assertion.is_true(regex.create("[c]", r_c))
            assertion.is_true(regex.create("[a]", r_a))

            Dim rs_backtrack As vector(Of regex) = vector.emplace_of(r_ab_opt, r_bc)
            For Each tc As match_choice In {match_choice.first_defined, match_choice.greedy}
                Dim l As New lexer(rs_backtrack, tc, match_choice.multipath)
                Dim v As vector(Of typed_word) = Nothing
                assertion.is_true(l.match("abc", v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(2)) Then
                    assertion.equal(v(0).str(), "a")
                    assertion.equal(v(0).type, CUInt(0))
                    assertion.equal(v(1).str(), "bc")
                    assertion.equal(v(1).type, CUInt(1))
                End If
            Next

            ' Also exercise the longer candidate of [a][b]? under first_defined + multipath so backtracking is required
            ' regardless of candidate enumeration order.
            Dim l_fd_long As New lexer(vector.emplace_of(r_ab_opt, r_c),
                                       match_choice.first_defined,
                                       match_choice.multipath)
            Dim v_fd_long As vector(Of typed_word) = Nothing
            assertion.is_true(l_fd_long.match("abc", v_fd_long))
            If assertion.is_not_null(v_fd_long) AndAlso assertion.equal(v_fd_long.size(), CUInt(2)) Then
                assertion.equal(v_fd_long(0).str(), "ab")
                assertion.equal(v_fd_long(0).type, CUInt(0))
                assertion.equal(v_fd_long(1).str(), "c")
                assertion.equal(v_fd_long(1).type, CUInt(1))
            End If

            ' Greedy type_choice prefers the longest candidate of the winning rule first.
            Dim l_greedy_pref As New lexer(vector.emplace_of(r_ab_opt, r_bc, r_c),
                                           match_choice.greedy,
                                           match_choice.multipath)
            Dim v_greedy_pref As vector(Of typed_word) = Nothing
            assertion.is_true(l_greedy_pref.match("abc", v_greedy_pref))
            If assertion.is_not_null(v_greedy_pref) AndAlso assertion.equal(v_greedy_pref.size(), CUInt(2)) Then
                assertion.equal(v_greedy_pref(0).str(), "ab")
                assertion.equal(v_greedy_pref(0).type, CUInt(0))
                assertion.equal(v_greedy_pref(1).str(), "c")
                assertion.equal(v_greedy_pref(1).type, CUInt(2))
            End If

            ' Greedy type_choice keeps winning_type when backtracking shorter match lengths.
            Dim l_greedy_win As New lexer(vector.emplace_of(r_ab_opt, r_a, r_bc),
                                          match_choice.greedy,
                                          match_choice.multipath)
            Dim v_greedy_win As vector(Of typed_word) = Nothing
            assertion.is_true(l_greedy_win.match("abc", v_greedy_win))
            If assertion.is_not_null(v_greedy_win) AndAlso assertion.equal(v_greedy_win.size(), CUInt(2)) Then
                assertion.equal(v_greedy_win(0).str(), "a")
                assertion.equal(v_greedy_win(0).type, CUInt(0))
                assertion.equal(v_greedy_win(1).str(), "bc")
                assertion.equal(v_greedy_win(1).type, CUInt(2))
            End If
            Return True
        End Function

        Private Shared Function full_match_exits_outer_rule_loop_case() As Boolean
            Dim r_ab As regex = Nothing
            Dim r_ab_plus As regex = Nothing
            Dim r_ab_opt As regex = Nothing
            Dim r_a As regex = Nothing
            Dim r_b As regex = Nothing
            assertion.is_true(regex.create("[a][b]", r_ab))
            assertion.is_true(regex.create("[a,b]+", r_ab_plus))
            assertion.is_true(regex.create("[a][b]?", r_ab_opt))
            assertion.is_true(regex.create("[a]", r_a))
            assertion.is_true(regex.create("[b]", r_b))

            Dim tie_rules As vector(Of regex) = vector.emplace_of(r_ab, r_ab_plus)
            For Each wc As match_choice In {match_choice.multipath, match_choice.first_defined}
                Dim l As New lexer(tie_rules, match_choice.multipath, wc)
                Dim v As vector(Of typed_word) = Nothing
                assertion.is_true(l.match("ab", v))
                If assertion.is_not_null(v) AndAlso assertion.equal(v.size(), CUInt(1)) Then
                    assertion.equal(v(0).str(), "ab")
                    assertion.equal(v(0).type, CUInt(0))
                End If
            Next

            Dim l_single As New lexer(vector.emplace_of(r_ab_opt, r_a, r_b),
                                      match_choice.multipath,
                                      match_choice.multipath)
            Dim v_single As vector(Of typed_word) = Nothing
            assertion.is_true(l_single.match("ab", v_single))
            If assertion.is_not_null(v_single) AndAlso assertion.equal(v_single.size(), CUInt(1)) Then
                assertion.equal(v_single(0).str(), "ab")
                assertion.equal(v_single(0).type, CUInt(0))
            End If
            Return True
        End Function

        Private Shared Function match_preserves_output_on_failure_case() As Boolean
            Dim r_ab_opt As regex = Nothing
            Dim r_bc As regex = Nothing
            Dim r_a As regex = Nothing
            assertion.is_true(regex.create("[a][b]?", r_ab_opt))
            assertion.is_true(regex.create("[b][c]", r_bc))
            assertion.is_true(regex.create("[a]", r_a))

            Dim rs As vector(Of regex) = vector.emplace_of(r_ab_opt, r_a, r_bc)
            For Each tc As match_choice In {match_choice.greedy, match_choice.first_defined, match_choice.multipath}
                For Each wc As match_choice In {match_choice.greedy, match_choice.first_defined, match_choice.multipath}
                    Dim l As New lexer(rs, tc, wc)
                    Dim null_out As vector(Of typed_word) = Nothing
                    assertion.is_false(l.match("abz", null_out))
                    assertion.is_null(null_out)

                    Dim sentinel As New typed_word("seed", 0, 4, 9)
                    Dim existing As vector(Of typed_word) = vector.emplace_of(sentinel)
                    Dim ref_existing As vector(Of typed_word) = existing
                    assertion.is_false(l.match("abz", existing))
                    assertion.reference_equal(existing, ref_existing)
                    assertion.equal(existing.size(), CUInt(1))
                    assertion.reference_equal(existing(0), sentinel)
                Next
            Next
            Return True
        End Function

        Public Overrides Function run() As Boolean
            If Not empty_rlexer_case() OrElse
               Not zero_length_regex_case() OrElse
               Not create_from_rule_file_case() OrElse
               Not bounded_greedy_match_case() OrElse
               Not multipath_backtracking_does_not_leak_tokens_case() OrElse
               Not word_multipath_with_first_defined_and_greedy_type_choice_case() OrElse
               Not full_match_exits_outer_rule_loop_case() OrElse
               Not match_preserves_output_on_failure_case() Then
                Return False
            End If
            Dim r As New rule()
            assertion.is_true(r.parse_file(rlexer_test_rule_files.rule1))
            If Not run_case(r) Then
                Return False
            End If
            r = New rule()
            assertion.is_true(r.parse_file(rlexer_test_rule_files.rule3))
            If Not run_case(r) Then
                Return False
            End If
            Return True
        End Function
    End Class
End Namespace
