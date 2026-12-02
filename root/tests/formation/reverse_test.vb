
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class reverse_test
    <test>
    Private Shared Sub compare_to_handles_reverse_order_null_and_unrelated_types()
        Dim zero As New reverse(Of Int32)(0)
        Dim five As New reverse(Of Int32)(5)
        Dim three As New reverse(Of Int32)(3)

        assertion.more(zero.CompareTo(DirectCast(Nothing, reverse(Of Int32))), 0)
        assertion.more(zero.CompareTo(DirectCast(Nothing, Object)), 0)
        assertion.more(zero.CompareTo(DirectCast("wrong", Object)), 0)
        assertion.more(five.CompareTo(DirectCast("wrong", Object)), 0)

        assertion.equal(zero.CompareTo(New reverse(Of Int32)(0)), 0)
        assertion.equal(zero.CompareTo(DirectCast(New reverse(Of Int32)(0), Object)), 0)
        assertion.equal(zero.CompareTo(0), 0)
        assertion.equal(zero.CompareTo(DirectCast(0, Object)), 0)

        assertion.less(five.CompareTo(three), 0)
        assertion.more(three.CompareTo(five), 0)
        assertion.less(five.CompareTo(DirectCast(three, Object)), 0)
        assertion.less(five.CompareTo(3), 0)
        assertion.less(five.CompareTo(DirectCast(3, Object)), 0)

        Dim null_str As New reverse(Of String)(DirectCast(Nothing, String))
        Dim a_str As New reverse(Of String)("a")
        Dim b_str As New reverse(Of String)("b")

        assertion.more(null_str.CompareTo(DirectCast(Nothing, reverse(Of String))), 0)
        assertion.more(null_str.CompareTo(DirectCast(Nothing, Object)), 0)
        assertion.more(null_str.CompareTo(DirectCast(123, Object)), 0)
        assertion.equal(null_str.CompareTo(New reverse(Of String)(DirectCast(Nothing, String))), 0)
        assertion.more(null_str.CompareTo(a_str), 0)
        assertion.less(a_str.CompareTo(null_str), 0)
        assertion.more(a_str.CompareTo(b_str), 0)
        assertion.less(b_str.CompareTo(a_str), 0)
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

        Public Overrides Function GetHashCode() As Int32
            Return v.GetHashCode()
        End Function
    End Class

    <test>
    Private Shared Sub equals_and_hash_code_support_comparable_and_non_comparable()
        Dim r5a As reverse(Of Int32) = reverse.[New](5)
        Dim r5b As reverse(Of Int32) = reverse.[New](5)
        Dim r3 As reverse(Of Int32) = reverse.[New](3)
        assertion.is_true(r5a.Equals(r5b))
        assertion.is_true(r5a.Equals(5))
        assertion.is_true(r5a.Equals(CObj(r5b)))
        assertion.is_true(r5a.Equals(CObj(5)))
        assertion.equal(r5a.GetHashCode(), r5b.GetHashCode())
        assertion.is_true(equal(r5a, r5b))
        assertion.is_false(r5a.Equals(r3))
        assertion.is_false(r5a.Equals(3))
        assertion.is_false(r5a.Equals(CObj(r3)))
        assertion.is_false(r5a.Equals(CObj(3)))
        assertion.is_false(r5a.Equals(DirectCast(Nothing, reverse(Of Int32))))
        assertion.is_false(r5a.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(r5a.Equals(CObj("wrong")))

        Dim null_s1 As New reverse(Of String)(DirectCast(Nothing, String))
        Dim null_s2 As New reverse(Of String)(DirectCast(Nothing, String))
        assertion.is_true(null_s1.Equals(null_s2))
        assertion.is_true(null_s1.Equals(CObj(null_s2)))
        assertion.is_true(null_s1.Equals(DirectCast(Nothing, String)))
        assertion.equal(null_s1.GetHashCode(), null_s2.GetHashCode())
        assertion.is_false(null_s1.Equals("a"))
        assertion.is_false(null_s1.Equals(DirectCast(Nothing, reverse(Of String))))
        assertion.is_false(null_s1.Equals(DirectCast(Nothing, Object)))

        Dim e1 As reverse(Of equatable_only) = reverse.[New](New equatable_only(11))
        Dim e2 As reverse(Of equatable_only) = reverse.[New](New equatable_only(11))
        Dim e3 As reverse(Of equatable_only) = reverse.[New](New equatable_only(12))
        assertion.is_true(e1.Equals(e2))
        assertion.is_true(e1.Equals(New equatable_only(11)))
        assertion.is_true(e1.Equals(CObj(e2)))
        assertion.is_true(e1.Equals(CObj(New equatable_only(11))))
        assertion.equal(e1.GetHashCode(), e2.GetHashCode())
        assertion.is_true(equal(e1, e2))
        assertion.is_true(equal(e1, New equatable_only(11)))
        assertion.is_false(e1.Equals(e3))
        assertion.is_false(equal(e1, e3))
        assertion.is_false(e1.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(e1.Equals(CObj("wrong")))
    End Sub

    <test>
    Private Shared Sub byte_array_hash_matches_equality()
        Dim r1 As reverse(Of Byte()) = reverse.[New](New Byte() {1, 2, 3})
        Dim r2 As reverse(Of Byte()) = reverse.[New](New Byte() {1, 2, 3})
        Dim r3 As reverse(Of Byte()) = reverse.[New](New Byte() {1, 2, 4})
        assertion.is_true(r1.Equals(r2))
        assertion.equal(r1.GetHashCode(), r2.GetHashCode())
        assertion.is_false(r1.Equals(r3))
        assertion.equal(reverse.[New](DirectCast(Nothing, Byte())).GetHashCode(),
                        reverse.[New](DirectCast(Nothing, Byte())).GetHashCode())

        Dim hs As New System.Collections.Generic.HashSet(Of reverse(Of Byte()))()
        assertion.is_true(hs.Add(r1))
        assertion.is_true(hs.Contains(r2))
        assertion.is_false(hs.Contains(r3))

        Dim us As New unordered_set(Of reverse(Of Byte()))()
        assertion.is_true(us.emplace(r1).second)
        assertion.not_equal(us.find(r2), us.end())
        assertion.equal(us.find(r3), us.end())
    End Sub

    Private Sub New()
    End Sub
End Class
