
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class div_rem_uint64_uint32_test
    Private Shared Sub run_case(ByVal dividend As UInt64, ByVal divisor As UInt32)
        Dim result As UInt64 = 0
        Dim remainder As UInt32 = 0
        result = dividend.div_rem(divisor, remainder)
        assertion.equal(dividend, result * divisor + remainder, dividend, " / ", divisor)
    End Sub

    <command_line_specified>
    <test>
    Private Shared Sub all()
        For i As UInt64 = 0 To max_uint64 - uint64_1
            For j As UInt32 = 0 To max_uint32 - uint32_1
                run_case(i + uint64_1, j + uint32_1)
            Next
        Next
    End Sub

    <test>
    Private Shared Sub predefined()
        run_case(max_uint64, max_uint32)
        run_case(max_uint64 - uint64_1, max_uint32)
        run_case(max_uint64, 2)
        run_case(max_uint64 - uint64_1, 2)
    End Sub

    <test>
    <repeat(10000000)>
    Private Shared Sub random()
        run_case(rnd_uint64(), rnd_uint(uint32_1, max_uint32))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class sqrt_test
    Private Shared Sub verify_int64_around(ByVal k As Int64)
        Dim sq As Int64 = k * k
        assertion.equal((sq - 1L).sqrt(), k - 1L)
        assertion.equal(sq.sqrt(), k)
        assertion.equal((sq + 1L).sqrt(), k)
    End Sub

    Private Shared Sub verify_uint64_around(ByVal k As UInt64)
        Dim sq As UInt64 = k * k
        assertion.equal((sq - uint64_1).sqrt(), k - uint64_1)
        assertion.equal(sq.sqrt(), k)
        assertion.equal((sq + uint64_1).sqrt(), k)
    End Sub

    <test>
    Private Shared Sub int64_and_uint64_exact_and_large_values()
        assertion.equal(0L.sqrt(), 0L)
        assertion.equal(1L.sqrt(), 1L)
        assertion.equal(2L.sqrt(), 1L)
        assertion.equal(3L.sqrt(), 1L)
        assertion.equal(4L.sqrt(), 2L)
        assertion.equal(max_int64.sqrt(), 3037000499L)

        assertion.equal(uint64_0.sqrt(), uint64_0)
        assertion.equal(uint64_1.sqrt(), uint64_1)
        assertion.equal(CULng(2).sqrt(), uint64_1)
        assertion.equal(CULng(3).sqrt(), uint64_1)
        assertion.equal(CULng(4).sqrt(), CULng(2))
        assertion.equal(max_uint64.sqrt(), CULng(max_uint32))

        verify_int64_around(100000001L)
        verify_int64_around(134217728L)
        verify_int64_around(134217729L)
        verify_int64_around(3037000499L)

        verify_uint64_around(67108865UL)
        verify_uint64_around(134217729UL)
        verify_uint64_around(3037000500UL)
        verify_uint64_around(CULng(max_uint32))
    End Sub

    Private Sub New()
    End Sub
End Class
