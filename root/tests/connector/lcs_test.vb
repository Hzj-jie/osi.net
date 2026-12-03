
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.utt

Public Class lcs_test
    Inherits multithreading_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New lcs_case(), 1024), 2)
    End Sub

    Private Class lcs_case
        Inherits [case]

        Private Shared Function stupid_lcs(ByVal this As String, ByVal that As String) As String
            Dim r As String = Nothing
            For i As UInt32 = 0 To strlen(this) - 1
                For j As UInt32 = 1 To strlen(this) - i
                    Dim s As String = strmid(this, i, j)
                    If strcontains(that, s) AndAlso j > strlen(r) Then
                        r = s
                    End If
                Next
            Next
            Return r
        End Function

        Public Overrides Function run() As Boolean
            Dim a As String = Nothing
            Dim b As String = Nothing
            a = rnd_chars(rnd_int(max_uint8, CInt(max_uint8) << 1))
            b = rnd_chars(rnd_int(max_uint8, CInt(max_uint8) << 1))
            Dim s1 As String = lcs(a, b)
            Dim s2 As String = stupid_lcs(a, b)
            assertion.equal(s1, s2)
            Return True
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class lcs_bounds_test
    <attributes.test>
    Private Shared Sub lcs_preserves_outputs_on_disjoint_and_empty_inputs()
        Dim start As UInt32 = 77
        Dim len As UInt32 = 88

        assertion.is_false("abc".lcs("xyz", start, len))
        assertion.equal(start, CUInt(77))
        assertion.equal(len, CUInt(88))

        assertion.is_false((New Int32() {1, 2, 3}).lcs(New Int32() {4, 5, 6}, start, len))
        assertion.equal(start, CUInt(77))
        assertion.equal(len, CUInt(88))

        assertion.is_false("".lcs("abc", start, len))
        assertion.equal(start, CUInt(77))
        assertion.equal(len, CUInt(88))

        assertion.is_false(DirectCast(Nothing, String).lcs("abc", start, len))
        assertion.equal(start, CUInt(77))
        assertion.equal(len, CUInt(88))

        assertion.is_false(DirectCast(Nothing, Int32()).lcs(New Int32() {1}, start, len))
        assertion.equal(start, CUInt(77))
        assertion.equal(len, CUInt(88))

        assertion.is_false("abc".have_common_subsequence("xyz"))
        assertion.is_false((New Int32() {1, 2}).have_common_subsequence(New Int32() {3, 4}))

        assertion.is_true("xxabcyy".lcs("zzabcww", start, len))
        assertion.equal(start, uint32_2)
        assertion.equal(len, CUInt(3))
        assertion.is_true("xxabcyy".have_common_subsequence("zzabcww"))

        assertion.is_true((New Int32() {9, 1, 2, 8}).lcs(New Int32() {7, 1, 2, 6}, start, len))
        assertion.equal(start, uint32_1)
        assertion.equal(len, uint32_2)
        assertion.is_true((New Int32() {9, 1, 2, 8}).have_common_subsequence(New Int32() {7, 1, 2, 6}))
    End Sub

    Private NotInheritable Class eq_item
        Implements IEquatable(Of eq_item)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As eq_item) As Boolean Implements IEquatable(Of eq_item).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, eq_item))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return v
        End Function
    End Class

    <attributes.test>
    Private Shared Sub lcs_handles_non_comparable_equatable_elements()
        Dim start As UInt32 = 55
        Dim len As UInt32 = 66
        Dim a() As eq_item = {New eq_item(9), New eq_item(1), New eq_item(2), New eq_item(8)}
        Dim b() As eq_item = {New eq_item(7), New eq_item(1), New eq_item(2), New eq_item(6)}
        assertion.is_true(a.lcs(b, start, len))
        assertion.equal(start, uint32_1)
        assertion.equal(len, uint32_2)
        assertion.is_true(a.have_common_subsequence(b))

        start = 55
        len = 66
        Dim d1() As eq_item = {New eq_item(1), New eq_item(2)}
        Dim d2() As eq_item = {New eq_item(3), New eq_item(4)}
        assertion.is_false(d1.lcs(d2, start, len))
        assertion.equal(start, CUInt(55))
        assertion.equal(len, CUInt(66))
        assertion.is_false(d1.have_common_subsequence(d2))

        Dim n1() As eq_item = {New eq_item(1), Nothing, New eq_item(2)}
        Dim n2() As eq_item = {New eq_item(3), Nothing, New eq_item(2), New eq_item(4)}
        assertion.is_true(n1.lcs(n2, start, len))
        assertion.equal(start, uint32_1)
        assertion.equal(len, uint32_2)
        assertion.is_true(n1.have_common_subsequence(n2))
        assertion.is_false((New eq_item() {New eq_item(1), Nothing}).have_common_subsequence(New eq_item() {New eq_item(2), New eq_item(3)}))
    End Sub

    Private Sub New()
    End Sub
End Class
