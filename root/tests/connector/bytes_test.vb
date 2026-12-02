
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class bytes_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        For i As Int32 = 0 To 10000
            Dim v As Int64 = rnd_int64()
            Dim be() As Byte = Nothing
            Dim le() As Byte = Nothing
            Dim a() As Byte = Nothing
            be = v.big_endian_bytes()
            le = v.little_endian_bytes()
            a = v.bytes()
            If BitConverter.IsLittleEndian Then
                assertion.array_equal(a, le)
            Else
                assertion.array_equal(a, be)
            End If
            assertion.array_equal(be.emplace_reverse(), le)
            assertion.equal(v, a.as_int64())
            assertion.equal(v, be.as_big_endian_int64())
            assertion.equal(v, le.as_little_endian_int64())
            assertion.equal(endian.reverse(v), be.as_little_endian_int64())
            assertion.equal(endian.reverse(v), le.as_big_endian_int64())
            If BitConverter.IsLittleEndian Then
                assertion.equal(endian.reverse(v), a.as_big_endian_int64())
                assertion.equal(v, le.as_int64())
                assertion.equal(endian.reverse(v), be.as_int64())
            Else
                assertion.equal(endian.reverse(v), a.as_little_endian_int64())
                assertion.equal(v, be.as_int64())
                assertion.equal(endian.reverse(v), le.as_int64())
            End If
        Next
        Return True
    End Function
End Class

<attributes.test>
Public NotInheritable Class bytes_offset_and_bounds_test
    <attributes.test>
    Private Shared Sub non_zero_offsets_and_all_integer_types()
        Dim buf(31) As Byte
        buf(0) = &HFF
        buf(1) = &HEE
        buf(2) = &HDD

        Dim off As UInt32 = 3
        Dim i16 As Int16 = &H1234S
        assertion.is_true(int16_big_endian_bytes(i16, buf, off))
        assertion.equal(off, CUInt(5))
        Dim o_i16 As Int16 = 0
        off = 3
        assertion.is_true(big_endian_bytes_int16(buf, o_i16, off))
        assertion.equal(o_i16, i16)
        assertion.equal(off, CUInt(5))

        Dim u16 As UInt16 = &HABCDUS
        off = 3
        assertion.is_true(uint16_big_endian_bytes(u16, buf, off))
        Dim o_u16 As UInt16 = 0
        assertion.is_true(big_endian_bytes_uint16(buf, CUInt(3), sizeof_uint16, o_u16))
        assertion.equal(o_u16, u16)
        off = 3
        assertion.is_true(uint16_little_endian_bytes(u16, buf, off))
        assertion.is_true(little_endian_bytes_uint16(buf, CUInt(3), sizeof_uint16, o_u16))
        assertion.equal(o_u16, u16)

        Dim i32 As Int32 = &H12345678
        off = 3
        assertion.is_true(int32_big_endian_bytes(i32, buf, off))
        Dim o_i32 As Int32 = 0
        assertion.is_true(big_endian_bytes_int32(buf, CUInt(3), sizeof_int32, o_i32))
        assertion.equal(o_i32, i32)
        off = 3
        assertion.is_true(int32_little_endian_bytes(i32, buf, off))
        assertion.is_true(little_endian_bytes_int32(buf, CUInt(3), sizeof_int32, o_i32))
        assertion.equal(o_i32, i32)

        Dim u32 As UInt32 = &H89ABCDEFUI
        off = 3
        assertion.is_true(uint32_big_endian_bytes(u32, buf, off))
        Dim o_u32 As UInt32 = 0
        assertion.is_true(big_endian_bytes_uint32(buf, CUInt(3), sizeof_uint32, o_u32))
        assertion.equal(o_u32, u32)
        off = 3
        assertion.is_true(uint32_little_endian_bytes(u32, buf, off))
        assertion.is_true(little_endian_bytes_uint32(buf, CUInt(3), sizeof_uint32, o_u32))
        assertion.equal(o_u32, u32)

        Dim i64 As Int64 = &H1122334455667788L
        off = 3
        assertion.is_true(int64_big_endian_bytes(i64, buf, off))
        Dim o_i64 As Int64 = 0
        assertion.is_true(big_endian_bytes_int64(buf, CUInt(3), sizeof_int64, o_i64))
        assertion.equal(o_i64, i64)
        off = 3
        assertion.is_true(int64_little_endian_bytes(i64, buf, off))
        assertion.is_true(little_endian_bytes_int64(buf, CUInt(3), sizeof_int64, o_i64))
        assertion.equal(o_i64, i64)

        Dim u64 As UInt64 = &H99AABBCCDDEEFF01UL
        off = 3
        assertion.is_true(uint64_big_endian_bytes(u64, buf, off))
        Dim o_u64 As UInt64 = 0
        assertion.is_true(big_endian_bytes_uint64(buf, CUInt(3), sizeof_uint64, o_u64))
        assertion.equal(o_u64, u64)
        off = 3
        assertion.is_true(uint64_little_endian_bytes(u64, buf, off))
        assertion.is_true(little_endian_bytes_uint64(buf, CUInt(3), sizeof_uint64, o_u64))
        assertion.equal(o_u64, u64)

        assertion.equal(array_size(int16_little_endian_bytes(i16)), sizeof_int16)
        assertion.equal(array_size(uint16_little_endian_bytes(u16)), sizeof_uint16)
        assertion.equal(array_size(int32_little_endian_bytes(i32)), sizeof_int32)
        assertion.equal(array_size(uint32_little_endian_bytes(u32)), sizeof_uint32)
        assertion.equal(array_size(int64_little_endian_bytes(i64)), sizeof_int64)
        assertion.equal(array_size(uint64_little_endian_bytes(u64)), sizeof_uint64)

        assertion.is_false(bytes_int32(buf, max_uint32, sizeof_int32, o_i32))
        assertion.is_false(big_endian_bytes_int32(buf, max_uint32, sizeof_int32, o_i32))
        assertion.is_false(little_endian_bytes_int32(buf, max_uint32, sizeof_int32, o_i32))
        off = max_uint32
        assertion.is_false(int32_bytes(i32, buf, off))
        assertion.is_false(int32_big_endian_bytes(i32, buf, off))
        assertion.is_false(int32_little_endian_bytes(i32, buf, off))
    End Sub

    <attributes.test>
    Private Shared Sub entire_bytes_preserves_output_on_short_and_oversized_arrays()
        Dim i32_bytes() As Byte = int32_bytes(&H12345678)
        Dim o_i32 As Int32 = -999
        assertion.is_false(entire_bytes_int32(New Byte() {1, 2, 3}, o_i32))
        assertion.equal(o_i32, -999)
        assertion.is_false(entire_bytes_int32(array_concat(i32_bytes, New Byte() {9}), o_i32))
        assertion.equal(o_i32, -999)
        assertion.is_true(entire_bytes_int32(i32_bytes, o_i32))
        assertion.equal(o_i32, &H12345678)

        Dim u32_be() As Byte = uint32_big_endian_bytes(&H89ABCDEFUI)
        Dim o_u32 As UInt32 = 777UI
        assertion.is_false(entire_big_endian_bytes_uint32(New Byte() {1, 2}, o_u32))
        assertion.equal(o_u32, 777UI)
        assertion.is_false(entire_big_endian_bytes_uint32(array_concat(u32_be, New Byte() {0}), o_u32))
        assertion.equal(o_u32, 777UI)
        assertion.is_true(entire_big_endian_bytes_uint32(u32_be, o_u32))
        assertion.equal(o_u32, &H89ABCDEFUI)

        Dim i64_le() As Byte = int64_little_endian_bytes(&H1122334455667788L)
        Dim o_i64 As Int64 = -123456L
        assertion.is_false(entire_little_endian_bytes_int64(New Byte() {1, 2, 3, 4}, o_i64))
        assertion.equal(o_i64, -123456L)
        assertion.is_false(entire_little_endian_bytes_int64(array_concat(i64_le, New Byte() {1}), o_i64))
        assertion.equal(o_i64, -123456L)
        assertion.is_true(entire_little_endian_bytes_int64(i64_le, o_i64))
        assertion.equal(o_i64, &H1122334455667788L)

        Dim b_bytes() As Byte = bool_bytes(False)
        Dim o_bool As Boolean = True
        assertion.is_false(entire_bytes_bool(New Byte() {}, o_bool))
        assertion.is_true(o_bool)
        assertion.is_false(entire_bytes_bool(array_concat(b_bytes, New Byte() {1}), o_bool))
        assertion.is_true(o_bool)
        assertion.is_true(entire_bytes_bool(b_bytes, o_bool))
        assertion.is_false(o_bool)

        Dim c_bytes() As Byte = char_bytes("A"c)
        Dim o_char As Char = "Z"c
        assertion.is_false(entire_bytes_char(New Byte() {1}, o_char))
        assertion.equal(o_char, "Z"c)
        assertion.is_false(entire_bytes_char(array_concat(c_bytes, New Byte() {2}), o_char))
        assertion.equal(o_char, "Z"c)
        assertion.is_true(entire_bytes_char(c_bytes, o_char))
        assertion.equal(o_char, "A"c)
    End Sub

    Private Sub New()
    End Sub
End Class
