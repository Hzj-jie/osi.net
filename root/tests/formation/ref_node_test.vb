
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

    Private Sub New()
    End Sub
End Class
