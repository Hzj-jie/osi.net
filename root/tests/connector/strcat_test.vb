
Option Explicit On
Option Infer Off
Option Strict On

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

    Private Sub New()
    End Sub
End Class
