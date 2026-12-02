
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class shuffle_test
    <test>
    Private Shared Sub primitive_type()
        Dim v() As Int32 = Nothing
        v = rnd_ints(100)
        Dim o() As Int32 = Nothing
        o = v.shuffle()
        assertion.not_reference_equal(v, o)
        assertion.array_not_equal(v, o)
    End Sub

    <test>
    Private Shared Sub reference_type()
        Dim v() As String = Nothing
        ReDim v(100)
        For i As Int32 = 0 To array_size_i(v) - 1
            v(i) = rnd_ascii_display_chars(20)
        Next
        Dim o() As String = Nothing
        o = v.shuffle()
        assertion.not_reference_equal(v, o)
        assertion.array_not_equal(v, o)
    End Sub

    <test>
    Private Shared Sub preserves_multiset_and_inplace_identity()
        Dim orig() As Int32 = {5, 1, 4, 1, 3, 2, 2, 0}
        Dim expected() As Int32 = copy(orig)
        Array.Sort(expected)

        Dim r As New System.Random(12345)
        Dim out_copy() As Int32 = orig.shuffle(r)
        assertion.not_reference_equal(out_copy, orig)
        assertion.array_equal(orig, {5, 1, 4, 1, 3, 2, 2, 0})
        Array.Sort(out_copy)
        assertion.array_equal(out_copy, expected)

        Dim inplace_arr() As Int32 = copy(orig)
        Dim inplace_ret() As Int32 = inplace_arr.inplace_shuffle(r)
        assertion.reference_equal(inplace_ret, inplace_arr)
        Array.Sort(inplace_arr)
        assertion.array_equal(inplace_arr, expected)
    End Sub

    <test>
    Private Shared Sub handles_null_empty_and_single_element()
        Dim r As New System.Random(12345)
        assertion.is_null(DirectCast(Nothing, Int32()).inplace_shuffle(r))
        assertion.is_null(DirectCast(Nothing, Int32()).shuffle(r))

        Dim empty() As Int32 = New Int32(-1) {}
        assertion.reference_equal(empty.inplace_shuffle(r), empty)
        assertion.equal(array_size_i(empty.shuffle(r)), 0)

        Dim one() As Int32 = {42}
        assertion.reference_equal(one.inplace_shuffle(r), one)
        assertion.array_equal(one, {42})
        Dim one_copy() As Int32 = one.shuffle(r)
        assertion.not_reference_equal(one_copy, one)
        assertion.array_equal(one_copy, {42})
    End Sub

    <test>
    Private Shared Sub three_element_permutations_are_uniform()
        Dim r As New System.Random(12345)
        Dim counts(5) As Int32
        For i As Int32 = 0 To 60000 - 1
            Dim a() As Int32 = {0, 1, 2}
            a.inplace_shuffle(r)
            Select Case a(0) * 9 + a(1) * 3 + a(2)
                Case 5
                    counts(0) += 1
                Case 7
                    counts(1) += 1
                Case 11
                    counts(2) += 1
                Case 15
                    counts(3) += 1
                Case 19
                    counts(4) += 1
                Case 21
                    counts(5) += 1
                Case Else
                    assertion.is_true(False)
            End Select
        Next
        For i As Int32 = 0 To 5
            assertion.more_or_equal(counts(i), 9500)
            assertion.less_or_equal(counts(i), 10500)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
