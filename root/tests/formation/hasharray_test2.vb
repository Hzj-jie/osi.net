
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class hasharray_test2
    <test>
    Private Shared Sub should_shrink()
        Dim h As hasharray(Of Int32) = New hasharray(Of Int32)()
        For i As Int32 = 0 To 1000
            h.emplace(i)
        Next
        For i As Int32 = 0 To 1000
            assertion.equal(h.erase(i), uint32_1)
        Next
        assertion.is_true(h.shrink_to_fit())
    End Sub

    <test>
    Private Shared Sub should_not_shrink()
        Dim h As hasharray(Of String) = New hasharray(Of String)()
        For i As Int32 = 0 To 1000
            h.emplace(guid_str())
        Next
        assertion.is_false(h.shrink_to_fit())
    End Sub

    <test>
    Private Shared Sub move_transfers_elements_and_leaves_source_reusable()
        assertion.is_null(hasharray(Of Int32).move(Nothing))

        Dim h As New hasharray(Of Int32)()
        For i As Int32 = 0 To 199
            assertion.is_true(h.emplace(i).second)
        Next
        Dim moved_h As hasharray(Of Int32) = hasharray(Of Int32).move(h)
        assertion.is_not_null(moved_h)
        assertion.equal(moved_h.size(), CUInt(200))
        For i As Int32 = 0 To 199
            assertion.not_equal(moved_h.find(i), moved_h.end())
        Next
        assertion.is_true(h.empty())
        assertion.equal(h.find(0), h.end())
        assertion.is_true(h.emplace(999).second)
        assertion.equal(h.size(), uint32_1)
        assertion.not_equal(h.find(999), h.end())
        assertion.equal(moved_h.find(999), moved_h.end())

        Dim mh As New multi_hasharray(Of Int32)()
        mh.emplace(1)
        mh.emplace(1)
        mh.emplace(2)
        Dim moved_mh As multi_hasharray(Of Int32) = multi_hasharray(Of Int32).move(mh)
        assertion.equal(moved_mh.size(), CUInt(3))
        assertion.is_true(mh.empty())
        mh.emplace(7)
        assertion.equal(mh.size(), uint32_1)
        assertion.equal(moved_mh.find(7), moved_mh.end())

        Dim s As New unordered_set(Of String)()
        assertion.is_true(s.emplace("a").second)
        assertion.is_true(s.emplace("b").second)
        assertion.is_true(s.emplace("c").second)
        Dim moved_s As unordered_set(Of String) = unordered_set(Of String).move(s)
        assertion.equal(moved_s.size(), CUInt(3))
        assertion.not_equal(moved_s.find("a"), moved_s.end())
        assertion.not_equal(moved_s.find("b"), moved_s.end())
        assertion.not_equal(moved_s.find("c"), moved_s.end())
        assertion.is_true(s.empty())
        assertion.is_true(s.emplace("z").second)
        assertion.equal(s.size(), uint32_1)
        assertion.equal(moved_s.find("z"), moved_s.end())

        Dim mp As New unordered_map(Of String, Int32)()
        assertion.is_true(mp.emplace("k1", 10).second)
        assertion.is_true(mp.emplace("k2", 20).second)
        Dim moved_mp As unordered_map(Of String, Int32) = unordered_map(Of String, Int32).move(mp)
        assertion.equal(moved_mp.size(), uint32_2)
        assertion.equal(moved_mp("k1"), 10)
        assertion.equal(moved_mp("k2"), 20)
        assertion.is_true(mp.empty())
        assertion.is_true(mp.emplace("k3", 30).second)
        assertion.equal(mp.size(), uint32_1)
        assertion.equal(mp("k3"), 30)
        assertion.equal(moved_mp.find("k3"), moved_mp.end())
    End Sub

    Private Sub New()
    End Sub
End Class
