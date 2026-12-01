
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

    Private Sub New()
    End Sub
End Class
