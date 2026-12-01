
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class map_test3
    <test>
    Private Shared Sub map_can_store_null()
        Dim m As map(Of String, String) = map.of(pair.of(default_str, "ABC"),
                   pair.of("bcd", default_str),
                   pair.of("abc", "def"),
                   pair.of(default_str, default_str))
        assertion.equal(m.size(), CUInt(3))
        assertion.not_equal(m.find(default_str), m.end())
        assertion.equal((+m.find(default_str)).first, default_str)
        assertion.equal((+m.find(default_str)).second, "ABC")
        assertion.equal((+m.find("bcd")).second, default_str)
        assertion.equal((+m.find("abc")).second, "def")
    End Sub

    <test>
    Private Shared Sub map_can_find_null()
        Dim m As map(Of String, String) = map.of(pair.of("bcd", "def"), pair.of("abc", "def"))
        assertion.equal(m.size(), CUInt(2))
        assertion.equal(m.find(default_str), m.end())
    End Sub

    <test>
    Private Shared Sub empty_maps_equals_contract()
        Dim m1 As New map(Of String, Int32)()
        Dim m2 As New map(Of String, Int32)()
        Dim m3 As New map(Of String, Int32)()
        m3("a") = 1
        assertion.is_false(m1.Equals(direct_cast(Of map(Of String, Int32))(Nothing)))
        assertion.is_false(m1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(m1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(m1.Equals(m2))
        assertion.is_true(m1.Equals(direct_cast(Of Object)(m2)))
        assertion.is_false(m1.Equals(m3))
        assertion.is_false(m3.Equals(m1))
        assertion.is_false(m3.Equals(direct_cast(Of map(Of String, Int32))(Nothing)))
        assertion.is_false(m3.Equals(direct_cast(Of Object)("x")))

        Dim bm1 As New bmap(Of String, Int32)()
        Dim bm2 As New bmap(Of String, Int32)()
        assertion.is_false(bm1.Equals(direct_cast(Of bmap(Of String, Int32))(Nothing)))
        assertion.is_false(bm1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(bm1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(bm1.Equals(bm2))

        Dim om1 As New omap(Of String, Int32)()
        Dim om2 As New omap(Of String, Int32)()
        assertion.is_false(om1.Equals(direct_cast(Of omap(Of String, Int32))(Nothing)))
        assertion.is_false(om1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(om1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(om1.Equals(om2))

        Dim sm1 As New smap(Of String, Int32)()
        Dim sm2 As New smap(Of String, Int32)()
        assertion.is_false(sm1.Equals(direct_cast(Of smap(Of String, Int32))(Nothing)))
        assertion.is_false(sm1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(sm1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(sm1.Equals(sm2))

        Dim um1 As New unordered_map(Of String, Int32)()
        Dim um2 As New unordered_map(Of String, Int32)()
        assertion.is_false(um1.Equals(direct_cast(Of unordered_map(Of String, Int32))(Nothing)))
        assertion.is_false(um1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(um1.Equals(direct_cast(Of Object)("x")))
        assertion.is_true(um1.Equals(um2))
    End Sub

    <test>
    Private Shared Sub cloned_maps_do_not_share_entry_values()
        Dim m1 As New map(Of String, Int32)()
        m1("a") = 1
        m1("b") = 2
        Dim m2 As map(Of String, Int32) = m1.clone()
        m2("a") = 99
        assertion.equal(m1("a"), 1)
        assertion.equal(m1("b"), 2)
        assertion.equal(m2("a"), 99)
        assertion.equal(m2("b"), 2)

        Dim bm1 As New bmap(Of String, Int32)()
        bm1("a") = 1
        bm1("b") = 2
        Dim bm2 As bmap(Of String, Int32) = bm1.clone()
        bm2("a") = 99
        assertion.equal(bm1("a"), 1)
        assertion.equal(bm2("a"), 99)

        Dim om1 As New omap(Of String, Int32)()
        om1("a") = 1
        om1("b") = 2
        Dim om2 As omap(Of String, Int32) = om1.clone()
        om2("a") = 99
        assertion.equal(om1("a"), 1)
        assertion.equal(om2("a"), 99)

        Dim sm1 As New smap(Of String, Int32)()
        sm1("a") = 1
        sm1("b") = 2
        Dim sm2 As smap(Of String, Int32) = sm1.clone()
        sm2("a") = 99
        assertion.equal(sm1("a"), 1)
        assertion.equal(sm2("a"), 99)

        Dim nested1 As New map(Of String, vector(Of Int32))()
        nested1("v").emplace_back(1)
        Dim nested2 As map(Of String, vector(Of Int32)) = nested1.clone()
        nested2("v").emplace_back(2)
        assertion.equal(nested1("v").size(), 1UI)
        assertion.equal(nested2("v").size(), 2UI)
    End Sub

    <test>
    Private Shared Sub swap_preserves_size_and_allows_erase()
        Dim m1 As New map(Of Int32, String)()
        m1(1) = "one"
        m1(2) = "two"
        Dim m2 As New map(Of Int32, String)()

        assertion.is_false(map.swap(m1, DirectCast(Nothing, map(Of Int32, String))))
        assertion.is_true(map.swap(m1, m2))
        assertion.equal(m1.size(), 0UI)
        assertion.is_true(m1.empty())
        assertion.equal(m2.size(), 2UI)
        assertion.is_false(m2.empty())
        assertion.equal(m2(1), "one")
        assertion.equal(m2(2), "two")
        assertion.is_true(m2.erase(1))
        assertion.is_true(m2.erase(2))
        assertion.equal(m2.size(), 0UI)
        assertion.is_true(m2.empty())

        Dim bm1 As New bmap(Of Int32, Int32)()
        bm1(10) = 100
        bm1(20) = 200
        bm1(30) = 300
        Dim bm2 As New bmap(Of Int32, Int32)()
        bm2(40) = 400
        assertion.is_true(bmap(Of Int32, Int32).swap(bm1, bm2))
        assertion.equal(bm1.size(), 1UI)
        assertion.equal(bm1(40), 400)
        assertion.equal(bm2.size(), 3UI)
        assertion.is_true(bm2.erase(10))
        assertion.is_true(bm2.erase(20))
        assertion.is_true(bm2.erase(30))
        assertion.equal(bm2.size(), 0UI)

        Dim om1 As New omap(Of Int32, Int32)()
        om1(1) = 1
        Dim om2 As New omap(Of Int32, Int32)()
        assertion.is_true(omap(Of Int32, Int32).swap(om1, om2))
        assertion.equal(om1.size(), 0UI)
        assertion.equal(om2.size(), 1UI)
        assertion.is_true(om2.erase(1))
        assertion.equal(om2.size(), 0UI)

        Dim sm1 As New smap(Of Int32, Int32)()
        sm1(1) = 1
        Dim sm2 As New smap(Of Int32, Int32)()
        assertion.is_true(smap(Of Int32, Int32).swap(sm1, sm2))
        assertion.equal(sm1.size(), 0UI)
        assertion.equal(sm2.size(), 1UI)
        assertion.is_true(sm2.erase(1))
        assertion.equal(sm2.size(), 0UI)
    End Sub

    Private Sub New()
    End Sub
End Class
