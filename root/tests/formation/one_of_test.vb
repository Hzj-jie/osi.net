
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class one_of_test
    <test>
    Public Sub first()
        Dim o As one_of(Of Int32, String) = one_of(Of Int32, String).of_first(100)
        assertion.is_true(o.is_first())
        assertion.is_false(o.is_second())
        assertion.equal(o.first(), 100)
    End Sub

    <test>
    Public Sub second()
        Dim o As one_of(Of Int32, String) = one_of(Of Int32, String).of_second("abc")
        assertion.is_false(o.is_first())
        assertion.is_true(o.is_second())
        assertion.equal(o.second(), "abc")
    End Sub

    <test>
    Public Sub comparable()
        Dim o As one_of(Of Int32, String) = one_of(Of Int32, String).of_first(100)
        Dim o2 As one_of(Of Int32, String) = one_of(Of Int32, String).of_first(100)
        assertion.equal(o, o2)
    End Sub

    <test>
    Public Sub not_equal()
        Dim o As one_of(Of Int32, String) = one_of(Of Int32, String).of_first(100)
        Dim o2 As one_of(Of Int32, String) = one_of(Of Int32, String).of_first(101)
        assertion.not_equal(o, o2)
    End Sub

    <test>
    Public Sub not_equal_if_type_mismatch()
        Dim o As one_of(Of Int32, String) = one_of(Of Int32, String).of_first(100)
        Dim o2 As one_of(Of String, Int32) = one_of(Of String, Int32).of_second(100)
        assertion.not_equal(o.CompareTo(o2), 0)
    End Sub

    <test>
    Public Sub object_comparison_with_default_second()
        Dim zero As one_of(Of Int32, Int32) = one_of(Of Int32, Int32).of_second(0)
        Dim null_second As one_of(Of Int32, String) = one_of(Of Int32, String).of_second(Nothing)
        Dim other_type As one_of(Of String, Int32) = one_of(Of String, Int32).of_second(0)

        assertion.is_false(zero.Equals(Nothing))
        assertion.is_false(zero.Equals("abc"))
        assertion.is_false(zero.Equals(other_type))
        assertion.is_true(zero.Equals(CType(one_of(Of Int32, Int32).of_second(0), Object)))
        assertion.more(zero.CompareTo(CType(Nothing, Object)), 0)
        assertion.not_equal(zero.CompareTo(CType("abc", Object)), 0)
        assertion.not_equal(zero.CompareTo(CType(other_type, Object)), 0)
        assertion.equal(zero.CompareTo(CType(one_of(Of Int32, Int32).of_second(0), Object)), 0)

        assertion.is_false(null_second.Equals(Nothing))
        assertion.is_false(null_second.Equals("abc"))
        assertion.is_false(null_second.Equals(other_type))
        assertion.is_false(other_type.Equals(null_second))
        assertion.is_true(null_second.Equals(CType(one_of(Of Int32, String).of_second(Nothing), Object)))
        assertion.more(null_second.CompareTo(CType(Nothing, Object)), 0)
        assertion.not_equal(null_second.CompareTo(CType("abc", Object)), 0)
        assertion.not_equal(null_second.CompareTo(CType(other_type, Object)), 0)
        assertion.not_equal(other_type.CompareTo(CType(null_second, Object)), 0)
        assertion.equal(null_second.CompareTo(CType(one_of(Of Int32, String).of_second(Nothing), Object)), 0)
    End Sub

    <test>
    Public Sub cloneable()
        Dim o As one_of(Of Int32, vector(Of Int32)) = one_of(Of Int32, vector(Of Int32)).of_second(vector.of(1))
        Dim o2 As one_of(Of Int32, vector(Of Int32)) = o.CloneT()
        assertion.is_false(o2.is_first())
        assertion.is_true(o2.is_second())
        assertion.not_reference_equal(o.second(), o2.second())
    End Sub

    Private Sub New()
    End Sub
End Class
