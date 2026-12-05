
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.automata

Partial Public Class lp_test
    Inherits [case]

    Private Class transition
        Public ReadOnly from As Int32
        Public ReadOnly variable As Int32
        Public ReadOnly [to] As Int32
        Public ReadOnly key_word As String

        Private Sub New(ByVal from As Int32,
                        ByVal variable As Int32,
                        ByVal [to] As Int32,
                        ByVal key_word As String)
            Me.from = from
            Me.variable = variable
            Me.to = [to]
            Me.key_word = key_word
        End Sub

        Public Sub New(ByVal words() As lexer.typed_word,
                       ByVal pos As UInt32,
                       ByVal from As Int32,
                       ByVal [to] As Int32)
            Me.New(from,
                   CInt(words(CInt(pos)).type),
                   [to],
                   cast(Of lexer.word)().from(words(CInt(pos))).text)
        End Sub

        Public Function assert_equal(ByVal from As Int32,
                                     ByVal [to] As Int32) As Boolean
            Return assertion.equal(from, Me.from) AndAlso
                   assertion.equal([to], Me.to)
        End Function

        Public Function assert_equal(ByVal from As Int32,
                                     ByVal [to] As Int32,
                                     ByVal key_word As String) As Boolean
            Return assert_equal(from, [to]) AndAlso
                   assertion.equal(key_word, Me.key_word)
        End Function

        Public Function assert_equal(ByVal from As Int32,
                                     ByVal varaible As Int32,
                                     ByVal [to] As Int32) As Boolean
            Return assert_equal(from, [to]) AndAlso
                   assertion.equal(varaible, Me.variable)
        End Function
    End Class

    Private Shared Function case1(ByVal p As lp(Of vector(Of transition))) As Boolean
        Dim r As lp(Of vector(Of transition)).result = p.execute("")
        assertion.is_true(r.has_error())
        assertion.is_true(r.lex_error)
        Return True
    End Function

    Private Shared Function case2(ByVal p As lp(Of vector(Of transition))) As Boolean
        Const subject As String = "i"
        Const predicate As String = "like"
        Const [object] As String = "orange"
        Dim r As lp(Of vector(Of transition)).result = p.execute(strcat(subject, character.blank, predicate, character.blank, [object]))
        assertion.is_false(r.has_error())
        Return (assertion.is_not_null(r.result) AndAlso
                assertion.equal(r.result.size(), CUInt(4)) AndAlso
                assertion.is_not_null(r.result(0)) AndAlso
                r.result(0).assert_equal(test_status_id.start,
                                         test_status_id.after_subject,
                                         subject) AndAlso
                r.result(1).assert_equal(test_status_id.after_subject,
                                         test_status_id.after_predicate,
                                         predicate) AndAlso
                r.result(2).assert_equal(test_status_id.after_predicate,
                                         test_status_id.after_object,
                                         [object]) AndAlso
                r.result(3).assert_equal(test_status_id.after_object,
                                         lexer.end_type,
                                         test_status_id.end)) OrElse
               True
    End Function

    Private Shared Function ctor_does_not_mutate_inputs_case() As Boolean
        Dim lines As vector(Of String) = Nothing
        Using r As TextReader = New StreamReader(syntax_file_name)
            lines = r.read_lines()
        End Using
        assertion.is_not_null(lines)
        Dim expected As vector(Of String) = lines.CloneT()

        Dim p1 As lp(Of vector(Of transition)) = lp(Of vector(Of transition)).ctor(lines, GetType(lp_test))
        assertion.is_not_null(p1)
        assertion.equal(lines.size(), expected.size())
        assertion.equal(lines, expected)

        Dim p2 As lp(Of vector(Of transition)) =
            lp(Of vector(Of transition)).ctor(lines,
                                              "method_type",
                                              strcat(character.tab, GetType(lp_test).AssemblyQualifiedName()))
        assertion.is_not_null(p2)
        assertion.equal(lines.size(), expected.size())
        assertion.equal(lines, expected)

        Dim p3 As lp(Of vector(Of transition)) = lp(Of vector(Of transition)).ctor(lines, GetType(lp_test))
        assertion.is_not_null(p3)
        assertion.equal(lines.size(), expected.size())
        assertion.equal(lines, expected)

        Return case1(p1) AndAlso case2(p1) AndAlso
               case1(p2) AndAlso case2(p2) AndAlso
               case1(p3) AndAlso case2(p3)
    End Function

    Private Shared Function max_type_capacity_case() As Boolean
        Dim valid_lines As vector(Of String) = vector.of(
            "default_separators ----",
            strcat(tab, "use ignore"),
            "key_words -------------",
            strcat(tab, "noun", tab, "i"),
            strcat(tab, "verb", tab, "run"),
            strcat(tab, "-separator", tab, ","),
            "transitions -----------",
            strcat(tab, "start", tab, "noun", tab, "after_subject", tab, "start_to_after_subject"),
            strcat(tab, "after_subject", tab, "verb", tab, "after_object", tab, "after_subject_to_after_predicate"),
            strcat(tab, "after_object", tab, "end", tab, "end", tab, "after_object_to_end"))
        Dim ok_lp As lp(Of osi.root.template._2, vector(Of transition)) =
            lp(Of osi.root.template._2, vector(Of transition)).ctor(valid_lines, GetType(lp_test))
        If assertion.is_not_null(ok_lp) Then
            Dim r As lp(Of osi.root.template._2, vector(Of transition)).result = ok_lp.execute("i, run")
            assertion.is_false(r.has_error())
            If assertion.is_not_null(r.result) AndAlso assertion.equal(r.result.size(), CUInt(3)) Then
                r.result(0).assert_equal(test_status_id.start, test_status_id.after_subject, "i")
                r.result(1).assert_equal(test_status_id.after_subject, test_status_id.after_predicate, "run")
                r.result(2).assert_equal(test_status_id.after_object, lexer.end_type, test_status_id.end)
            End If
        End If

        Dim unref_lines As vector(Of String) = vector.of(
            "default_separators ----",
            strcat(tab, "use ignore"),
            "key_words -------------",
            strcat(tab, "noun", tab, "i"),
            strcat(tab, "verb", tab, "run"),
            strcat(tab, "zzz", tab, "fast"),
            strcat(tab, "-separator", tab, ","),
            "transitions -----------",
            strcat(tab, "start", tab, "noun", tab, "after_subject", tab, "start_to_after_subject"),
            strcat(tab, "after_subject", tab, "verb", tab, "after_object", tab, "after_subject_to_after_predicate"),
            strcat(tab, "after_object", tab, "end", tab, "end", tab, "after_object_to_end"))
        assertion.is_null(lp(Of osi.root.template._2, vector(Of transition)).ctor(unref_lines, GetType(lp_test)))

        Dim ref_lines As vector(Of String) = vector.of(
            "default_separators ----",
            strcat(tab, "use ignore"),
            "key_words -------------",
            strcat(tab, "noun", tab, "i"),
            strcat(tab, "verb", tab, "run"),
            strcat(tab, "zzz", tab, "to"),
            strcat(tab, "-separator", tab, ","),
            "transitions -----------",
            strcat(tab, "start", tab, "noun", tab, "after_subject", tab, "start_to_after_subject"),
            strcat(tab, "after_subject", tab, "verb", tab, "after_predicate", tab, "after_subject_to_after_predicate"),
            strcat(tab, "after_predicate", tab, "zzz", tab, "after_object", tab, "after_predicate_to_after_predicate"),
            strcat(tab, "after_object", tab, "end", tab, "end", tab, "after_object_to_end"))
        assertion.is_null(lp(Of osi.root.template._2, vector(Of transition)).ctor(ref_lines, GetType(lp_test)))
        Return True
    End Function

    Public Overrides Function run() As Boolean
        If write_syntax_file() Then
            Dim p As lp(Of vector(Of transition)) = lp(Of vector(Of transition)).ctor(Of lp_test)(syntax_file_name)
            Return assertion.is_not_null(p) AndAlso
                   (case1(p) AndAlso
                    case2(p) AndAlso
                    ctor_does_not_mutate_inputs_case() AndAlso
                    max_type_capacity_case())
        Else
            Return False
        End If
    End Function
End Class
