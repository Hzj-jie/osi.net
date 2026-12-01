
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt

<attributes.test>
Public NotInheritable Class trie_unit_test
    <attributes.test>
    Private Shared Sub max_key_values_supported()
        Dim bt As New bytetrie(Of Int32)()
        Dim k() As Byte = {&HFF, &H0, &HFF}
        assertion.is_true(bt.emplace(k, 42).second)
        Dim bit As bytetrie(Of Int32).iterator = bt.find(k)
        assertion.not_equal(bit, bt.end())
        assertion.is_true((+bit).has_value)
        assertion.equal((+bit).value, 42)

        Dim ct As New chartrie(Of Int32)()
        Dim ck As String = ChrW(65535) + "a" + ChrW(65535)
        assertion.is_true(ct.emplace(ck, 99).second)
        Dim cit As chartrie(Of Int32).iterator = ct.find(ck)
        assertion.not_equal(cit, ct.end())
        assertion.is_true((+cit).has_value)
        assertion.equal((+cit).value, 99)
    End Sub

    <attributes.test>
    Private Shared Sub clone_copies_all_entries_independently()
        Dim t As New stringtrie(Of Int32)()
        assertion.is_true(t.emplace("", 1).second)
        assertion.is_true(t.emplace("abc", 2).second)
        assertion.is_true(t.emplace("abd", 3).second)

        Dim c As stringtrie(Of Int32) = direct_cast(Of stringtrie(Of Int32))(t.Clone())
        assertion.is_not_null(c)
        assertion.equal((+c.find("")).value, 1)
        assertion.equal((+c.find("abc")).value, 2)
        assertion.equal((+c.find("abd")).value, 3)

        assertion.is_true(c.erase("abc"))
        assertion.is_true(c.emplace("xyz", 4).second)
        assertion.is_true((+t.find("abc")).has_value)
        assertion.equal((+t.find("abc")).value, 2)
        assertion.equal(t.find("xyz"), t.end())
    End Sub

    <attributes.test>
    Private Shared Sub clear_clears_root_empty_key()
        Dim t As New stringtrie(Of Int32)()
        assertion.is_true(t.emplace("", 7).second)
        assertion.is_true((+t.find("")).has_value)
        assertion.equal((+t.find("")).value, 7)

        t.clear()
        assertion.is_false((+t.find("")).has_value)
        assertion.is_true(t.emplace("", 8).second)
        assertion.equal((+t.find("")).value, 8)
    End Sub

    <attributes.test>
    Private Shared Sub chartrie_first_returns_key_string()
        Dim t As New chartrie(Of Int32)()
        assertion.is_true(t.emplace("", 1).second)
        assertion.is_true(t.emplace("hello", 2).second)
        Dim high As String = ChrW(65535) + "z"
        assertion.is_true(t.emplace(high, 3).second)

        assertion.equal(chartrie(Of Int32).first(t.find("")), "")
        assertion.equal(chartrie(Of Int32).first(t.find("hello")), "hello")
        assertion.equal(chartrie(Of Int32).first(t.find(high)), high)
        assertion.is_null(chartrie(Of Int32).first(t.end()))
    End Sub

    <attributes.test>
    Private Shared Sub rbegin_and_reverse_iteration()
        Dim empty As New stringtrie(Of Int32)()
        assertion.equal(empty.rbegin(), empty.begin())
        assertion.equal(empty.rbegin() - 1, empty.rend())

        Dim t As New stringtrie(Of Int32)()
        Dim keys() As String = {"", "a", "ab", "ac", "b", "ba", "bc"}
        For i As Int32 = 0 To array_size_i(keys) - 1
            assertion.is_true(t.emplace(keys(i), i).second)
        Next

        assertion.equal(t.rbegin(), t.find("bc"))

        Dim forward As New vector(Of String)()
        Dim it As stringtrie(Of Int32).iterator = t.begin()
        While it <> t.end()
            If (+it).has_value Then
                forward.emplace_back(stringtrie(Of Int32).first(it))
            End If
            it += 1
        End While

        Dim backward As New vector(Of String)()
        it = t.rbegin()
        While it <> t.rend()
            If (+it).has_value Then
                backward.emplace_back(stringtrie(Of Int32).first(it))
            End If
            it -= 1
        End While

        assertion.equal(forward.size(), array_size(keys))
        assertion.equal(backward.size(), forward.size())
        For i As UInt32 = 0 To forward.size() - uint32_1
            assertion.equal(forward(i), keys(CInt(i)))
            assertion.equal(backward(i), forward(forward.size() - uint32_1 - i))
        Next
    End Sub

    <attributes.test>
    Private Shared Sub find_and_findfront_reject_out_of_bounds_start()
        Dim st As New stringtrie(Of Int32)()
        assertion.is_true(st.emplace("abc", 1).second)
        assertion.is_true(st.emplace("bc", 2).second)
        assertion.is_true(st.emplace(ChrW(&H3B1) + ChrW(&H3B2), 3).second)
        assertion.is_true(st.emplace(ChrW(&H3B2).ToString(), 4).second)
        Dim utf8 As String = ChrW(&H3B1) + ChrW(&H3B2)

        Dim st_hits As Int32 = 0
        Dim st_action As Action(Of stringtrie(Of Int32).node) = Sub(ByVal n As stringtrie(Of Int32).node)
                                                                    st_hits += 1
                                                                End Sub
        assertion.equal((+st.find("abc", CUInt(1))).value, 2)
        assertion.equal((+st.findfront("abc", CUInt(1), st_action)).value, 2)
        assertion.equal(st_hits, 1)
        assertion.equal((+st.find(utf8, CUInt(1))).value, 4)
        assertion.equal((+st.findfront(utf8, CUInt(1))).value, 4)

        assertion.not_equal(st.find("abc", CUInt(3)), st.end())
        assertion.is_false((+st.find("abc", CUInt(3))).has_value)
        st_hits = 0
        assertion.equal(st.findfront("abc", CUInt(3), st_action), st.end())
        assertion.equal(st_hits, 0)
        assertion.not_equal(st.find(utf8, CUInt(2)), st.end())
        assertion.is_false((+st.find(utf8, CUInt(2))).has_value)
        assertion.not_equal(st.find(DirectCast(Nothing, String), uint32_0), st.end())
        assertion.is_false((+st.find(DirectCast(Nothing, String), uint32_0)).has_value)
        assertion.equal(st.findfront(DirectCast(Nothing, String), uint32_0, st_action), st.end())
        assertion.equal(st_hits, 0)

        For Each bad As UInt32 In {CUInt(4), CUInt(10), max_uint32}
            st_hits = 0
            assertion.equal(st.find("abc", bad), st.end())
            assertion.equal(st.findfront("abc", bad), st.end())
            assertion.equal(st.findfront("abc", bad, st_action), st.end())
            assertion.equal(st_hits, 0)
        Next
        st_hits = 0
        assertion.equal(st.find(utf8, CUInt(3)), st.end())
        assertion.equal(st.findfront(utf8, CUInt(3), st_action), st.end())
        assertion.equal(st.find(DirectCast(Nothing, String), uint32_1), st.end())
        assertion.equal(st.findfront(DirectCast(Nothing, String), uint32_1), st.end())
        assertion.equal(st.findfront(DirectCast(Nothing, String), uint32_1, st_action), st.end())
        assertion.equal(st_hits, 0)

        assertion.is_true(st.emplace("", 9).second)
        assertion.equal((+st.find("abc", CUInt(3))).value, 9)
        st_hits = 0
        assertion.equal((+st.findfront("abc", CUInt(3), st_action)).value, 9)
        assertion.equal(st_hits, 1)
        assertion.equal((+st.find(utf8, CUInt(2))).value, 9)
        st_hits = 0
        assertion.equal((+st.find(DirectCast(Nothing, String), uint32_0)).value, 9)
        assertion.equal((+st.findfront(DirectCast(Nothing, String), uint32_0, st_action)).value, 9)
        assertion.equal(st_hits, 1)
        st_hits = 0
        assertion.equal(st.find("abc", CUInt(4)), st.end())
        assertion.equal(st.findfront("abc", CUInt(4), st_action), st.end())
        assertion.equal(st.find("abc", CUInt(10)), st.end())
        assertion.equal(st.findfront("abc", CUInt(10), st_action), st.end())
        assertion.equal(st.find(DirectCast(Nothing, String), uint32_1), st.end())
        assertion.equal(st.findfront(DirectCast(Nothing, String), uint32_1, st_action), st.end())
        assertion.equal(st_hits, 0)

        Dim ct As New chartrie(Of Int32)()
        assertion.is_true(ct.emplace("abc", 1).second)
        assertion.is_true(ct.emplace("bc", 2).second)
        Dim ct_hits As Int32 = 0
        Dim ct_action As Action(Of chartrie(Of Int32).node) = Sub(ByVal n As chartrie(Of Int32).node)
                                                                  ct_hits += 1
                                                              End Sub
        assertion.equal((+ct.find("abc", CUInt(1))).value, 2)
        assertion.not_equal(ct.find("abc", CUInt(3)), ct.end())
        assertion.is_false((+ct.find("abc", CUInt(3))).has_value)
        assertion.equal(ct.findfront("abc", CUInt(3), ct_action), ct.end())
        assertion.equal(ct.find("abc", CUInt(4)), ct.end())
        assertion.equal(ct.findfront("abc", CUInt(4), ct_action), ct.end())
        assertion.not_equal(ct.find(DirectCast(Nothing, String), uint32_0), ct.end())
        assertion.equal(ct.find(DirectCast(Nothing, String), uint32_1), ct.end())
        assertion.equal(ct_hits, 0)
        assertion.is_true(ct.emplace("", 8).second)
        assertion.equal((+ct.find("abc", CUInt(3))).value, 8)
        assertion.equal((+ct.findfront("abc", CUInt(3), ct_action)).value, 8)
        assertion.equal(ct_hits, 1)
        ct_hits = 0
        assertion.equal((+ct.find(DirectCast(Nothing, String), uint32_0)).value, 8)
        assertion.equal(ct.find("abc", CUInt(4)), ct.end())
        assertion.equal(ct.findfront("abc", CUInt(4), ct_action), ct.end())
        assertion.equal(ct.find(DirectCast(Nothing, String), uint32_1), ct.end())
        assertion.equal(ct.findfront(DirectCast(Nothing, String), uint32_1, ct_action), ct.end())
        assertion.equal(ct_hits, 0)

        Dim bt As New bytetrie(Of Int32)()
        Dim bkey() As Byte = {1, 2, 3}
        assertion.is_true(bt.emplace(bkey, 1).second)
        assertion.is_true(bt.emplace(New Byte() {2, 3}, 2).second)
        Dim bt_hits As Int32 = 0
        Dim bt_action As Action(Of bytetrie(Of Int32).node) = Sub(ByVal n As bytetrie(Of Int32).node)
                                                                  bt_hits += 1
                                                              End Sub
        assertion.equal((+bt.find(bkey, CUInt(1))).value, 2)
        assertion.not_equal(bt.find(bkey, CUInt(3)), bt.end())
        assertion.is_false((+bt.find(bkey, CUInt(3))).has_value)
        assertion.equal(bt.findfront(bkey, CUInt(3), bt_action), bt.end())
        assertion.equal(bt.find(bkey, CUInt(4)), bt.end())
        assertion.equal(bt.findfront(bkey, CUInt(4), bt_action), bt.end())
        assertion.not_equal(bt.find(DirectCast(Nothing, Byte()), uint32_0), bt.end())
        assertion.equal(bt.find(DirectCast(Nothing, Byte()), uint32_1), bt.end())
        assertion.equal(bt_hits, 0)
        assertion.is_true(bt.emplace(New Byte() {}, 7).second)
        assertion.equal((+bt.find(bkey, CUInt(3))).value, 7)
        assertion.equal((+bt.findfront(bkey, CUInt(3), bt_action)).value, 7)
        assertion.equal(bt_hits, 1)
        bt_hits = 0
        assertion.equal((+bt.find(DirectCast(Nothing, Byte()), uint32_0)).value, 7)
        assertion.equal(bt.find(bkey, CUInt(4)), bt.end())
        assertion.equal(bt.findfront(bkey, CUInt(4), bt_action), bt.end())
        assertion.equal(bt.find(DirectCast(Nothing, Byte()), uint32_1), bt.end())
        assertion.equal(bt.findfront(DirectCast(Nothing, Byte()), uint32_1, bt_action), bt.end())
        assertion.equal(bt_hits, 0)
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class trie_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New trie_case(True), CULng(1000000) << (If(isreleasebuild(), 2, 0)))
    End Sub
End Class

Public Class trie_specified_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New trie_case(True), CULng(1000000000) << (If(isreleasebuild(), 2, 0))))
    End Sub
End Class
