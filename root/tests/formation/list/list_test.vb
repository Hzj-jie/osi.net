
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
