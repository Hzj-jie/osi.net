
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class strcat_test
    <test>
    Private Shared Sub strncat_and_strrncat_handle_empty_and_nonpositive_counts()
        Dim s As String = "abc"
        assertion.equal(s.strncat("", 3), "abc")
        assertion.equal(s, "abc")
        assertion.equal(s.strncat(Nothing, 3), "abc")
        assertion.equal(s, "abc")
        assertion.equal(s.strncat("x", 0), "abc")
        assertion.equal(s.strncat("x", -1), "abc")
        assertion.equal(s.strncat("xy", 0), "abc")
        assertion.equal(s.strncat("xy", -2), "abc")
        assertion.equal(s.strncat("x", 3), "abcxxx")
        assertion.equal(s, "abcxxx")
        assertion.equal(s.strncat("yz", 2), "abcxxxyzyz")
        assertion.equal(s, "abcxxxyzyz")

        Dim r As String = "abc"
        assertion.equal(r.strrncat("", 3), "abc")
        assertion.equal(r.strrncat(Nothing, 3), "abc")
        assertion.equal(r.strrncat("x", 0), "abc")
        assertion.equal(r.strrncat("x", -1), "abc")
        assertion.equal(r.strrncat("xy", -1), "abc")
        assertion.equal(r.strrncat("x", 2), "xxabc")
        assertion.equal(r, "xxabc")
        assertion.equal(r.strrncat("yz", 2), "yzyzxxabc")
        assertion.equal(r, "yzyzxxabc")
    End Sub

    <test>
    Private Shared Sub strjoin_handles_start_past_array_end()
        Dim vs() As String = {"a", "b", "c"}
        assertion.equal(strjoin(",", vs, 0, 3), "a,b,c")
        assertion.equal(strjoin(",", vs, 1, 10), "b,c")
        assertion.equal(strjoin(",", vs, 3, 1), "")
        assertion.is_null(strjoin(",", vs, 4, 1))
        assertion.is_null(strjoin(",", vs, 4))
        assertion.is_null(strjoin(",", vs, -1, 1))
        assertion.is_null(strjoin(",", vs, 0, -1))
    End Sub

    <test>
    Private Shared Sub str_repeat_updates_byref_for_zero_count()
        Dim s As String = "abc"
        assertion.equal(s.str_repeat(0UI), "")
        assertion.equal(s, "")

        Dim n As String = Nothing
        assertion.equal(n.str_repeat(0UI), "")
        assertion.equal(n, "")

        Dim one As String = "abc"
        assertion.equal(one.str_repeat(1UI), "abc")
        assertion.equal(one, "abc")

        Dim many As String = "ab"
        assertion.equal(many.str_repeat(3UI), "ababab")
        assertion.equal(many, "ababab")
    End Sub

    <test>
    Private Shared Sub strjoin_enumerable_preserves_empty_leading_elements()
        assertion.equal(strjoin(",", DirectCast(New List(Of String) From {"", "a", "b"}, IEnumerable(Of String))), ",a,b")
        assertion.equal(strjoin(",", DirectCast(New List(Of String) From {Nothing, "a"}, IEnumerable(Of String))), ",a")
        assertion.equal(strjoin(",", DirectCast(New List(Of String) From {"", "", ""}, IEnumerable(Of String))), ",,")
        assertion.equal(strjoin(",", DirectCast(New List(Of String) From {""}, IEnumerable(Of String))), "")
        assertion.equal(strjoin(",", DirectCast(New List(Of String)(), IEnumerable(Of String))), "")
        assertion.equal(strjoin(",", DirectCast(Nothing, IEnumerable(Of String))), "")
        assertion.equal(strjoin(",", DirectCast(New List(Of String) From {"a", "", "b"}, IEnumerable(Of String))), "a,,b")
        assertion.equal(strjoin(",", DirectCast(New List(Of String) From {"a", "b", "c"}, IEnumerable(Of String))), "a,b,c")
    End Sub

    Private Sub New()
    End Sub
End Class
