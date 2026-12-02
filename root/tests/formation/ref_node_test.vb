
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class ref_node_test
    <test>
    Private Shared Sub default_valued_node_does_not_equal_nothing_or_unrelated_object()
        Dim n0 As New ref_node(Of Int32)(1, 0)
        Dim n0_other As New ref_node(Of Int32)(1, 0)
        Dim n5 As New ref_node(Of Int32)(1, 5)

        assertion.more(n0.CompareTo(CType(Nothing, ref_node(Of Int32))), 0)
        assertion.more(n0.CompareTo(CType(Nothing, Object)), 0)
        assertion.more(n0.CompareTo(CObj("unrelated")), 0)
        assertion.more(n0.CompareTo(CObj(0)), 0)

        assertion.is_false(n0.Equals(CType(Nothing, ref_node(Of Int32))))
        assertion.is_false(n0.Equals(CType(Nothing, Object)))
        assertion.is_false(n0.Equals(CObj("unrelated")))
        assertion.is_false(n0.Equals(CObj(0)))
        assertion.is_false(n0 = CType(Nothing, ref_node(Of Int32)))
        assertion.is_true(n0 <> CType(Nothing, ref_node(Of Int32)))
        assertion.is_false(equal(n0, CType(Nothing, Object)))
        assertion.is_false(equal(n0, CObj("unrelated")))
        Dim null_obj As Object = Nothing
        assertion.is_false(n0 = null_obj)
        assertion.is_false(n0 = CObj("unrelated"))

        assertion.equal(n0.CompareTo(n0), 0)
        assertion.is_true(n0.Equals(n0))
        assertion.equal(n0.CompareTo(n0_other), 0)
        assertion.is_true(n0.Equals(n0_other))
        assertion.is_true(n0.Equals(CObj(n0_other)))
        assertion.is_true(n0 = n0_other)
        assertion.is_true(n0 = 0)
        assertion.is_false(n0 = 5)
        assertion.less(n0.CompareTo(n5), 0)
        assertion.more(n5.CompareTo(n0), 0)

        Dim ns As New ref_node(Of String)(1, Nothing)
        Dim ns_other As New ref_node(Of String)(1, Nothing)
        assertion.more(ns.CompareTo(CType(Nothing, ref_node(Of String))), 0)
        assertion.more(ns.CompareTo(CType(Nothing, Object)), 0)
        assertion.more(ns.CompareTo(CObj("unrelated")), 0)
        assertion.is_false(ns.Equals(CType(Nothing, ref_node(Of String))))
        assertion.is_false(ns.Equals(CType(Nothing, Object)))
        assertion.is_false(ns.Equals(CObj("unrelated")))
        assertion.equal(ns.CompareTo(ns_other), 0)
        assertion.is_true(ns.Equals(ns_other))
        assertion.is_true(ns.Equals(CObj(ns_other)))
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

    <test>
    Private Shared Sub equals_and_operators_support_non_comparable_types()
        Dim e1 As New equatable_only(7)
        Dim e1_same As New equatable_only(7)
        Dim e2 As New equatable_only(9)
        Dim n1 As New ref_node(Of equatable_only)(1, e1)
        Dim n1_same As New ref_node(Of equatable_only)(1, e1_same)
        Dim n2 As New ref_node(Of equatable_only)(1, e2)
        Dim null_node As ref_node(Of equatable_only) = Nothing
        Dim null_obj As Object = Nothing

        assertion.is_true(n1.Equals(n1_same))
        assertion.is_true(n1.Equals(CObj(n1_same)))
        assertion.is_false(n1.Equals(n2))
        assertion.is_false(n1.Equals(CObj(e1_same)))
        assertion.is_false(n1.Equals(null_node))
        assertion.is_false(n1.Equals(null_obj))
        assertion.is_false(n1.Equals(CObj("unrelated")))

        assertion.is_true(n1 = n1_same)
        assertion.is_false(n1 <> n1_same)
        assertion.is_false(n1 = n2)
        assertion.is_true(n1 <> n2)
        assertion.is_false(n1 = null_node)
        assertion.is_true(n1 <> null_node)
        assertion.is_true(null_node = DirectCast(Nothing, ref_node(Of equatable_only)))

        assertion.is_true(n1 = CObj(n1_same))
        assertion.is_false(n1 <> CObj(n1_same))
        assertion.is_false(n1 = CObj(n2))
        assertion.is_true(n1 <> CObj(n2))
        assertion.is_false(n1 = null_obj)
        assertion.is_true(n1 <> null_obj)
        assertion.is_false(n1 = CObj("unrelated"))
        assertion.is_false(n1 = CObj(e1_same))

        assertion.is_true(n1 = e1_same)
        assertion.is_false(n1 <> e1_same)
        assertion.is_true(e1_same = n1)
        assertion.is_false(e1_same <> n1)
        assertion.is_false(n1 = e2)
        assertion.is_true(n1 <> e2)
        assertion.is_false(e2 = n1)
        assertion.is_true(e2 <> n1)
        assertion.is_true(equal(n1, e1_same))
        assertion.is_false(equal(n1, e2))

        Dim m1 As New unordered_map(Of String, Int32)()
        m1.emplace("a", 1)
        Dim m2 As New unordered_map(Of String, Int32)()
        m2.emplace("a", 1)
        Dim nm1 As New ref_node(Of unordered_map(Of String, Int32))(1, m1)
        Dim nm2 As New ref_node(Of unordered_map(Of String, Int32))(1, m2)
        assertion.is_true(nm1.Equals(nm2))
        assertion.is_true(nm1 = nm2)
        assertion.is_true(nm1 = m2)
        assertion.is_true(m2 = nm1)
        assertion.is_true(equal(nm1, m2))
    End Sub

    <test>
    Private Shared Sub byte_array_hash_matches_equality()
        Dim n1 As New ref_node(Of Byte())(1, New Byte() {1, 2, 3})
        Dim n2 As New ref_node(Of Byte())(1, New Byte() {1, 2, 3})
        Dim n3 As New ref_node(Of Byte())(1, New Byte() {1, 2, 4})
        assertion.is_true(n1.Equals(n2))
        assertion.equal(n1.GetHashCode(), n2.GetHashCode())
        assertion.is_false(n1.Equals(n3))
        assertion.equal((New ref_node(Of Byte())(1, Nothing)).GetHashCode(), 0)

        Dim hs As New System.Collections.Generic.HashSet(Of ref_node(Of Byte()))()
        assertion.is_true(hs.Add(n1))
        assertion.is_true(hs.Contains(n2))
        assertion.is_false(hs.Contains(n3))

        Dim us As New unordered_set(Of ref_node(Of Byte()))()
        assertion.is_true(us.emplace(n1).second)
        assertion.not_equal(us.find(n2), us.end())
        assertion.equal(us.find(n3), us.end())
    End Sub

    Private Sub New()
    End Sub
End Class
