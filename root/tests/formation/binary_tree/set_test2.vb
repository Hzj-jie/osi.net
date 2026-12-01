
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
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

    <test>
    Private Shared Sub swap_preserves_size_and_allows_erase()
        Dim s1 As [set](Of Int32) = [set].of(1, 2)
        Dim s2 As New [set](Of Int32)()
        assertion.is_false([set](Of Int32).swap(s1, Nothing))
        assertion.is_true([set](Of Int32).swap(s1, s2))
        assertion.equal(s1.size(), 0UI)
        assertion.is_true(s1.empty())
        assertion.equal(s2.size(), 2UI)
        assertion.is_false(s2.empty())
        assertion.not_equal(s2.find(1), s2.end())
        assertion.not_equal(s2.find(2), s2.end())
        assertion.is_true(s2.erase(1))
        assertion.is_true(s2.erase(2))
        assertion.equal(s2.size(), 0UI)
        assertion.is_true(s2.empty())

        Dim bs1 As New bset(Of Int32)()
        bs1.emplace(10)
        bs1.emplace(20)
        bs1.emplace(30)
        Dim bs2 As New bset(Of Int32)()
        bs2.emplace(40)
        assertion.is_true(bset(Of Int32).swap(bs1, bs2))
        assertion.equal(bs1.size(), 1UI)
        assertion.not_equal(bs1.find(40), bs1.end())
        assertion.equal(bs2.size(), 3UI)
        assertion.is_true(bs2.erase(10))
        assertion.is_true(bs2.erase(20))
        assertion.is_true(bs2.erase(30))
        assertion.equal(bs2.size(), 0UI)
    End Sub

    <test>
    Private Shared Sub get_hash_code_matches_equality_and_hash_lookup()
        Dim s1 As [set](Of Int32) = [set].of(1, 2, 3)
        Dim s2 As [set](Of Int32) = [set].of(3, 2, 1)
        assertion.is_true(s1.Equals(s2))
        assertion.equal(s1.GetHashCode(), s2.GetHashCode())
        assertion.equal((New [set](Of Int32)()).GetHashCode(), (New [set](Of Int32)()).GetHashCode())

        Dim outer_set As New unordered_set(Of [set](Of Int32))()
        assertion.is_true(outer_set.insert(s1).second)
        assertion.not_equal(outer_set.find(s2), outer_set.end())
        Dim outer_map As New unordered_map(Of [set](Of Int32), String)()
        outer_map(s1) = "hit"
        assertion.not_equal(outer_map.find(s2), outer_map.end())
        assertion.equal(outer_map(s2), "hit")
        Dim hs As New HashSet(Of [set](Of Int32))()
        assertion.is_true(hs.Add(s1))
        assertion.is_true(hs.Contains(s2))
        Dim dict As New Dictionary(Of [set](Of Int32), String)()
        dict(s1) = "ok"
        assertion.is_true(dict.ContainsKey(s2))
        assertion.equal(dict(s2), "ok")

        Dim bs1 As New bset(Of Int32)()
        bs1.emplace(1)
        bs1.emplace(2)
        bs1.emplace(3)
        Dim bs2 As New bset(Of Int32)()
        bs2.emplace(3)
        bs2.emplace(2)
        bs2.emplace(1)
        assertion.is_true(bs1.Equals(bs2))
        assertion.equal(bs1.GetHashCode(), bs2.GetHashCode())

        Dim us1 As New unordered_set(Of Int32)()
        us1.emplace(1)
        us1.emplace(2)
        us1.emplace(3)
        Dim us2 As New unordered_set(Of Int32)()
        us2.emplace(3)
        us2.emplace(2)
        us2.emplace(1)
        assertion.is_true(us1.Equals(us2))
        assertion.equal(us1.GetHashCode(), us2.GetHashCode())

        Dim ns1 As [set](Of String) = [set].of(Nothing, "a", "b")
        Dim ns2 As [set](Of String) = [set].of("b", "a", Nothing)
        assertion.is_true(ns1.Equals(ns2))
        assertion.equal(ns1.GetHashCode(), ns2.GetHashCode())

        Dim uns1 As New unordered_set(Of String)()
        uns1.emplace(Nothing)
        uns1.emplace("a")
        Dim uns2 As New unordered_set(Of String)()
        uns2.emplace("a")
        uns2.emplace(Nothing)
        assertion.is_true(uns1.Equals(uns2))
        assertion.equal(uns1.GetHashCode(), uns2.GetHashCode())
    End Sub

    Private Sub New()
    End Sub
End Class
