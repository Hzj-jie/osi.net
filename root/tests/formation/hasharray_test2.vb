
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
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

    <test>
    Private Shared Sub equals_and_get_hash_code_unique_hasharray()
        Dim one As New hasharray(Of Int32)()
        assertion.is_true(one.emplace(42).second)
        assertion.is_true(one.Equals(one))
        assertion.is_true(one.Equals(DirectCast(one, Object)))
        assertion.is_false(one.Equals(DirectCast(Nothing, hasharray(Of Int32))))
        assertion.is_false(one.Equals(DirectCast("wrong", Object)))
        assertion.is_false(TypeOf one Is IComparable)

        Dim a As New hasharray(Of Int32)()
        a.emplace(1)
        a.emplace(2)
        a.emplace(3)

        Dim b As New hasharray(Of Int32)()
        b.emplace(3)
        b.emplace(1)
        b.emplace(2)

        assertion.is_true(a.Equals(b))
        assertion.is_true(b.Equals(a))
        assertion.equal(a.GetHashCode(), b.GetHashCode())

        Dim rehashed As New hasharray(Of Int32)()
        For i As Int32 = 0 To 999
            rehashed.emplace(i)
        Next
        assertion.equal(rehashed.erase(0), uint32_1)
        For i As Int32 = 4 To 999
            assertion.equal(rehashed.erase(i), uint32_1)
        Next
        assertion.equal(rehashed.size(), CUInt(3))
        assertion.is_true(a.Equals(rehashed))
        assertion.is_true(rehashed.Equals(a))
        assertion.equal(a.GetHashCode(), rehashed.GetHashCode())

        Dim diff_val As New hasharray(Of Int32)()
        diff_val.emplace(1)
        diff_val.emplace(2)
        diff_val.emplace(4)
        assertion.is_false(a.Equals(diff_val))
        assertion.is_false(diff_val.Equals(a))

        Dim diff_size As New hasharray(Of Int32)()
        diff_size.emplace(1)
        diff_size.emplace(2)
        assertion.is_false(a.Equals(diff_size))
        assertion.is_false(diff_size.Equals(a))

        rehashed.erase(1)
        rehashed.erase(2)
        rehashed.erase(3)
        Dim fresh_empty As New hasharray(Of Int32)()
        assertion.is_true(fresh_empty.Equals(rehashed))
        assertion.is_true(rehashed.Equals(fresh_empty))
        assertion.equal(fresh_empty.GetHashCode(), rehashed.GetHashCode())

        Dim s1 As New unordered_set(Of Int32)()
        s1.emplace(10)
        s1.emplace(20)
        Dim s2 As New unordered_set(Of Int32)()
        For i As Int32 = 0 To 500
            s2.emplace(i)
        Next
        For i As Int32 = 0 To 500
            If i <> 10 AndAlso i <> 20 Then
                s2.erase(i)
            End If
        Next
        assertion.is_true(s1.Equals(s2))
        assertion.is_true(s2.Equals(s1))
        assertion.equal(s1.GetHashCode(), s2.GetHashCode())
    End Sub

    <test>
    Private Shared Sub equals_and_get_hash_code_multi_hasharray()
        Dim a As New multi_hasharray(Of Int32)()
        a.emplace(1)
        a.emplace(2)
        a.emplace(1)
        assertion.is_true(a.Equals(a))
        assertion.is_false(a.Equals(DirectCast(Nothing, multi_hasharray(Of Int32))))
        assertion.is_false(a.Equals(DirectCast("wrong", Object)))

        Dim b As New multi_hasharray(Of Int32)()
        b.emplace(2)
        b.emplace(1)
        b.emplace(1)
        assertion.is_true(a.Equals(b))
        assertion.is_true(b.Equals(a))
        assertion.equal(a.GetHashCode(), b.GetHashCode())

        Dim diff_mult As New multi_hasharray(Of Int32)()
        diff_mult.emplace(1)
        diff_mult.emplace(2)
        diff_mult.emplace(2)
        assertion.is_false(a.Equals(diff_mult))
        assertion.is_false(diff_mult.Equals(a))

        Dim rehashed As New multi_hasharray(Of Int32)()
        For i As Int32 = 0 To 999
            rehashed.emplace(i)
        Next
        For i As Int32 = 0 To 999
            rehashed.erase(i)
        Next
        rehashed.emplace(1)
        rehashed.emplace(2)
        rehashed.emplace(1)
        assertion.is_true(a.Equals(rehashed))
        assertion.is_true(rehashed.Equals(a))
        assertion.equal(a.GetHashCode(), rehashed.GetHashCode())

        Dim pair_ones As New multi_hasharray(Of Int32)()
        pair_ones.emplace(1)
        pair_ones.emplace(1)
        Dim empty_mh As New multi_hasharray(Of Int32)()
        assertion.is_false(pair_ones.Equals(empty_mh))
        assertion.not_equal(pair_ones.GetHashCode(), empty_mh.GetHashCode())
    End Sub

    <test>
    Private Shared Sub to_string_formats_live_elements_cleanly()
        Dim h As New hasharray(Of Int32)()
        assertion.equal(h.ToString(), "[]")

        h.emplace(42)
        assertion.equal(h.ToString(), "[42]")

        h.clear()
        For i As Int32 = 1 To 4
            h.emplace(i)
        Next
        Dim formatted As String = h.ToString()
        assertion.is_true(formatted.StartsWith("["))
        assertion.is_true(formatted.EndsWith("]"))
        Dim parts() As String = formatted.Substring(1, formatted.Length() - 2).
                                          Split(New String() {", "}, StringSplitOptions.None)
        System.Array.Sort(parts, StringComparer.Ordinal)
        assertion.array_equal(parts, New String() {"1", "2", "3", "4"})

        Dim tombstones As New hasharray(Of Int32)()
        For i As Int32 = 0 To 15
            tombstones.emplace(i)
        Next
        For i As Int32 = 0 To 14
            tombstones.erase(i)
        Next
        assertion.equal(tombstones.ToString(), "[15]")
        tombstones.erase(15)
        assertion.equal(tombstones.ToString(), "[]")

        Dim s_brackets As New hasharray(Of String)()
        s_brackets.emplace("[]")
        assertion.equal(s_brackets.ToString(), "[[]]")

        Dim s_sep As New hasharray(Of String)()
        s_sep.emplace("], [")
        assertion.equal(s_sep.ToString(), "[], []")

        Dim s_empty_and_a As New hasharray(Of String)()
        s_empty_and_a.emplace("")
        s_empty_and_a.emplace("a")
        Dim ea As String = s_empty_and_a.ToString()
        assertion.is_true(ea.Equals("[, a]") OrElse ea.Equals("[a, ]"), ea)

        Dim s_all As New hasharray(Of String)()
        s_all.emplace("[]")
        s_all.emplace("], [")
        s_all.emplace("")
        Dim all_str As String = s_all.ToString()
        Dim allowed() As String = {
            "[[], ], [, ]",
            "[[], , ], []",
            "[], [, [], ]",
            "[], [, , []]",
            "[, [], ], []",
            "[, ], [, []]"
        }
        assertion.is_true(System.Array.IndexOf(allowed, all_str) >= 0, all_str)
    End Sub

    <test>
    Private Shared Sub ext_insert_and_emplace_handle_null_and_self()
        Dim null_h As hasharray(Of Int32) = Nothing
        Dim h As New hasharray(Of Int32)()
        assertion.is_false(null_h.insert(h))
        assertion.is_false(h.insert(null_h))
        assertion.is_false(null_h.insert(null_h))
        assertion.is_false(null_h.emplace(h))
        assertion.is_false(h.emplace(null_h))
        assertion.is_false(null_h.emplace(null_h))

        assertion.is_true(h.insert(h))
        assertion.is_true(h.empty())
        h.emplace(1)
        h.emplace(2)
        h.emplace(3)
        assertion.is_true(h.insert(h))
        assertion.is_true(h.emplace(h))
        assertion.equal(h.size(), CUInt(3))
        assertion.not_equal(h.find(1), h.end())
        assertion.not_equal(h.find(2), h.end())
        assertion.not_equal(h.find(3), h.end())

        Dim mh_ins As New multi_hasharray(Of Int32)()
        assertion.is_true(mh_ins.insert(mh_ins))
        assertion.is_true(mh_ins.empty())
        Const n As Int32 = 200
        For i As Int32 = 0 To n - 1
            mh_ins.emplace(i)
        Next
        assertion.is_true(mh_ins.insert(mh_ins))
        assertion.equal(mh_ins.size(), CUInt(n * 2))
        Dim counts(n - 1) As Int32
        Dim it As multi_hasharray(Of Int32).iterator = mh_ins.begin()
        While it <> mh_ins.end()
            counts(+it) += 1
            it += 1
        End While
        For i As Int32 = 0 To n - 1
            assertion.equal(counts(i), 2)
        Next

        Dim mh_emp As New multi_hasharray(Of Int32)()
        For i As Int32 = 0 To n - 1
            mh_emp.emplace(i)
        Next
        assertion.is_true(mh_emp.emplace(mh_emp))
        assertion.equal(mh_emp.size(), CUInt(n * 2))
        System.Array.Clear(counts, 0, counts.Length())
        it = mh_emp.begin()
        While it <> mh_emp.end()
            counts(+it) += 1
            it += 1
        End While
        For i As Int32 = 0 To n - 1
            assertion.equal(counts(i), 2)
        Next
    End Sub

    <test>
    Private Shared Sub equals_is_symmetric_across_hasharray_and_subclasses()
        Dim ha_base As New hasharray(Of Int32, _true, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        Dim ha As New hasharray(Of Int32)()
        Dim us_base As New unordered_set(Of Int32, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        Dim us As New unordered_set(Of Int32)()
        Dim set_objs() As Object = {ha_base, ha, us_base, us}

        For i As Int32 = 0 To set_objs.Length - 1
            For j As Int32 = 0 To set_objs.Length - 1
                assertion.equal(set_objs(i).Equals(set_objs(j)), i = j)
            Next
        Next

        For Each x As Int32 In {1, 2}
            ha_base.emplace(x)
            ha.emplace(x)
            us_base.emplace(x)
            us.emplace(x)
        Next
        For i As Int32 = 0 To set_objs.Length - 1
            For j As Int32 = 0 To set_objs.Length - 1
                assertion.equal(set_objs(i).Equals(set_objs(j)), i = j)
            Next
        Next

        Dim map_ha As New hasharray(
            Of first_const_pair(Of Int32, Int32),
               _true,
               first_const_pair(Of Int32, Int32).first_hasher(Of fast_to_uint32(Of Int32)),
               first_const_pair(Of Int32, Int32).first_equaler(Of default_equaler(Of Int32)))()
        Dim um_base As New unordered_map(Of Int32, Int32, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        Dim um As New unordered_map(Of Int32, Int32)()
        map_ha.emplace(first_const_pair.emplace_of(1, 10))
        um_base.emplace(1, 10)
        um.emplace(1, 10)
        Dim map_objs() As Object = {map_ha, um_base, um}
        For i As Int32 = 0 To map_objs.Length - 1
            For j As Int32 = 0 To map_objs.Length - 1
                assertion.equal(map_objs(i).Equals(map_objs(j)), i = j)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
