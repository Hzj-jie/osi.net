
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.automata

Namespace syntaxer
    Public NotInheritable Class syntaxer_test
        Inherits [case]

        Private Shared Function missing_or_empty_root_types_case() As Boolean
            Dim tokens As New unordered_map(Of String, UInt32)()
            tokens.emplace("tok", uint32_0)

            Dim r1 As New osi.service.automata.syntaxer.rule(tokens)
            assertion.is_false(r1.parse_content("a tok"))

            Dim r2 As New osi.service.automata.syntaxer.rule(tokens)
            assertion.is_false(r2.parse_content("ROOT_TYPES " + Environment.NewLine() + "a tok"))

            Dim p As rlp = Nothing
            assertion.is_false(rlp.create_from_content("tok a", "s tok", p))
            assertion.is_null(p)
            assertion.is_false(rlp.create_from_content("tok a", "ROOT_TYPES" + Environment.NewLine() + "s tok", p))
            assertion.is_null(p)
            Return True
        End Function

        Private Shared Function invalid_export_returns_false_case() As Boolean
            Dim p As rlp = Nothing
            assertion.is_false(rlp.create_from_content("word [unclosed",
                                                       "ROOT_TYPES s" + Environment.NewLine() + "s word",
                                                       p))
            assertion.is_null(p)

            Dim tokens As New unordered_map(Of String, UInt32)()
            tokens.emplace("word", uint32_0)
            Dim unparsed_s As New osi.service.automata.syntaxer.rule(tokens)
            Dim se As osi.service.automata.syntaxer.rule.exporter = Nothing
            assertion.is_false(unparsed_s.export(se))
            assertion.is_null(se)

            Dim incomplete_s As New osi.service.automata.syntaxer.rule(tokens)
            incomplete_s.parse_content("ROOT_TYPES s" + Environment.NewLine() + "s missing_rule")
            assertion.is_false(incomplete_s.export(se))
            assertion.is_null(se)

            Dim valid_r As New osi.service.automata.rlexer.rule()
            assertion.is_true(valid_r.parse_content("word a"))
            assertion.is_false(rlp.create(valid_r, unparsed_s, p))
            assertion.is_null(p)
            assertion.is_false(rlp.create(valid_r, incomplete_s, p))
            assertion.is_null(p)

            Dim bad_r As New osi.service.automata.rlexer.rule()
            assertion.is_true(bad_r.parse_content("word [unclosed"))
            Dim valid_s As New osi.service.automata.syntaxer.rule(tokens)
            assertion.is_true(valid_s.parse_content("ROOT_TYPES s" + Environment.NewLine() + "s word"))
            assertion.is_false(rlp.create(bad_r, valid_s, p))
            assertion.is_null(p)
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Return missing_or_empty_root_types_case() AndAlso
                   invalid_export_returns_false_case() AndAlso
                   lang_parser_test.run_cases(Function(ByRef o As lang_parser) As Boolean
                                                  Dim r As rlp = Nothing
                                                  Return rlp.create_from_content(syntaxer_test_rule_files.rlexer,
                                                                                 syntaxer_test_rule_files.syntaxer,
                                                                                 r) AndAlso
                                                         eva(o, r)
                                              End Function) AndAlso
                   lang_parser_test.run_cases(Function(ByRef o As lang_parser) As Boolean
                                                  Dim r As rlp = Nothing
                                                  Return rlp.create_from_content(syntaxer_test_rule_files.rlexer2,
                                                                                 syntaxer_test_rule_files.syntaxer,
                                                                                 r) AndAlso
                                                         eva(o, r)
                                              End Function)
        End Function
    End Class
End Namespace
