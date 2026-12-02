
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class to_uint32_test
    Inherits [case]

    Private Shared Function _byte_to_uint32_case() As Boolean
        Dim x As New _byte_to_uint32()
        For i As UInt16 = min_uint8 To max_uint8
            assertion.equal(x.reverse(x(CByte(i))), i)
        Next
        Return True
    End Function

    Private Shared Function _int16_to_uint32_case() As Boolean
        Dim x As New _int16_to_uint32()
        For i As Int32 = min_int16 To max_int16
            assertion.equal(x.reverse(x(CShort(i))), i)
        Next
        Return True
    End Function

    Private Shared Function _uint16_to_uint32_case() As Boolean
        Dim x As New _uint16_to_uint32()
        For i As UInt32 = min_uint16 To max_uint16
            assertion.equal(x.reverse(x(CUShort(i))), i)
        Next
        Return True
    End Function

    Private Shared Function _int64_to_uint32_case() As Boolean
        Dim x As New _int64_to_uint32()
        Dim m As Int64 = CLng(max_uint32)
        assertion.equal(x(0L), uint32_0)
        assertion.equal(x(1L), uint32_1)
        assertion.equal(x(m - 1L), max_uint32 - uint32_1)
        assertion.equal(x(m), uint32_0)
        assertion.equal(x(-1L), max_uint32 - uint32_1)
        assertion.equal(x(-m), uint32_0)
        assertion.equal(x(-2L * m), uint32_0)

        For Each k As Int64 In {min_int64, -2L * m - 1L, -2L * m, -m - 1L, -m, -1L, 0L, 1L, m - 1L, m, max_int64}
            Dim u As UInt32 = x(k)
            assertion.less(u, max_uint32, k)
            assertion.equal(x.reverse(u), CLng(u), k)
            If k <= max_int64 - m Then
                assertion.equal(x(k + m), u, k)
            End If
        Next
        Return True
    End Function

    Private Shared Function _uint32_to_uint32_case() As Boolean
        Dim x As New _uint32_to_uint32()
        assertion.equal(x.reverse(x(min_uint32)), min_uint32)
        assertion.equal(x.reverse(x(uint32_0)), uint32_0)
        assertion.equal(x.reverse(x(max_uint32)), max_uint32)
        Return True
    End Function

    Private Shared Function _int32_to_uint32_case() As Boolean
        Dim x As New _int32_to_uint32()
        assertion.equal(x.reverse(x(min_int32)), min_int32)
        assertion.equal(x.reverse(x(0)), 0)
        assertion.equal(x.reverse(x(max_int32)), max_int32)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return _byte_to_uint32_case() AndAlso
               _int16_to_uint32_case() AndAlso
               _uint16_to_uint32_case() AndAlso
               _int64_to_uint32_case() AndAlso
               _uint32_to_uint32_case() AndAlso
               _int32_to_uint32_case()
    End Function
End Class
