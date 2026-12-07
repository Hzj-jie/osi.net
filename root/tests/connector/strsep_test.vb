
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class strsep_test
    <test>
    Private Shared Sub strsep_and_strrsep_split_and_preserve_outputs_on_miss()
        Dim f As String = Nothing
        Dim s As String = Nothing

        assertion.is_true("a=b=c".strsep(f, s, "="))
        assertion.equal(f, "a")
        assertion.equal(s, "b=c")

        assertion.is_true("a::b::c".strsep(f, s, "::"))
        assertion.equal(f, "a")
        assertion.equal(s, "b::c")

        assertion.is_true("=abc".strsep(f, s, "="))
        assertion.is_null(f)
        assertion.equal(s, "abc")

        assertion.is_true("abc=".strsep(f, s, "="))
        assertion.equal(f, "abc")
        assertion.equal(s, "")

        assertion.is_true("a=b=c".strrsep(f, s, "="))
        assertion.equal(f, "a=b")
        assertion.equal(s, "c")

        assertion.is_true("a::b::c".strrsep(f, s, "::"))
        assertion.equal(f, "a::b")
        assertion.equal(s, "c")

        assertion.is_false("aSEPbc".strsep(f, s, "sep"))
        assertion.is_true("aSEPbc".strsep(f, s, "sep", case_sensitive:=False))
        assertion.equal(f, "a")
        assertion.equal(s, "bc")

        assertion.is_false("aSEPbcSEPd".strrsep(f, s, "sep"))
        assertion.is_true("aSEPbcSEPd".strrsep(f, s, "sep", case_sensitive:=False))
        assertion.equal(f, "aSEPbc")
        assertion.equal(s, "d")

        Dim alias_f As String = "left=right"
        assertion.is_true(alias_f.strsep(alias_f, s, "="))
        assertion.equal(alias_f, "left")
        assertion.equal(s, "right")

        Dim alias_s As String = "one,two,three"
        Dim parts As New System.Collections.Generic.List(Of String)()
        While alias_s.strsep(f, alias_s, ",")
            parts.Add(f)
        End While
        parts.Add(alias_s)
        assertion.array_equal(parts.ToArray(), New String() {"one", "two", "three"})

        f = "keep_f"
        s = "keep_s"
        assertion.is_false("abcdef".strsep(f, s, "="))
        assertion.equal(f, "keep_f")
        assertion.equal(s, "keep_s")
        assertion.is_false("abcdef".strrsep(f, s, "="))
        assertion.equal(f, "keep_f")
        assertion.equal(s, "keep_s")
    End Sub

    <test>
    Private Shared Sub empty_or_null_input_or_separator_returns_false_without_mutating_outputs()
        Dim cases() As pair(Of String, String) = {
            pair.emplace_of("abc", ""),
            pair.emplace_of("abc", CType(Nothing, String)),
            pair.emplace_of("", ""),
            pair.emplace_of("", CType(Nothing, String)),
            pair.emplace_of(CType(Nothing, String), ""),
            pair.emplace_of(CType(Nothing, String), CType(Nothing, String)),
            pair.emplace_of("", "="),
            pair.emplace_of(CType(Nothing, String), "=")
        }
        For Each c As pair(Of String, String) In cases
            Dim f As String = "sentinel_f"
            Dim s As String = "sentinel_s"
            assertion.is_false(c.first.strsep(f, s, c.second))
            assertion.equal(f, "sentinel_f")
            assertion.equal(s, "sentinel_s")
            assertion.is_false(c.first.strrsep(f, s, c.second))
            assertion.equal(f, "sentinel_f")
            assertion.equal(s, "sentinel_s")
        Next
    End Sub

    <test>
    Private Shared Sub predicate_callback_overload_handles_empty_no_sep_and_boundary_seps()
        Dim spans As New System.Collections.Generic.List(Of String)()
        Dim collect As Action(Of UInt32, UInt32) = Sub(ByVal l As UInt32, ByVal r As UInt32)
                                                       spans.Add(strcat(l, ":", r))
                                                   End Sub
        Dim is_comma As Func(Of Char, Boolean) = Function(ByVal ch As Char) As Boolean
                                                     Return ch = ","c
                                                 End Function

        strsep(CType(Nothing, String), is_comma, collect)
        assertion.equal(spans.Count, 0)

        strsep("", is_comma, collect)
        assertion.equal(spans.Count, 0)

        strsep("abc", is_comma, collect)
        assertion.array_equal(spans.ToArray(), New String() {"0:3"})

        spans.Clear()
        strsep("a,bc,d", is_comma, collect)
        assertion.array_equal(spans.ToArray(), New String() {"0:1", "2:4", "5:6"})

        spans.Clear()
        strsep(",a,,b,", is_comma, collect)
        assertion.array_equal(spans.ToArray(), New String() {"0:0", "1:2", "3:3", "4:5", "6:6"})
    End Sub

    Private Sub New()
    End Sub
End Class
