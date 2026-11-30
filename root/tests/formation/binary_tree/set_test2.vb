
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class set_test2
    <test>
    Private Shared Sub set_can_store_null()
        Dim s As [set](Of String) = [set].of("abc", "bcd", Nothing, Nothing, Nothing, "DEF")
        assertion.equal(s.size(), CUInt(4))
        assertion.not_equal(s.find(Nothing), s.end())
        assertion.not_equal(s.find("abc"), s.end())
        assertion.not_equal(s.find("bcd"), s.end())
        assertion.not_equal(s.find("DEF"), s.end())
        assertion.equal(s.find("???"), s.end())
    End Sub

    <test>
    Private Shared Sub set_can_find_null()
        Dim s As [set](Of String) = [set].of("a", "b", "c")
        assertion.equal(s.find(Nothing), s.end())
        assertion.not_equal(s.find("a"), s.end())
    End Sub

    <test>
    Private Shared Sub empty_sets_equals_contract()
        Dim s1 As New [set](Of String)()
        Dim s2 As New [set](Of String)()
        Dim s3 As [set](Of String) = [set].of("a")
        assertion.is_false(s1.Equals(direct_cast(Of [set](Of String))(Nothing)))
        assertion.is_false(s1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(s1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(s1.Equals(s2))
        assertion.is_true(s1.Equals(direct_cast(Of Object)(s2)))
        assertion.is_false(s1.Equals(s3))
        assertion.is_false(s3.Equals(s1))
        assertion.is_false(s3.Equals(direct_cast(Of [set](Of String))(Nothing)))
        assertion.is_false(s3.Equals(direct_cast(Of Object)("x")))

        Dim bs1 As New bset(Of String)()
        Dim bs2 As New bset(Of String)()
        assertion.is_false(bs1.Equals(direct_cast(Of bset(Of String))(Nothing)))
        assertion.is_false(bs1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(bs1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(bs1.Equals(bs2))

        Dim us1 As New unordered_set(Of String)()
        Dim us2 As New unordered_set(Of String)()
        assertion.is_false(us1.Equals(direct_cast(Of unordered_set(Of String))(Nothing)))
        assertion.is_false(us1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(us1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(us1.Equals(us2))
    End Sub

    Private Sub New()
    End Sub
End Class
