
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

<attributes.test>
Public NotInheritable Class list_unit_test
    <attributes.test>
    Private Shared Sub erase_returns_next_iterator()
        Dim l As list(Of Int32) = list.of(1, 2, 3)
        Dim it As list(Of Int32).iterator = l.erase(l.begin())
        assertion.not_equal(it, l.end())
        assertion.equal(+it, 2)
        it = l.erase(it)
        assertion.not_equal(it, l.end())
        assertion.equal(+it, 3)
        it = l.erase(it)
        assertion.equal(it, l.end())
        assertion.is_true(l.empty())
    End Sub

    <attributes.test>
    Private Shared Sub compare_to_handles_null_and_non_list()
        Dim l As list(Of Int32) = list.of(1, 2)
        assertion.equal(l.CompareTo(l), 0)
        assertion.more(l.CompareTo(DirectCast(Nothing, list(Of Int32))), 0)
        assertion.more(l.CompareTo(DirectCast(Nothing, Object)), 0)
        assertion.more(l.CompareTo(DirectCast("not-a-list", Object)), 0)
    End Sub

    <attributes.test>
    Private Shared Sub to_string_has_no_trailing_separator()
        assertion.equal(New list(Of Int32)().ToString(","), "")
        assertion.equal(list.of(1).ToString(","), "1")
        assertion.equal(list.of(1, 2, 3).ToString(","), "1,2,3")
    End Sub

    Private NotInheritable Class equatable_only
        Implements IEquatable(Of equatable_only)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As equatable_only) As Boolean _
                Implements IEquatable(Of equatable_only).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, equatable_only))
        End Function
    End Class

    <attributes.test>
    Private Shared Sub equals_operators_and_find_support_comparable_and_non_comparable()
        Dim l1 As list(Of Int32) = list.of(1, 2, 1)
        Dim l2 As list(Of Int32) = list.of(1, 2, 1)
        Dim l3 As list(Of Int32) = list.of(1, 2, 3)
        Dim shorter As list(Of Int32) = list.of(1, 2)
        Dim null_list As list(Of Int32) = Nothing
        Dim null_obj As Object = Nothing

        assertion.is_true(l1.Equals(l2))
        assertion.is_true(l1.Equals(CObj(l2)))
        assertion.is_true(l1 = l2)
        assertion.is_false(l1 <> l2)
        assertion.is_true(l1 = CObj(l2))
        assertion.is_false(l1 <> CObj(l2))
        assertion.is_false(l1.Equals(l3))
        assertion.is_false(l1.Equals(shorter))
        assertion.is_false(l1.Equals(null_list))
        assertion.is_false(l1.Equals(null_obj))
        assertion.is_false(l1.Equals(CObj("not-a-list")))
        assertion.is_false(l1 = null_list)
        assertion.is_true(l1 <> null_list)
        assertion.is_true(null_list = DirectCast(Nothing, list(Of Int32)))
        assertion.is_false(l1 = null_obj)
        assertion.is_true(l1 <> null_obj)
        assertion.is_false(l1 = CObj("not-a-list"))
        assertion.is_true(l1 <> CObj("not-a-list"))
        assertion.equal(l1.find(1), l1.begin())
        assertion.equal(l1.rfind(1), l1.rbegin())
        assertion.equal(l1.find(99), l1.end())
        assertion.equal(l1.rfind(99), l1.rend())

        Dim e1 As list(Of equatable_only) = list.emplace_of(New equatable_only(4),
                                                            New equatable_only(5),
                                                            New equatable_only(4))
        Dim e2 As list(Of equatable_only) = list.emplace_of(New equatable_only(4),
                                                            New equatable_only(5),
                                                            New equatable_only(4))
        Dim e3 As list(Of equatable_only) = list.emplace_of(New equatable_only(4),
                                                            New equatable_only(6),
                                                            New equatable_only(4))
        Dim e_short As list(Of equatable_only) = list.emplace_of(New equatable_only(4), New equatable_only(5))

        assertion.is_true(e1.Equals(e2))
        assertion.is_true(e1.Equals(CObj(e2)))
        assertion.is_true(e1 = e2)
        assertion.is_false(e1 <> e2)
        assertion.is_true(e1 = CObj(e2))
        assertion.is_false(e1 <> CObj(e2))
        assertion.is_true(equal(e1, e2))
        assertion.is_false(e1.Equals(e3))
        assertion.is_false(e1 = e3)
        assertion.is_true(e1 <> e3)
        assertion.is_false(e1.Equals(e_short))
        assertion.is_false(e1.Equals(null_obj))
        assertion.is_false(e1.Equals(CObj("other")))
        assertion.equal(e1.find(New equatable_only(4)), e1.begin())
        assertion.equal(e1.rfind(New equatable_only(4)), e1.rbegin())
        assertion.equal(e1.find(New equatable_only(9)), e1.end())
        assertion.equal(e1.rfind(New equatable_only(9)), e1.rend())
    End Sub

    Private Shared Sub assert_iterator_contract(Of IT As IEquatable(Of IT))(ByVal a As IT,
                                                                            ByVal a_dup As IT,
                                                                            ByVal b As IT,
                                                                            ByVal e1 As IT,
                                                                            ByVal e2 As IT)
        assertion.is_true(a.Equals(a_dup))
        assertion.is_true(CObj(a).Equals(CObj(a_dup)))
        assertion.equal(a.GetHashCode(), a_dup.GetHashCode())
        assertion.is_false(a.Equals(b))
        assertion.is_false(CObj(a).Equals(CObj(b)))
        assertion.is_false(a.Equals(e1))
        assertion.is_false(CObj(a).Equals(Nothing))
        assertion.is_false(CObj(a).Equals(CObj("not-an-iterator")))
        assertion.is_true(e1.Equals(e2))
        assertion.is_true(CObj(e1).Equals(CObj(e2)))
        assertion.is_false(CObj(e1).Equals(Nothing))
        assertion.is_false(CObj(e1).Equals(CObj("not-an-iterator")))
        assertion.equal(e1.GetHashCode(), 0)
        assertion.equal(e2.GetHashCode(), 0)

        Dim hs As New System.Collections.Generic.HashSet(Of IT)()
        assertion.is_true(hs.Add(a))
        assertion.is_true(hs.Contains(a_dup))
        assertion.is_false(hs.Add(a_dup))
        assertion.is_false(hs.Contains(b))
        assertion.is_true(hs.Add(b))
        assertion.is_true(hs.Add(e1))
        assertion.is_true(hs.Contains(e2))

        Dim dict As New System.Collections.Generic.Dictionary(Of IT, String)()
        dict(a) = "first"
        dict(b) = "second"
        dict(e1) = "end"
        assertion.equal(dict(a_dup), "first")
        assertion.equal(dict(b), "second")
        assertion.equal(dict(e2), "end")
    End Sub

    <attributes.test>
    Private Shared Sub iterator_equals_and_get_hash_code_match_operator_eq()
        Dim l As list(Of Int32) = list.of(1, 1)
        assertion.is_true(l.begin() = l.begin())
        assertion.is_false(l.begin() = (l.begin() + 1))
        assert_iterator_contract(l.begin(), l.begin(), l.begin() + 1, l.end(), New list(Of Int32).iterator())

        Dim v1 As vector(Of Int32) = vector.of(1)
        Dim v2 As vector(Of Int32) = vector.of(1)
        assertion.is_false(v1.begin() = v2.begin())
        assert_iterator_contract(v1.begin(), v1.begin(), v2.begin(), v1.end(), v2.end())

        Dim h1 As New hasharray(Of Int32)()
        Dim h2 As New hasharray(Of Int32)()
        h1.emplace(1)
        h2.emplace(1)
        assertion.is_false(h1.begin() = h2.begin())
        assert_iterator_contract(h1.begin(), h1.begin(), h2.begin(), h1.end(), h2.end())

        Dim m1 As New map(Of Int32, Int32)()
        Dim m2 As New map(Of Int32, Int32)()
        m1(1) = 10
        m1(2) = 10
        m2(1) = 10
        assertion.is_false(m1.find(1) = m1.find(2))
        assertion.is_false(m1.find(1) = m2.find(1))
        assert_iterator_contract(m1.find(1), m1.find(1), m2.find(1), m1.end(), m2.end())
        assert_iterator_contract(m1.find(1), m1.find(1), m1.find(2), m1.end(), New map(Of Int32, Int32).iterator())

        Dim s1 As New [set](Of Int32)()
        Dim s2 As New [set](Of Int32)()
        s1.emplace(1)
        s2.emplace(1)
        assertion.is_false(s1.begin() = s2.begin())
        assert_iterator_contract(s1.begin(), s1.begin(), s2.begin(), s1.end(), s2.end())

        Dim mh1 As New mapheap(Of String, Int32)()
        Dim mh2 As New mapheap(Of String, Int32)()
        mh1.emplace("k", 1)
        mh2.emplace("k", 1)
        assertion.is_false(mh1.find("k") = mh2.find("k"))
        assert_iterator_contract(mh1.find("k"), mh1.find("k"), mh2.find("k"), mh1.end(), mh2.end())

        Dim t1 As New stringtrie(Of Int32)()
        Dim t2 As New stringtrie(Of Int32)()
        t1.emplace("a", 1)
        t1.emplace("b", 1)
        t2.emplace("a", 1)
        assertion.is_false(t1.find("a") = t2.find("a"))
        assert_iterator_contract(t1.find("a"), t1.find("a"), t2.find("a"), t1.end(), t2.end())
        assert_iterator_contract(t1.find("a"), t1.find("a"), t1.find("b"), t1.end(), New stringtrie(Of Int32).iterator())
    End Sub

    <attributes.test>
    Private Shared Sub get_hash_code_matches_equality_and_order()
        assertion.equal((New list(Of Int32)()).GetHashCode(), 0)
        assertion.equal((New list(Of Int32)()).GetHashCode(), (New list(Of Int32)()).GetHashCode())

        Dim l1 As list(Of Int32) = list.of(1, 2, 3)
        Dim l2 As list(Of Int32) = list.of(1, 2, 3)
        assertion.is_true(l1.Equals(l2))
        assertion.equal(l1.GetHashCode(), l2.GetHashCode())
        assertion.not_equal(list.of(1, 2).GetHashCode(), list.of(2, 1).GetHashCode())

        Dim s1 As list(Of String) = list.emplace_of(DirectCast(Nothing, String), "a", DirectCast(Nothing, String))
        Dim s2 As list(Of String) = list.emplace_of(DirectCast(Nothing, String), "a", DirectCast(Nothing, String))
        assertion.is_true(s1.Equals(s2))
        assertion.equal(s1.GetHashCode(), s2.GetHashCode())

        Dim hs As New System.Collections.Generic.HashSet(Of list(Of Int32))()
        assertion.is_true(hs.Add(l1))
        assertion.is_true(hs.Contains(l2))
        Dim dict As New System.Collections.Generic.Dictionary(Of list(Of Int32), String)()
        dict(l1) = "ok"
        assertion.is_true(dict.ContainsKey(l2))
        assertion.equal(dict(l2), "ok")
        Dim us As New unordered_set(Of list(Of Int32))()
        assertion.is_true(us.insert(l1).second)
        assertion.not_equal(us.find(l2), us.end())
        Dim um As New unordered_map(Of list(Of Int32), String)()
        um(l1) = "found"
        assertion.not_equal(um.find(l2), um.end())
        assertion.equal(um(l2), "found")
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class list_test
    Inherits repeat_case_wrapper

    Private Shared Function round() As Int64
        Return (1000000 << (If(isreleasebuild(), 2, 0)))
    End Function

    Public Sub New()
        MyBase.New(New list_case(True), round())
    End Sub
End Class
