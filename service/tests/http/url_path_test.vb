
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class url_path_test
    <test>
    Private Shared Sub parse_root_and_segments()
        Dim v As vector(Of String) = Nothing
        assertion.is_true(url_path.parse("/", v))
        assertion.is_not_null(v)
        assertion.is_true(v.empty())

        assertion.is_true(url_path.parse("///", v))
        assertion.is_not_null(v)
        assertion.is_true(v.empty())

        assertion.is_true(url_path.parse("", v))
        assertion.is_not_null(v)
        assertion.is_true(v.empty())

        assertion.is_true(url_path.parse("/a/b/", v))
        assertion.equal(v.size(), CUInt(2))
        assertion.equal(v(0), "a")
        assertion.equal(v(1), "b")

        Dim null_v As vector(Of String) = Nothing
        assertion.is_false(url_path.parse(DirectCast(Nothing, HttpListenerRequest), null_v))
        assertion.is_null(null_v)
    End Sub
End Class
