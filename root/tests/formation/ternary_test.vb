
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class ternary_test
    <test>
    Private Shared Sub states_operators_reverse_and_clone()
        Dim def As ternary
        assertion.is_true(def = ternary.unknown)
        assertion.is_true(ternary.unknown.unknown_())
        assertion.is_false(ternary.unknown.notunknown())
        assertion.is_false(ternary.unknown.true_())
        assertion.is_true(ternary.unknown.nottrue())
        assertion.is_false(ternary.unknown.false_())
        assertion.is_true(ternary.unknown.notfalse())

        assertion.is_true(ternary.true.true_())
        assertion.is_false(ternary.true.nottrue())
        assertion.is_false(ternary.true.false_())
        assertion.is_true(ternary.true.notfalse())
        assertion.is_false(ternary.true.unknown_())
        assertion.is_true(ternary.true.notunknown())

        assertion.is_true(ternary.false.false_())
        assertion.is_false(ternary.false.notfalse())
        assertion.is_false(ternary.false.true_())
        assertion.is_true(ternary.false.nottrue())
        assertion.is_false(ternary.false.unknown_())
        assertion.is_true(ternary.false.notunknown())

        assertion.is_true(ternary.unknown <> ternary.true)
        assertion.is_true(ternary.unknown <> ternary.false)
        assertion.is_true(ternary.true <> ternary.false)

        Dim from_true As ternary = True
        Dim from_false As ternary = False
        assertion.is_true(from_true = ternary.true)
        assertion.is_true(from_false = ternary.false)
        assertion.is_true(CBool(ternary.true))
        assertion.is_false(CBool(ternary.false))
        assertion.is_false(Not ternary.true)
        assertion.is_true(Not ternary.false)

        assertion.is_true(ternary.true.reverse() = ternary.false)
        assertion.is_true(ternary.false.reverse() = ternary.true)
        assertion.is_true(ternary.unknown.reverse() = ternary.unknown)

        assertion.is_true(ternary.true.CloneT() = ternary.true)
        assertion.is_true(ternary.false.CloneT() = ternary.false)
        assertion.is_true(ternary.unknown.CloneT() = ternary.unknown)
        assertion.equal(DirectCast(ternary.true, ICloneable).Clone(), DirectCast(ternary.true, Object))
        assertion.equal(DirectCast(ternary.false, ICloneable).Clone(), DirectCast(ternary.false, Object))
        assertion.equal(DirectCast(ternary.unknown, ICloneable).Clone(), DirectCast(ternary.unknown, Object))
    End Sub

    <test>
    Private Shared Sub compare_to_ternary_and_object()
        Dim vals() As ternary = {ternary.unknown, ternary.true, ternary.false}
        For i As Int32 = 0 To vals.Length - 1
            For j As Int32 = 0 To vals.Length - 1
                Dim cmp As Int32 = vals(i).CompareTo(vals(j))
                If i = j Then
                    assertion.equal(cmp, 0)
                ElseIf i < j Then
                    assertion.less(cmp, 0)
                Else
                    assertion.more(cmp, 0)
                End If
                assertion.equal(vals(i).CompareTo(DirectCast(vals(j), Object)), cmp)
            Next

            assertion.equal(vals(i).CompareTo(DirectCast(Nothing, Object)), 1)
            assertion.equal(vals(i).CompareTo(DirectCast("abc", Object)), 1)
            assertion.equal(vals(i).CompareTo(DirectCast(0, Object)), 1)
            assertion.equal(vals(i).CompareTo(DirectCast(True, Object)), 1)
            assertion.equal(vals(i).CompareTo(DirectCast(False, Object)), 1)
            assertion.equal(vals(i).CompareTo(New Object()), 1)
        Next
    End Sub

    <test>
    Private Shared Sub equals_and_get_hash_code()
        Dim vals() As ternary = {ternary.unknown, ternary.true, ternary.false}
        For i As Int32 = 0 To vals.Length - 1
            For j As Int32 = 0 To vals.Length - 1
                Dim eq As Boolean = (i = j)
                assertion.equal(vals(i).Equals(vals(j)), eq)
                assertion.equal(DirectCast(vals(i), IEquatable(Of ternary)).Equals(vals(j)), eq)
                assertion.equal(vals(i).Equals(DirectCast(vals(j), Object)), eq)
                If eq Then
                    assertion.equal(vals(i).GetHashCode(), vals(j).GetHashCode())
                Else
                    assertion.not_equal(vals(i).GetHashCode(), vals(j).GetHashCode())
                End If
            Next

            Dim cloned As ternary = vals(i).CloneT()
            assertion.is_true(vals(i).Equals(cloned))
            assertion.equal(vals(i).GetHashCode(), cloned.GetHashCode())

            assertion.is_false(vals(i).Equals(DirectCast(Nothing, Object)))
            assertion.is_false(vals(i).Equals(DirectCast(True, Object)))
            assertion.is_false(vals(i).Equals(DirectCast(False, Object)))
            assertion.is_false(vals(i).Equals(DirectCast(0, Object)))
            assertion.is_false(vals(i).Equals(DirectCast(1, Object)))
            assertion.is_false(vals(i).Equals(DirectCast(2, Object)))
            assertion.is_false(vals(i).Equals(DirectCast("abc", Object)))
            assertion.is_false(vals(i).Equals(New Object()))
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
