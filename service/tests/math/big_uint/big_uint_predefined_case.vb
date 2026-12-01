
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.utt
Imports osi.service.math

Friend NotInheritable Class big_uint_predefined_case
    Inherits [case]

    Private Shared Function case1() As Boolean
        Dim r As New big_uint()
        Dim exp As UInt64 = 0
        For i As Int32 = 1 To 5000001
            exp += CUInt(i)
            Dim x As New big_uint(CUInt(i))
            r.add(x)
            Dim overflow As Boolean = False
            If Not assertion.equal(x.as_int32(overflow), i) Then
                Return False
            End If
            If Not assertion.equal(r.as_uint64(overflow), exp, i) Then
                Return False
            End If
            assertion.is_false(overflow)
        Next
        Return True
    End Function

    Private Shared Function case2() As Boolean
        Dim l As New big_uint(10)
        l.factorial()
        assertion.equal(l, New big_uint(3628800))
        l = New big_uint(11)
        l.factorial()
        assertion.equal(l, New big_uint(39916800))
        Return True
    End Function

    Private Shared Function case3() As Boolean
        Dim l As New big_uint(10)
        Dim r As New big_uint(13)
        Dim overflow As Boolean = False
        l.sub(r, overflow)
        assertion.is_true(overflow)
        assertion.equal(l.as_uint32(overflow), CUInt(4294967293))
        assertion.is_false(overflow)
        Return True
    End Function

    Private Shared Function case4() As Boolean
        Dim l As New big_uint(10)
        l *= (max_uint32 + 1UL)
        Dim r As New big_uint(13)
        r *= (max_uint32 + 1UL)
        Dim overflow As Boolean = False
        l.sub(r, overflow)
        assertion.is_true(overflow)
        assertion.equal(l.as_uint64(overflow), 4294967293UL * (max_uint32 + 1UL))
        assertion.is_false(overflow)
        Return True
    End Function

    Private Shared Function case5() As Boolean
        Dim x As big_uint = big_uint.random()
        assertion.equal(x ^ uint32_1, x)
        Return True
    End Function

    Private Shared Function case6() As Boolean
        Dim z As New big_uint()
        assertion.is_true(z.and(New big_uint(5)).is_zero())
        assertion.is_true(z.or(New big_uint(5)).is_zero())
        assertion.is_true(z.xor(New big_uint(5)).is_zero())
        assertion.is_true(z.or(Nothing).is_zero())
        assertion.is_true((New big_uint(5)).and(Nothing).is_zero())
        assertion.is_true((New big_uint(5)).and(big_uint.zero()).is_zero())
        assertion.equal((New big_uint(5)).or(Nothing), New big_uint(5))
        assertion.equal((New big_uint(5)).xor(Nothing), New big_uint(5))

        Dim m As New big_uint(max_uint32)
        assertion.is_true(m.not().is_zero())
        assertion.equal(m.bit_count(), uint64_0)

        Dim b1 As New big_uint(&H80000000UI)
        b1.setbit(0, False)
        assertion.is_true(b1.is_zero())
        assertion.equal(b1.bit_count(), uint64_0)

        Dim b2 As New big_uint(1)
        b2.setrbit(0, False)
        assertion.is_true(b2.is_zero())
        assertion.equal(b2.bit_count(), uint64_0)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return case1() AndAlso
               case2() AndAlso
               case3() AndAlso
               case4() AndAlso
               case5() AndAlso
               case6()
    End Function
End Class
