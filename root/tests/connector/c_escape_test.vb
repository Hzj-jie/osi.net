
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public NotInheritable Class c_escape_test
    Inherits multithreading_case_wrapper

    Public Sub New()
        MyBase.New(chained(New c_escape_predefined_case(),
                           repeat(New c_escape_case(), 16 * 1024),
                           repeat(New c_hex_escape_case(), 16 * 1024)),
                   2)
    End Sub

    Private NotInheritable Class c_escape_predefined_case
        Inherits [case]

        Private Shared ReadOnly failed() As String = {"\",
                                                      "\c",
                                                      "\uxxxx",
                                                      "\u123",
                                                      "\u123x",
                                                      "\Uxxxxxxxx",
                                                      "\U1234567",
                                                      "\U123",
                                                      "\U1234567X"}

        Private Shared ReadOnly mapping(,) As String = {
            {"abc", "abc"},
            {"\x2C", ","},
            {"\x5D", "]"},
            {"\""\'", """'"},
            {"", ""},
            {"\ufeff", Convert.ToChar(65279)},
            {"\uFEFF", Convert.ToChar(65279)},
            {"\ufffe", Convert.ToChar(65534)},
            {"\uFFFE", Convert.ToChar(65534)},
            {"that\'s a sentence. usually we are using \\ as an escape character.",
             "that's a sentence. usually we are using \ as an escape character."}}

        Public Overrides Function run() As Boolean
            For i As Int32 = 0 To array_size_i(failed) - 1
                Dim s As String = Nothing
                assertion.is_false(failed(i).c_unescape(s), failed(i))
            Next

            For i As Int32 = 0 To array_size_i(mapping) - 1
                Dim escaped As String = Nothing
                Dim unescaped As String = Nothing
                escaped = mapping(i, 0)
                assertion.is_true(escaped.c_unescape(unescaped))
                assertion.is_not_null(unescaped)
                assertion.equal(unescaped, mapping(i, 1))

                unescaped = mapping(i, 1)
                assertion.is_true(unescaped.c_escape(escaped))
                assertion.is_not_null(escaped)
                If escaped <> mapping(i, 0) Then
                    assertion.equal(escaped, mapping(i, 1))
                End If
                If escaped <> mapping(i, 1) Then
                    assertion.equal(escaped, mapping(i, 0))
                End If
            Next

            Dim sb As New StringBuilder("____")
            assertion.is_true("xx\n".c_unescape(CUInt(2), sb))
            assertion.equal(sb(0), character.newline)
            assertion.is_false("xx".c_unescape(CUInt(3), sb))
            Dim buff_start As UInt32 = CUInt(5)
            assertion.is_false("xx".c_escape(CUInt(0), sb, buff_start))
            Dim out_s As String = Nothing
            assertion.is_false("xx".c_escape(uint32_1, max_uint32, out_s))
            assertion.is_false("xx".c_unescape(uint32_1, max_uint32, out_s))
            buff_start = uint32_1
            assertion.is_false("xx".c_escape(uint32_1, max_uint32, sb, buff_start, uint32_2))
            assertion.is_false("xx".c_escape(uint32_0, uint32_1, sb, buff_start, max_uint32))
            assertion.is_false("xx".c_unescape(uint32_1, max_uint32, sb, buff_start, uint32_2))
            assertion.is_false("xx".c_unescape(uint32_0, uint32_1, sb, buff_start, max_uint32))

            assertion.is_false("\u0041".c_unescape(uint32_0, CUInt(2), out_s))
            assertion.is_false("\u0041".c_unescape(uint32_0, CUInt(4), out_s))
            assertion.is_false("\u0041".c_unescape(uint32_0, CUInt(5), out_s))
            assertion.is_false("\U00000041".c_unescape(uint32_0, CUInt(6), out_s))
            assertion.is_false("\U00000041".c_unescape(uint32_0, CUInt(9), out_s))
            assertion.is_false("\x41".c_unescape(uint32_0, CUInt(2), out_s))
            assertion.is_false("\x41".c_unescape(uint32_0, CUInt(3), out_s))

            assertion.is_true("\u0041xx".c_unescape(uint32_0, CUInt(6), out_s))
            assertion.equal(out_s, "A")
            assertion.is_true("zz\u0041xx".c_unescape(uint32_2, CUInt(6), out_s))
            assertion.equal(out_s, "A")
            assertion.is_true("\U00000041xx".c_unescape(uint32_0, CUInt(10), out_s))
            assertion.equal(out_s, "A")
            assertion.is_true("zz\U00000041xx".c_unescape(uint32_2, CUInt(10), out_s))
            assertion.equal(out_s, "A")
            assertion.is_true("\x41xx".c_unescape(uint32_0, CUInt(4), out_s))
            assertion.equal(out_s, "A")
            assertion.is_true("zz\x41xx".c_unescape(uint32_2, CUInt(4), out_s))
            assertion.equal(out_s, "A")

            Dim buf As New StringBuilder("____")
            Dim pos As UInt32 = uint32_1
            assertion.is_false("ab".c_escape(CUInt(3), uint32_0, buf, pos, uint32_1))
            assertion.equal(pos, uint32_1)
            pos = CUInt(5)
            assertion.is_false("ab".c_escape(uint32_0, uint32_0, buf, pos, uint32_0))
            assertion.equal(pos, CUInt(5))
            pos = uint32_2
            assertion.is_false("ab".c_escape(uint32_0, uint32_0, buf, pos, CUInt(3)))
            assertion.equal(pos, uint32_2)
            assertion.is_true("ab".c_escape(uint32_2, uint32_0, buf, pos, uint32_2))
            assertion.equal(pos, uint32_2)

            pos = uint32_1
            assertion.is_false("ab".c_unescape(CUInt(3), uint32_0, buf, pos, uint32_1))
            assertion.equal(pos, uint32_1)
            pos = CUInt(5)
            assertion.is_false("ab".c_unescape(uint32_0, uint32_0, buf, pos, uint32_0))
            assertion.equal(pos, CUInt(5))
            pos = uint32_2
            assertion.is_false("ab".c_unescape(uint32_0, uint32_0, buf, pos, CUInt(3)))
            assertion.equal(pos, uint32_2)
            assertion.is_true("ab".c_unescape(uint32_2, uint32_0, buf, pos, uint32_2))
            assertion.equal(pos, uint32_2)

            pos = uint32_1
            assertion.is_false("abc".c_escape(uint32_0, CUInt(3), buf, pos, uint32_2))
            assertion.equal(pos, uint32_1)
            pos = uint32_1
            assertion.is_false(("a" & character.newline).c_escape(uint32_0, uint32_2, buf, pos, uint32_2))
            assertion.equal(pos, uint32_1)

            pos = uint32_1
            assertion.is_false("abc".c_unescape(uint32_0, CUInt(3), buf, pos, uint32_2))
            assertion.equal(pos, uint32_1)
            pos = uint32_1
            assertion.is_false("ab\q".c_unescape(uint32_0, CUInt(4), buf, pos, CUInt(3)))
            assertion.equal(pos, uint32_1)

            For Each bad_u As String In {"\U00010041", "\U12340041", "\UFFFFFFFF", "a\U00010041"}
                assertion.is_false(bad_u.c_unescape(out_s), bad_u)
                pos = uint32_1
                assertion.is_false(bad_u.c_unescape(uint32_0, strlen(bad_u), buf, pos, CUInt(3)), bad_u)
                assertion.equal(pos, uint32_1, bad_u)
            Next
            assertion.is_true("\U00000041".c_unescape(out_s))
            assertion.equal(out_s, "A")
            assertion.is_true("\U0000FEFF".c_unescape(out_s))
            assertion.equal(out_s, Convert.ToString(Convert.ToChar(&HFEFF)))
            Return True
        End Function
    End Class

    Private NotInheritable Class c_escape_case
        Inherits [case]

        Private Shared ReadOnly should_not_contains() As Char = {character.alert,
                                                                 character.feed,
                                                                 character.return,
                                                                 character.vtab,
                                                                 character.tab,
                                                                 character.newline,
                                                                 character.backspace,
                                                                 character.null}

        Public Overrides Function run() As Boolean
            Dim s As String = rnd_chars(rnd_int(max_uint8, max_uint16))
            Dim escaped As String = Nothing
            assertion.is_true(s.c_escape(escaped))
            assertion.is_not_null(escaped)
            For i As Int32 = 0 To array_size_i(should_not_contains) - 1
                assertion.is_false(escaped.Contains(should_not_contains(i)))
            Next
            Dim unescaped As String = Nothing
            assertion.is_true(escaped.c_unescape(unescaped))
            assertion.is_not_null(unescaped)
            If Not assertion.equal(unescaped, s) Then
                For i As Int32 = 0 To min(strlen_i(unescaped), strlen_i(s)) - 1
                    'debug
                    If Not assertion.equal(unescaped(i), s(i), unescaped(i), " <> ", s(i)) Then
                        Exit For
                    End If
                Next
            End If
            Return True
        End Function
    End Class

    Private NotInheritable Class c_hex_escape_case
        Inherits [case]

        Public Overrides Function run() As Boolean
            Dim c As Char = rnd_char()
            assertion.equal(c.c_hex_escape().c_unescape(), c)
            If c.extended_ascii() Then
                assertion.equal(c.c_hex_escape().Length(), 4)
            Else
                assertion.equal(c.c_hex_escape().Length(), 6)
            End If
            Return True
        End Function
    End Class
End Class
