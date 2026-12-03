
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.resource

<test>
Public NotInheritable Class nlp_test
    <test>
    Private Shared Sub parsable()
        Dim n As nlp = Nothing
        assertion.is_true(nlp.of(nlp_test_rules.nlexer_rule.as_text(), nlp_test_rules.syntaxer_rule.as_text(), n))
    End Sub

    <test>
    Private Shared Function parse_test() As Boolean
        Return lang_parser_test.run_cases(Function(ByRef o As lang_parser) As Boolean
                                              Dim r As nlp = Nothing
                                              Return nlp.of(nlp_test_rules.nlexer_rule.as_text(),
                                                            nlp_test_rules.syntaxer_rule.as_text(),
                                                            r) AndAlso
                                                     eva(o, r)
                                          End Function)
    End Function

    <test>
    Private Shared Sub escape_str()
        Dim r As nlp = Nothing
        assertion.is_true(nlp.of(nlp_test_rules.nlexer_rule.as_text(),
                                 nlp_test_rules.syntaxer_rule.as_text(),
                                 r))
        Const code As String = "string main() { return ""\""""; }"
        assertion.is_true(r.parse(code))
    End Sub

    <test>
    Private Shared Sub incomplete_syntax_rules_return_false_and_preserve_output()
        Dim sentinel As nlp = Nothing
        assertion.is_true(nlp.of(nlp_test_rules.nlexer_rule.as_text(),
                                 nlp_test_rules.syntaxer_rule.as_text(),
                                 sentinel))
        assertion.is_not_null(sentinel)

        Dim out_nlp As nlp = sentinel
        For Each bad_syntax As String In {
            "",
            "s word",
            "ROOT_TYPES s" + Environment.NewLine() + "s missing_nonterminal"
        }
            assertion.is_false(nlp.of("word abc", bad_syntax, out_nlp), bad_syntax)
            assertion.reference_equal(out_nlp, sentinel, bad_syntax)
        Next
    End Sub

    <test>
    Private Shared Sub parse_preserves_outputs_on_lex_and_syntax_failure()
        Dim p As nlp = Nothing
        assertion.is_true(nlp.of("a a", "ROOT_TYPES s" + Environment.NewLine() + "s a a", p))
        Dim sentinel_words As vector(Of typed_word) = Nothing
        Dim sentinel_root As typed_node = Nothing
        assertion.is_true(p.parse("aa", sentinel_words, sentinel_root))
        assertion.is_not_null(sentinel_words)
        assertion.is_not_null(sentinel_root)

        Dim words As vector(Of typed_word) = sentinel_words
        Dim root As typed_node = sentinel_root
        assertion.is_false(p.parse("z", words, root))
        assertion.reference_equal(words, sentinel_words)
        assertion.reference_equal(root, sentinel_root)

        assertion.is_false(p.parse("a", words, root))
        assertion.reference_equal(words, sentinel_words)
        assertion.reference_equal(root, sentinel_root)

        assertion.is_true(p.parse("aa", words, root))
        assertion.not_reference_equal(words, sentinel_words)
        assertion.not_reference_equal(root, sentinel_root)
        assertion.equal(words.size(), 2UI)
    End Sub

    Private Sub New()
    End Sub
End Class
