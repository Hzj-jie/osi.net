
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.automata
Imports osi.service.automata.rlexer

Namespace rlexer
    Public Class rule_test
        Inherits [case]

        Private Overloads Shared Function run(ByVal r As rule) As Boolean
            assert(Not r Is Nothing)
            Dim e As rule.exporter = Nothing
            Dim macros As macros = Nothing
            If Not assertion.is_true(r.export(e, macros)) OrElse Not assertion.is_not_null(e) Then
                Return False
            End If
            assertion.equal(e.rlexer.type_choice, match_choice.first_defined)
            assertion.equal(e.rlexer.word_choice, match_choice.greedy)
            assertion.is_true(macros.defined("vowel"))
            assertion.is_true(macros.defined("consonant"))
            assertion.is_false(macros.defined("ABC"))
            Dim default_macros As vector(Of pair(Of String, String)) = macros.default.export()
            assert(Not default_macros.null_or_empty())
            For i As UInt32 = 0 To default_macros.size() - uint32_1
                assertion.is_true(macros.defined(default_macros(i).first))
                'some macros need to be expanded for several times until to get the final format
                assertion.equal(macros.expand(characters.macro_escape + default_macros(i).first),
                                macros.expand(default_macros(i).second))
            Next
            For i As UInt32 = 0 To macros.export().size() - uint32_1
                assertion.is_true(macros.defined(macros.export()(i).first))
                'some macros need to be expanded for several times until to get the final format
                assertion.equal(macros.expand(characters.macro_escape + macros.export()(i).first),
                                macros.expand(macros.export()(i).second))
            Next
            Return True
        End Function

        Private Shared Function invalid_define_case() As Boolean
            For Each bad As String In {"DEFINE foo ", "DEFINE  bar", "DEFINE "}
                Dim r As New rule()
                assertion.is_false(r.parse_content(bad), bad)
            Next
            Return True
        End Function

        Private Shared Function prefix_overlapping_define_case() As Boolean
            Dim r As New rule()
            Dim content As String = strcat("DEFINE word [\w]+", character.newline,
                                           "id \word", character.newline)
            assertion.is_true(r.parse_content(content))
            Dim e As rule.exporter = Nothing
            Dim m As macros = Nothing
            If Not assertion.is_true(r.export(e, m)) OrElse Not assertion.is_not_null(e) Then
                Return False
            End If
            assertion.equal(m.expand("\word"), "[" + macros.default.expand("\w") + "]+")
            Dim words As vector(Of typed_word) = Nothing
            assertion.is_true(e.rlexer.match("hello", words))
            If assertion.equal(words.size(), uint32_1) Then
                assertion.equal(words(0).str(), "hello")
            End If
            Return True
        End Function

        Private Shared Function export_preserves_outputs_on_failure_case() As Boolean
            Dim seed_rule As New rule()
            assertion.is_true(seed_rule.parse_content("id [a]+"))
            Dim sentinel_e As rule.exporter = Nothing
            Dim sentinel_m As macros = Nothing
            If Not assertion.is_true(seed_rule.export(sentinel_e, sentinel_m)) Then
                Return False
            End If

            Dim e As rule.exporter = sentinel_e
            Dim m As macros = sentinel_m
            assertion.is_false(rule.exporter.create(Nothing, e, m))
            assertion.reference_equal(e, sentinel_e)
            assertion.reference_equal(m, sentinel_m)

            For Each field_name As String In {"type_choice", "word_choice"}
                Dim r As New rule()
                assertion.is_true(r.parse_content("id [a]+"), field_name)
                GetType(rule).GetField(field_name, BindingFlags.Instance Or BindingFlags.NonPublic).
                              SetValue(r, "invalid_choice")
                e = sentinel_e
                m = sentinel_m
                assertion.is_false(r.export(e, m), field_name)
                assertion.reference_equal(e, sentinel_e, field_name)
                assertion.reference_equal(m, sentinel_m, field_name)
            Next

            Dim bad_regex_rule As New rule()
            assertion.is_true(bad_regex_rule.parse_content("id [unclosed"))
            e = sentinel_e
            m = sentinel_m
            assertion.is_false(bad_regex_rule.export(e, m))
            assertion.reference_equal(e, sentinel_e)
            assertion.reference_equal(m, sentinel_m)
            Return True
        End Function

        Public Overrides Function run() As Boolean
            If Not invalid_define_case() OrElse
               Not prefix_overlapping_define_case() OrElse
               Not export_preserves_outputs_on_failure_case() Then
                Return False
            End If

            Dim r As New rule()
            assertion.is_true(r.parse_file(rlexer_test_rule_files.rule1))
            If Not run(r) Then
                Return False
            End If

            r = New rule()
            assertion.is_true(r.parse_file(rlexer_test_rule_files.rule3))
            If Not run(r) Then
                Return False
            End If

            r = New rule()
            assertion.is_true(r.parse_content(File.ReadAllText(rlexer_test_rule_files.rule3)))
            If Not run(r) Then
                Return False
            End If

            r = New rule()
            assertion.is_true(r.parse(File.ReadAllLines(rlexer_test_rule_files.rule3)))
            If Not run(r) Then
                Return False
            End If
            Return True
        End Function
    End Class
End Namespace
