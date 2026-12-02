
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

    Private Sub New()
    End Sub
End Class
