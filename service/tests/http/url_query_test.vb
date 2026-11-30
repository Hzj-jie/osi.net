
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class url_query_test
    <test>
    Private Shared Sub parse_valid_and_empty_key_queries()
        Dim r As map(Of String, vector(Of String)) = Nothing
        assertion.is_true(url_query.parse("a=1&b=2&flag", r))
        assertion.equal(r("a")(0), "1")
        assertion.equal(r("b")(0), "2")
        assertion.is_null(r("flag")(0))

        Dim bad1 As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(url_query.parse("=val", bad1))

        Dim bad2 As map(Of String, vector(Of String)) = Nothing
        assertion.is_false(url_query.parse("a=1&=2", bad2))
    End Sub

    Private Sub New()
    End Sub
End Class
