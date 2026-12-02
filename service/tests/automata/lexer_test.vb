
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utt
Imports osi.service.automata

<attributes.test>
Public NotInheritable Class lexer_byte_255_test
    <attributes.test>
    Private Shared Sub adfa_handles_byte_255()
        Dim a As New adfa(Of Byte, _256, _byte_to_uint32)()
        Dim matched As Boolean = False
        assertion.is_true(a.insert(New Byte() {&HFF},
                                   Function(ByVal s() As Byte, ByVal i As UInt32, ByVal r As Int32) As Boolean
                                       matched = (i = uint32_0 AndAlso s(0) = &HFF)
                                       Return True
                                   End Function))
        assertion.is_true(a.parse(New Byte() {&HFF}, 0))
        assertion.is_true(matched)
    End Sub

    <attributes.test>
    Private Shared Sub adfa_and_lexer_reject_duplicate_keys()
        Dim a As New adfa(Of Byte, _256, _byte_to_uint32)()
        Dim hit As Int32 = 0
        assertion.is_true(a.insert(New Byte() {1, 2},
                                   Function(ByVal s() As Byte, ByVal i As UInt32, ByVal r As Int32) As Boolean
                                       hit = 1
                                       Return True
                                   End Function))
        assertion.is_false(a.insert(New Byte() {1, 2},
                                    Function(ByVal s() As Byte, ByVal i As UInt32, ByVal r As Int32) As Boolean
                                        hit = 2
                                        Return True
                                    End Function))
        assertion.is_true(a.parse(New Byte() {1, 2}, 0))
        assertion.equal(hit, 1)

        Dim l As New lexer(False, False)
        assertion.is_true(l.define("foo", lexer.first_user_type))
        assertion.is_false(l.define("foo", lexer.first_user_type + uint32_1))
        Dim words As vector(Of lexer.word) = Nothing
        assertion.is_true(l.parse("foo", words))
        If assertion.is_not_null(words) AndAlso assertion.more(words.size(), uint32_0) Then
            assertion.equal(words(0).text, "foo")
            assertion.equal(words(0).type, lexer.first_user_type)
        End If
    End Sub

    Private Sub New()
    End Sub
End Class

Public NotInheritable Class lexer_test
    Inherits chained_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New lexer_basic_case(), CULng(16)),
                   repeat(New lexer_random_case(), CULng(16)))
    End Sub

    Private NotInheritable Class lexer_basic_case
        Inherits [case]

        Private Shared ReadOnly words() As String
        Private Shared ReadOnly unknown_words() As String

        Shared Sub New()
            Dim cc As Int32 = Convert.ToInt32(character.z) - Convert.ToInt32(character.a) + 1
            ReDim words(cc * cc - 1)
            ReDim unknown_words(cc * cc - 1)
            For i As Int32 = Convert.ToInt32(character.a) To Convert.ToInt32(character.z)
                For j As Int32 = Convert.ToInt32(character.a) To Convert.ToInt32(character.z)
                    Dim p As Int32 = (i - Convert.ToInt32(character.a)) * cc + j - Convert.ToInt32(character.a)
                    Dim s As String = Convert.ToChar(i) + Convert.ToChar(j)
                    words(p) = strtolower(s)
                    unknown_words(p) = strtoupper(s)
                Next
            Next
        End Sub

        Private Shared Function generate_sentense(ByRef o As String) As vector(Of lexer.word)
            Dim s As New StringBuilder()
            Dim r As New vector(Of lexer.word)()
            Dim last_is_unknown As Boolean = False
            For i As Int32 = 0 To rnd_int(1000, 10000) - 1
                Dim j As UInt32 = CUInt(rnd_int(0, array_size_i(words) + If(last_is_unknown, 0, array_size_i(unknown_words))))
                If j < array_size(words) Then
                    s.Append(words(CInt(j)))
                    r.emplace_back(New lexer.word(words(CInt(j)), j + lexer.first_user_type))
                    last_is_unknown = False
                Else
                    s.Append(unknown_words(CInt(j - array_size(words))))
                    r.emplace_back(lexer.word.unknown_word(unknown_words(CInt(j - array_size(words)))))
                    last_is_unknown = True
                End If
            Next
            r.emplace_back(lexer.word.end_word)
            o = Convert.ToString(s)
            Return r
        End Function

        Private Shared Function run_case(ByVal l As lexer) As Boolean
            assert(Not l Is Nothing)
            Dim exp As vector(Of lexer.word) = Nothing
            Dim s As String = Nothing
            exp = generate_sentense(s)
            Dim r As vector(Of lexer.word) = Nothing
            assertion.is_true(l.parse(s, r))
            If assertion.is_not_null(r) Then
                assertion.equal(exp.size(), r.size())
                For i As UInt32 = 0 To min(exp.size(), r.size()) - uint32_1
                    assertion.equal(exp(i).type, r(i).type)
                    assertion.equal(exp(i).text, r(i).text)
                Next
            End If
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Dim l As New lexer(False, False)
            For i As Int32 = 0 To array_size_i(words) - 1
                assertion.is_true(l.define(words(i), CUInt(i) + lexer.first_user_type))
            Next
            For i As Int32 = 0 To 100 - 1
                If Not run_case(l) Then
                    Return False
                End If
            Next
            Return True
        End Function
    End Class

    Private NotInheritable Class lexer_random_case
        Inherits [case]

        Private Shared Function accepted_string(ByVal ws() As pair(Of String, UInt32),
                                                ByVal count As Int32,
                                                ByVal do_not_accept_contains As Boolean) As String
            Dim s As String = Nothing
            Dim accepted As Boolean = False
            Do
                ' Why cannot this test pass with rnd_chars?
                s = rnd_utf8_chars(rnd_int(1, 16))
                accepted = True
                For j As Int32 = 0 To count - 1
                    If strstartwith(s, ws(j).first) OrElse
                       strstartwith(ws(j).first, s) OrElse
                       (do_not_accept_contains AndAlso
                        have_common_subsequence(s, ws(j).first)) Then
                        accepted = False
                    End If
                Next
            Loop Until accepted
            Return s
        End Function

        Private Shared Function words() As pair(Of String, UInt32)()
            Dim r() As pair(Of String, UInt32) = Nothing
            ReDim r(rnd_int(10, 100))
            For i As Int32 = 0 To array_size_i(r) - 1
                r(i) = pair.of(accepted_string(r, i, False),
                                 rnd_uint(0, 100) + lexer.first_user_type)
            Next
            Return r
        End Function

        Private Shared Function generate_unknown_word(ByVal ws() As pair(Of String, UInt32)) As String
            Return accepted_string(ws, array_size_i(ws), True)
        End Function

        Private Shared Function generate_sentense(ByVal ws() As pair(Of String, UInt32),
                                                  ByRef o As String) As vector(Of lexer.word)
            assert(Not isemptyarray(ws))
            Dim s As New StringBuilder()
            Dim r As New vector(Of lexer.word)()
            Dim last_is_unknown As Boolean = False
            For i As Int32 = 0 To rnd_int(1000, 10000) - 1
                Dim j As UInt32 = CUInt(rnd_int(0, CInt(array_size(ws) * If(last_is_unknown, 1, 1.25))))
                If j < array_size(ws) Then
                    s.Append(ws(CInt(j)).first)
                    r.emplace_back(New lexer.word(ws(CInt(j)).first, ws(CInt(j)).second))
                    last_is_unknown = False
                Else
                    Dim u As String = generate_unknown_word(ws)
                    s.Append(u)
                    r.emplace_back(lexer.word.unknown_word(u))
                    last_is_unknown = True
                End If
            Next
            r.emplace_back(lexer.word.end_word)
            o = Convert.ToString(s)
            Return r
        End Function

        Private Shared Function run_case(ByVal ws() As pair(Of String, UInt32),
                                         ByVal l As lexer) As Boolean
            assert(Not l Is Nothing)
            Dim exp As vector(Of lexer.word) = Nothing
            Dim s As String = Nothing
            exp = generate_sentense(ws, s)
            Dim r As vector(Of lexer.word) = Nothing
            assertion.is_true(l.parse(s, r))
            If assertion.is_not_null(r) Then
                assertion.equal(exp.size(), r.size())
                For i As UInt32 = 0 To max(exp.size(), r.size()) - uint32_1
                    If i >= exp.size() Then
                        assertion.is_true(False, r(i).type, ":", r(i).text)
                        Exit For
                    ElseIf i >= r.size() Then
                        assertion.is_true(False, exp(i).type, ":", exp(i).text)
                        Exit For
                    ElseIf Not assertion.equal(exp(i).type, r(i).type, exp(i).text, " - ", r(i).text) OrElse
                           Not assertion.equal(exp(i).text, r(i).text, exp(i).type, " - ", r(i).type) Then
                        Exit For
                    End If
                Next
            End If
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Dim l As New lexer(False, False)
            Dim ws() As pair(Of String, UInt32) = Nothing
            ws = words()
            assert(Not isemptyarray(ws))
            assertion.is_true(l.define(ws))
            For i As Int32 = 0 To 10 - 1
                If Not run_case(ws, l) Then
                    Return False
                End If
            Next

            Dim null_out As vector(Of lexer.word) = Nothing
            assertion.is_false(l.parse("", null_out))
            assertion.is_null(null_out)
            assertion.is_false(l.parse(Nothing, null_out))
            assertion.is_null(null_out)

            Dim sentinel As vector(Of lexer.word) = vector.emplace_of(lexer.word.end_word)
            Dim existing As vector(Of lexer.word) = sentinel
            assertion.is_false(l.parse("", existing))
            assertion.reference_equal(existing, sentinel)
            assertion.equal(existing.size(), uint32_1)
            assertion.is_false(l.parse(Nothing, existing))
            assertion.reference_equal(existing, sentinel)
            assertion.equal(existing.size(), uint32_1)
            Return True
        End Function
    End Class
End Class
