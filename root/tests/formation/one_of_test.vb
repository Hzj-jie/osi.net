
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

    Private Structure non_comparable_struct
        Public ReadOnly value As Int32

        Public Sub New(ByVal value As Int32)
            Me.value = value
        End Sub
    End Structure

    <test>
    Public Sub inactive_non_comparable_struct_compare_clone_and_equals()
        Dim f1 As one_of(Of Int32, non_comparable_struct) =
            one_of(Of Int32, non_comparable_struct).of_first(10)
        Dim f1_eq As one_of(Of Int32, non_comparable_struct) =
            one_of(Of Int32, non_comparable_struct).of_first(10)
        Dim f2 As one_of(Of Int32, non_comparable_struct) =
            one_of(Of Int32, non_comparable_struct).of_first(20)
        Dim s1 As one_of(Of Int32, non_comparable_struct) =
            one_of(Of Int32, non_comparable_struct).of_second(New non_comparable_struct(5))

        assertion.equal(f1.CompareTo(f1_eq), 0)
        assertion.equal(f1.CompareTo(CObj(f1_eq)), 0)
        assertion.less(f1.CompareTo(f2), 0)
        assertion.more(f2.CompareTo(f1), 0)
        assertion.more(f1.CompareTo(s1), 0)
        assertion.less(s1.CompareTo(f1), 0)
        assertion.equal(f1.CompareTo(CObj(10)), 1)
        assertion.equal(f1.CompareTo(CType(Nothing, Object)), 1)
        assertion.is_true(f1.Equals(CObj(f1_eq)))
        assertion.is_false(f1.Equals(CObj(f2)))
        assertion.is_false(f1.Equals(CObj(s1)))
        assertion.is_false(f1.Equals(CObj(10)))
        assertion.is_false(f1.Equals(Nothing))

        Dim fc As one_of(Of Int32, non_comparable_struct) = f1.CloneT()
        assertion.is_true(fc.is_first())
        assertion.equal(fc.first(), 10)
        Dim sc As one_of(Of Int32, non_comparable_struct) = s1.CloneT()
        assertion.is_true(sc.is_second())
        assertion.equal(sc.second().value, 5)

        Dim b1 As one_of(Of non_comparable_struct, Int32) =
            one_of(Of non_comparable_struct, Int32).of_second(10)
        Dim b1_eq As one_of(Of non_comparable_struct, Int32) =
            one_of(Of non_comparable_struct, Int32).of_second(10)
        Dim b2 As one_of(Of non_comparable_struct, Int32) =
            one_of(Of non_comparable_struct, Int32).of_second(20)
        Dim a1 As one_of(Of non_comparable_struct, Int32) =
            one_of(Of non_comparable_struct, Int32).of_first(New non_comparable_struct(7))

        assertion.equal(b1.CompareTo(b1_eq), 0)
        assertion.equal(b1.CompareTo(CObj(b1_eq)), 0)
        assertion.less(b1.CompareTo(b2), 0)
        assertion.more(b2.CompareTo(b1), 0)
        assertion.less(b1.CompareTo(a1), 0)
        assertion.more(a1.CompareTo(b1), 0)
        assertion.equal(b1.CompareTo(CObj(10)), 1)
        assertion.is_true(b1.Equals(CObj(b1_eq)))
        assertion.is_false(b1.Equals(CObj(b2)))
        assertion.is_false(b1.Equals(CObj(a1)))
        assertion.is_false(b1.Equals(CObj(10)))
        assertion.is_false(b1.Equals(Nothing))

        Dim ac As one_of(Of non_comparable_struct, Int32) = a1.CloneT()
        assertion.is_true(ac.is_first())
        assertion.equal(ac.first().value, 7)
        Dim bc As one_of(Of non_comparable_struct, Int32) = b1.CloneT()
        assertion.is_true(bc.is_second())
        assertion.equal(bc.second(), 10)
    End Sub

    Private Sub New()
    End Sub
End Class
