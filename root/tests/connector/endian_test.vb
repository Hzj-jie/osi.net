
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public Class endian_test
    Inherits [case]

    Private Shared ReadOnly int16_cases() As pair(Of Int16, Int16) = {
        pair.of(Of Int16, Int16)(&HABCDS, &HCDABS),
        pair.of(Of Int16, Int16)(&H1234S, &H3412S)
    }

    Private Shared ReadOnly uint16_cases() As pair(Of UInt16, UInt16) = {
        pair.of(Of UInt16, UInt16)(&HABCDUS, &HCDABUS),
        pair.of(Of UInt16, UInt16)(&H1234US, &H3412US)
    }

    Private Shared ReadOnly int64_cases() As pair(Of Int64, Int64) = {
        pair.of(Of Int64, Int64)(&H1234567890ABCDEFL, &HEFCDAB9078563412L),
        pair.of(Of Int64, Int64)(&H6789234510BCDEFAL, &HFADEBC1045238967L)
    }

    Private Shared ReadOnly uint64_cases() As pair(Of UInt64, UInt64) = {
        pair.of(Of UInt64, UInt64)(&H1234567890ABCDEFUL, &HEFCDAB9078563412UL),
        pair.of(Of UInt64, UInt64)(&H6789234510BCDEFAUL, &HFADEBC1045238967UL)
    }

    Private Shared ReadOnly int32_cases() As pair(Of Int32, Int32) = {
        pair.of(&H12345678, &H78563412),
        pair.of(&HABCDEF01, &H1EFCDAB)
    }

    Private Shared ReadOnly uint32_cases() As pair(Of UInt32, UInt32) = {
        pair.of(&H12345678UI, &H78563412UI),
        pair.of(&HABCDEF01UI, &H1EFCDABUI)
    }

    Private Shared ReadOnly char_cases() As pair(Of Char, Char) = {
        pair.of(ChrW(&H1234), ChrW(&H3412)),
        pair.of(ChrW(&HABCD), ChrW(&HCDAB))
    }

    Public Overrides Function run() As Boolean
        assertion.is_true(endian.supported(Of SByte)())
        assertion.is_true(endian.supported(Of Byte)())
        assertion.is_true(endian.supported(Of Int16)())
        assertion.is_true(endian.supported(Of UInt16)())
        assertion.is_true(endian.supported(Of Int32)())
        assertion.is_true(endian.supported(Of UInt32)())
        assertion.is_true(endian.supported(Of Int64)())
        assertion.is_true(endian.supported(Of UInt64)())
        assertion.is_true(endian.supported(Of Single)())
        assertion.is_true(endian.supported(Of Double)())
        assertion.is_true(endian.supported(Of Char)())
        assertion.is_false(endian.supported(Of Decimal)())
        assertion.is_false(endian.supported(Of Boolean)())
        assertion.is_false(endian.supported(Of String)())
        assertion.is_false(endian.supported(Of Object)())

        For Each b As Byte In New Byte() {0, 1, &H7F, &H80, &HFF}
            assertion.equal(endian.reverse(b), b)
            assertion.equal(endian.reverse(Of Byte)(b), b)
        Next
        For Each sb As SByte In New SByte() {-128, -1, 0, 1, 127}
            assertion.equal(endian.reverse(sb), sb)
            assertion.equal(endian.reverse(Of SByte)(sb), sb)
        Next
        For i As Int32 = 0 To array_size_i(int16_cases) - 1
            assertion.equal(endian.reverse(int16_cases(i).first), int16_cases(i).second)
            assertion.equal(endian.reverse(int16_cases(i).second), int16_cases(i).first)

            assertion.equal(endian.reverse(Of Int16)(int16_cases(i).first), int16_cases(i).second)
            assertion.equal(endian.reverse(Of Int16)(int16_cases(i).second), int16_cases(i).first)
        Next
        For i As Int32 = 0 To array_size_i(uint16_cases) - 1
            assertion.equal(endian.reverse(uint16_cases(i).first), uint16_cases(i).second)
            assertion.equal(endian.reverse(uint16_cases(i).second), uint16_cases(i).first)

            assertion.equal(endian.reverse(Of UInt16)(uint16_cases(i).first), uint16_cases(i).second)
            assertion.equal(endian.reverse(Of UInt16)(uint16_cases(i).second), uint16_cases(i).first)
        Next
        For i As Int32 = 0 To array_size_i(int32_cases) - 1
            assertion.equal(endian.reverse(int32_cases(i).first), int32_cases(i).second)
            assertion.equal(endian.reverse(int32_cases(i).second), int32_cases(i).first)

            assertion.equal(endian.reverse(Of Int32)(int32_cases(i).first), int32_cases(i).second)
            assertion.equal(endian.reverse(Of Int32)(int32_cases(i).second), int32_cases(i).first)
        Next
        For i As Int32 = 0 To array_size_i(uint32_cases) - 1
            assertion.equal(endian.reverse(uint32_cases(i).first), uint32_cases(i).second)
            assertion.equal(endian.reverse(uint32_cases(i).second), uint32_cases(i).first)

            assertion.equal(endian.reverse(Of UInt32)(uint32_cases(i).first), uint32_cases(i).second)
            assertion.equal(endian.reverse(Of UInt32)(uint32_cases(i).second), uint32_cases(i).first)
        Next
        For i As Int32 = 0 To array_size_i(int64_cases) - 1
            assertion.equal(endian.reverse(int64_cases(i).first), int64_cases(i).second)
            assertion.equal(endian.reverse(int64_cases(i).second), int64_cases(i).first)

            assertion.equal(endian.reverse(Of Int64)(int64_cases(i).first), int64_cases(i).second)
            assertion.equal(endian.reverse(Of Int64)(int64_cases(i).second), int64_cases(i).first)
        Next
        For i As Int32 = 0 To array_size_i(uint64_cases) - 1
            assertion.equal(endian.reverse(uint64_cases(i).first), uint64_cases(i).second)
            assertion.equal(endian.reverse(uint64_cases(i).second), uint64_cases(i).first)

            assertion.equal(endian.reverse(Of UInt64)(uint64_cases(i).first), uint64_cases(i).second)
            assertion.equal(endian.reverse(Of UInt64)(uint64_cases(i).second), uint64_cases(i).first)
        Next
        For i As Int32 = 0 To array_size_i(char_cases) - 1
            assertion.equal(endian.reverse(char_cases(i).first), char_cases(i).second)
            assertion.equal(endian.reverse(char_cases(i).second), char_cases(i).first)

            assertion.equal(endian.reverse(Of Char)(char_cases(i).first), char_cases(i).second)
            assertion.equal(endian.reverse(Of Char)(char_cases(i).second), char_cases(i).first)
        Next
        For Each f As Single In New Single() {0.0F, 1.5F, -123.456F}
            Dim rf As Single = endian.reverse(f)
            assertion.equal(endian.reverse(Of Single)(f), rf)
            assertion.equal(endian.reverse(rf), f)
            Dim b() As Byte = BitConverter.GetBytes(f)
            System.Array.Reverse(b)
            assertion.array_equal(BitConverter.GetBytes(rf), b)
        Next
        For Each d As Double In New Double() {0.0, 1.5, -123456.789}
            Dim rd As Double = endian.reverse(d)
            assertion.equal(endian.reverse(Of Double)(d), rd)
            assertion.equal(endian.reverse(rd), d)
            Dim b() As Byte = BitConverter.GetBytes(d)
            System.Array.Reverse(b)
            assertion.array_equal(BitConverter.GetBytes(rd), b)
        Next
        Return True
    End Function
End Class
