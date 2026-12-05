
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.automata.nlexer

Namespace nlexer
    <test>
    Public NotInheritable Class rule_test
        <test>
        Private Shared Sub raw_string()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("abc", r))

            assertions.of(r.match("abc")).has_value(3)
            assertions.of(r.match("abcd")).has_value(3)
            assertions.of(r.match("abcd", 1)).is_empty()
            assertions.of(r.match("babcd")).is_empty()
            assertions.of(r.match("babcd", 1)).has_value(4)
        End Sub

        <test>
        Private Shared Sub two_raw_strings()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("[abc][bcd]", r))

            assertions.of(r.match("abcbcd")).has_value(6)
            assertions.of(r.match("abcbcde")).has_value(6)
            assertions.of(r.match("abcbcde", 1)).is_empty()
            assertions.of(r.match("babcbcd")).is_empty()
            assertions.of(r.match("babcbcde", 1)).has_value(7)
        End Sub

        <test>
        Private Shared Sub multiple_positive_matches()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("[a,bc,def]", r))

            assertions.of(r.match("a")).has_value(1)
            assertions.of(r.match("abc")).has_value(1)
            assertions.of(r.match("bc")).has_value(2)
            assertions.of(r.match("def")).has_value(3)
            assertions.of(r.match("baba")).is_empty()
        End Sub

        <test>
        Private Shared Sub no_negative_matches()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("[a,bc,def|]", r))

            assertions.of(r.match("a")).is_empty()
            assertions.of(r.match("abc")).is_empty()
            assertions.of(r.match("bc")).is_empty()
            assertions.of(r.match("def")).is_empty()
            assertions.of(r.match("baba")).is_empty()
        End Sub

        <test>
        Private Shared Sub longest_positive_matches()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("[abcd,abc,ab,a]", r))

            assertions.of(r.match("abcd")).has_value(4)
            assertions.of(r.match("abc")).has_value(3)
            assertions.of(r.match("ab")).has_value(2)
            assertions.of(r.match("a")).has_value(1)
            assertions.of(r.match("abce")).has_value(3)
        End Sub

        <test>
        Private Shared Sub negative_matches()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("[|a]", r))

            assertions.of(r.match("a")).is_empty()
            assertions.of(r.match("b")).has_value(0)
        End Sub

        <test>
        Private Shared Sub multiple_negative_matches()
            Dim r As rule = Nothing
            assertion.is_true(rule.of("[|a,b,c]", r))

            assertions.of(r.match("a")).is_empty()
            assertions.of(r.match("b")).is_empty()
            assertions.of(r.match("c")).is_empty()
            assertions.of(r.match("d")).has_value(0)
        End Sub

        <test>
        Private Shared Sub empty_or_null_rule_returns_false()
            Dim r As rule = Nothing
            assertion.is_false(rule.of("", r))
            assertion.is_null(r)
            assertion.is_false(rule.of(Nothing, r))
            assertion.is_null(r)
        End Sub

        <test>
        Private Shared Sub empty_or_comment_only_nlexer_rules_return_false()
            Dim o As osi.service.automata.nlexer = Nothing
            assertion.is_false(osi.service.automata.nlexer.of("", o))
            assertion.is_null(o)
            assertion.is_false(osi.service.automata.nlexer.of(New String() {}, o))
            assertion.is_null(o)
            assertion.is_false(osi.service.automata.nlexer.of("# comment", o))
            assertion.is_null(o)
        End Sub

        <test>
        Private Shared Sub empty_input_produces_empty_str_results_and_typed_words()
            Dim nl As osi.service.automata.nlexer = Nothing
            assertion.is_true(osi.service.automata.nlexer.of("word abc", nl))
            assertion.is_not_null(nl)

            Dim r As vector(Of result) = Nothing
            assertion.is_true(nl.match("", r))
            assertion.is_not_null(r)
            assertion.is_true(r.empty())

            Dim sr As vector(Of str_result) = str_result.of("", r)
            assertion.is_not_null(sr)
            assertion.is_true(sr.empty())

            Dim tw As vector(Of typed_word) = result.typed_words("", r, nl.str_type_mapping())
            assertion.is_not_null(tw)
            assertion.is_true(tw.empty())

            Dim matched_tw As vector(Of typed_word) = Nothing
            assertion.is_true(nl.match("", matched_tw))
            assertion.is_not_null(matched_tw)
            assertion.is_true(matched_tw.empty())

            assertion.death(Sub()
                                str_result.of(DirectCast(Nothing, String), r)
                            End Sub)
            assertion.death(Sub()
                                result.typed_words(Nothing, r, nl.str_type_mapping())
                            End Sub)
            Dim non_empty As vector(Of result) = vector.of(New result(uint32_0, uint32_1, "word", uint32_0))
            assertion.death(Sub()
                                str_result.of("", non_empty)
                            End Sub)
            assertion.death(Sub()
                                result.typed_words("", non_empty, nl.str_type_mapping())
                            End Sub)
        End Sub

        <test>
        Private Shared Sub string_matcher_uses_ordinal_comparison()
            Dim m As New string_matcher("ab")
            assertions.of(m.match("ab", uint32_0)).has_value(CUInt(2))
            assertions.of(m.match("a" & ChrW(&HAD) & "b", uint32_0)).is_empty()
            assertions.of(m.match(ChrW(&HAD) & "ab", uint32_0)).is_empty()
            assertions.of(m.match(ChrW(0) & "ab", uint32_0)).is_empty()
            assertions.of(m.match("a" & ChrW(0) & "b", uint32_0)).is_empty()

            Dim r As rule = Nothing
            assertion.is_true(rule.of("ab", r))
            assertions.of(r.match("ab")).has_value(CUInt(2))
            assertions.of(r.match("a" & ChrW(&HAD) & "b")).is_empty()
            assertions.of(r.match(ChrW(0) & "ab")).is_empty()
        End Sub

        <test>
        Private Shared Sub reverse_matchers_consume_single_char_and_stop_at_eof()
            Dim r As rule = Nothing

            assertion.is_true(rule.of("\D", r))
            assertions.of(r.match("a")).has_value(uint32_1)
            assertions.of(r.match("1")).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("[\D]+", r))
            assertions.of(r.match("abc123")).has_value(CUInt(3))
            assertions.of(r.match("abc")).has_value(CUInt(3))
            assertions.of(r.match("123")).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("[\D]*", r))
            assertions.of(r.match("ab1")).has_value(CUInt(2))
            assertions.of(r.match("1")).has_value(uint32_0)
            assertions.of(r.match("")).has_value(uint32_0)

            assertion.is_true(rule.of("\W", r))
            assertions.of(r.match("1")).has_value(uint32_1)
            assertions.of(r.match("a")).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("[\W]+", r))
            assertions.of(r.match("12!abc")).has_value(CUInt(3))
            assertions.of(r.match("abc")).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("\B", r))
            assertions.of(r.match("x")).has_value(uint32_1)
            assertions.of(r.match(" ")).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("[\B]+", r))
            assertions.of(r.match("foo bar")).has_value(CUInt(3))
            assertions.of(r.match(" bar")).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("\N", r))
            assertions.of(r.match("x")).has_value(uint32_1)
            assertions.of(r.match(vbLf)).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("[\N]+", r))
            assertions.of(r.match("line1" & vbLf & "line2")).has_value(CUInt(5))
            assertions.of(r.match(vbLf)).is_empty()
            assertions.of(r.match("")).is_empty()

            assertion.is_true(rule.of("1[\D]", r))
            assertions.of(r.match("1a")).has_value(CUInt(2))
            assertions.of(r.match("12")).is_empty()
            assertions.of(r.match("1")).is_empty()
        End Sub

        <test>
        Private Shared Sub match_preserves_result_vector_on_partial_mismatch()
            Dim nl As osi.service.automata.nlexer = Nothing
            assertion.is_true(osi.service.automata.nlexer.of("word abc", nl))
            Dim existing_item As New result(uint32_0, uint32_1, "keep", uint32_0)
            Dim sentinel As vector(Of result) = vector.of(existing_item)
            Dim o As vector(Of result) = sentinel

            assertion.is_false(nl.match("abc!", o))
            assertion.reference_equal(o, sentinel)
            assertion.equal(o.size(), uint32_1)
            assertion.equal(o(0).name, "keep")
        End Sub

        <test>
        Private Shared Sub duplicate_rule_names_return_false_and_preserve_outputs()
            Dim o As osi.service.automata.nlexer = Nothing
            assertion.is_false(osi.service.automata.nlexer.of("word a" & vbLf & "word b", o))
            assertion.is_null(o)

            Dim sentinel As osi.service.automata.nlexer = Nothing
            assertion.is_true(osi.service.automata.nlexer.of("word1 a" & vbLf & "word2 b", sentinel))
            assertion.is_not_null(sentinel)
            o = sentinel
            assertion.is_false(osi.service.automata.nlexer.of("word a" & vbLf & "word b", o))
            assertion.reference_equal(o, sentinel)

            Dim p As nlp = Nothing
            assertion.is_false(nlp.of("word a" & vbLf & "word b", "ROOT_TYPES s" & vbLf & "s word", p))
            assertion.is_null(p)

            Dim sentinel_nlp As nlp = Nothing
            assertion.is_true(nlp.of("word1 a" & vbLf & "word2 b", "ROOT_TYPES s" & vbLf & "s word1", sentinel_nlp))
            assertion.is_not_null(sentinel_nlp)
            p = sentinel_nlp
            assertion.is_false(nlp.of("word a" & vbLf & "word b", "ROOT_TYPES s" & vbLf & "s word", p))
            assertion.reference_equal(p, sentinel_nlp)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
