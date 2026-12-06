
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.utt

Public Class non_integer_overflow_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.equal(int8_uint8(CSByte(0)), CByte(0))
        assertion.equal(uint8_int8(CByte(0)), CSByte(0))
        assertion.equal(int8_uint8(max_int8), CByte(max_int8))
        assertion.equal(uint8_int8(CByte(max_int8)), max_int8)
        assertion.equal(int8_uint8(-1), max_uint8)
        assertion.equal(int8_uint8(min_int8), max_int8 + 1)
        assertion.equal(uint8_int8(max_uint8), -1)
        assertion.equal(uint8_int8(max_int8 + 1), min_int8)
        assertion.equal(byte_int8(CByte(0)), CSByte(0))
        assertion.equal(byte_int8(CByte(max_int8)), max_int8)
        assertion.equal(byte_int8(CByte(CInt(max_int8) + 1)), min_int8)
        assertion.equal(byte_int8(max_uint8), CSByte(-1))
        assertion.equal(int8_byte(CSByte(0)), CByte(0))
        assertion.equal(int8_byte(max_int8), CByte(max_int8))
        assertion.equal(int8_byte(min_int8), CByte(CInt(max_int8) + 1))
        assertion.equal(int8_byte(CSByte(-1)), max_uint8)
        assertion.equal(byte_sbyte(CByte(0)), CSByte(0))
        assertion.equal(byte_sbyte(CByte(max_int8)), max_int8)
        assertion.equal(byte_sbyte(CByte(CInt(max_int8) + 1)), min_int8)
        assertion.equal(byte_sbyte(max_uint8), CSByte(-1))
        assertion.equal(sbyte_byte(CSByte(0)), CByte(0))
        assertion.equal(sbyte_byte(max_int8), CByte(max_int8))
        assertion.equal(sbyte_byte(min_int8), CByte(CInt(max_int8) + 1))
        assertion.equal(sbyte_byte(CSByte(-1)), max_uint8)
        assertion.equal(byte_uint8(CByte(0)), CByte(0))
        assertion.equal(byte_uint8(max_uint8), max_uint8)
        assertion.equal(uint8_byte(CByte(0)), CByte(0))
        assertion.equal(uint8_byte(max_uint8), max_uint8)
        assertion.equal(int16_uint16(CShort(0)), CUShort(0))
        assertion.equal(uint16_int16(CUShort(0)), CShort(0))
        assertion.equal(int16_uint16(max_int16), CUShort(max_int16))
        assertion.equal(uint16_int16(CUShort(max_int16)), max_int16)
        assertion.equal(int16_uint16(-1), max_uint16)
        assertion.equal(int16_uint16(min_int16), max_int16 + 1)
        assertion.equal(uint16_int16(max_uint16), -1)
        assertion.equal(uint16_int16(max_int16 + 1), min_int16)
        assertion.equal(int32_uint32(0), CUInt(0))
        assertion.equal(uint32_int32(CUInt(0)), 0)
        assertion.equal(int32_uint32(max_int32), CUInt(max_int32))
        assertion.equal(uint32_int32(CUInt(max_int32)), max_int32)
        assertion.equal(int32_uint32(-1), max_uint32)
        assertion.equal(int32_uint32(min_int32), CUInt(max_int32) + 1)
        assertion.equal(uint32_int32(max_uint32), -1)
        assertion.equal(uint32_int32(CUInt(max_int32) + 1), min_int32)
        assertion.equal(int64_uint64(CLng(0)), CULng(0))
        assertion.equal(uint64_int64(CULng(0)), CLng(0))
        assertion.equal(int64_uint64(max_int64), CULng(max_int64))
        assertion.equal(uint64_int64(CULng(max_int64)), max_int64)
        assertion.equal(int64_uint64(-1), max_uint64)
        assertion.equal(int64_uint64(min_int64), CULng(max_int64) + 1)
        assertion.equal(uint64_int64(max_uint64), -1)
        assertion.equal(uint64_int64(CULng(max_int64) + 1), min_int64)

        For i As Int32 = 0 To 1024 * 32 - 1
            Dim a As SByte = CSByte(rnd_int(min_int8, max_int8 + 1))
            assertion.equal(uint8_int8(int8_uint8(a)), a)
            assertion.equal(byte_int8(int8_byte(a)), a)
            assertion.equal(byte_sbyte(sbyte_byte(a)), a)
            Dim b As Int16 = CShort(rnd_int(min_int16, max_int16 + 1))
            assertion.equal(uint16_int16(int16_uint16(b)), b)
            Dim c As Int32 = CInt(rnd_int64(min_int32, CLng(max_int32) + 1))
            assertion.equal(uint32_int32(int32_uint32(c)), c)
            'did not cover maxInt64, which was covered before
            Dim d As Int64 = CLng(rnd_int64(min_int64, max_int64))
            assertion.equal(uint64_int64(int64_uint64(d)), d)

            Dim ua As Byte = CByte(rnd_int(min_uint8, CInt(max_uint8) + 1))
            assertion.equal(int8_uint8(uint8_int8(ua)), ua)
            assertion.equal(int8_byte(byte_int8(ua)), ua)
            assertion.equal(sbyte_byte(byte_sbyte(ua)), ua)
            assertion.equal(uint8_byte(byte_uint8(ua)), ua)
            assertion.equal(byte_uint8(uint8_byte(ua)), ua)
            Dim ub As UInt16 = CUShort(rnd_int(min_uint16, CInt(max_uint16) + 1))
            assertion.equal(int16_uint16(uint16_int16(ub)), ub)
            Dim uc As UInt32 = CUInt(rnd_int64(min_uint32, CLng(max_uint32) + 1))
            assertion.equal(int32_uint32(uint32_int32(uc)), uc)
            Dim ud As UInt64 = rnd_uint64(min_uint64, max_uint64)
            assertion.equal(int64_uint64(uint64_int64(ud)), ud)
        Next

        Return True
    End Function
End Class
