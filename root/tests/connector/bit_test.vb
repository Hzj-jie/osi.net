
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.utt

Public Class bit_test
    Inherits [case]

    Private Shared Function bytes_str(ByVal buff() As Byte) As String
        Dim r As String = Nothing
        For i As Int32 = 0 To array_size(buff) - 1
            Dim b As Byte = buff(i)
            For j As Int32 = 0 To bit_count_in_byte - 1
                r += If(b > max_int8, character._1, character._0)
                b <<= 1
            Next
        Next
        Return r
    End Function

    Private Shared Function bit_num_case() As Boolean
        Dim buff() As Byte = Nothing
        Do
            Dim a As Int64 = 0
            buff = int64_bytes(max_int64)
            assertion.is_true(bytes_str(buff).bit_int64(a))
            assertion.equal(a, max_int64)

            Dim b As UInt64 = 0
            buff = uint64_bytes(max_uint64)
            assertion.is_true(bytes_str(buff).bit_uint64(b))
            assertion.equal(b, max_uint64)
        Loop While False

        For i As Int32 = 0 To 1024 * 32 - 1
            Dim a As SByte = 0
            Dim aa As SByte = 0
            a = rnd_int(min_int8, max_int8 + 1)
            buff = int8_bytes(a)
            assertion.is_true(bytes_str(buff).bit_int8(aa))
            assertion.equal(a, aa)

            Dim b As Byte = 0
            Dim bb As Byte = 0
            b = rnd_int(0, max_uint8 + 1)
            buff = uint8_bytes(b)
            assertion.is_true(bytes_str(buff).bit_uint8(bb))
            assertion.equal(b, bb)

            Dim c As Int16 = 0
            Dim cc As Int16 = 0
            c = rnd_int(min_int16, max_int16 + 1)
            buff = int16_bytes(c)
            assertion.is_true(bytes_str(buff).bit_int16(cc))
            assertion.equal(c, cc)

            Dim d As UInt16 = 0
            Dim dd As UInt16 = 0
            d = rnd_int(0, max_uint16 + 1)
            buff = uint16_bytes(d)
            assertion.is_true(bytes_str(buff).bit_uint16(dd))
            assertion.equal(d, dd)

            Dim e As Int32 = 0
            Dim ee As Int32 = 0
            e = rnd_int64(min_int32, CLng(max_int32) + 1)
            buff = int32_bytes(e)
            assertion.is_true(bytes_str(buff).bit_int32(ee))
            assertion.equal(e, ee)

            Dim f As UInt32 = 0
            Dim ff As UInt32 = 0
            f = rnd_int64(0, CLng(max_uint32) + 1)
            buff = uint32_bytes(f)
            assertion.is_true(bytes_str(buff).bit_uint32(ff))
            assertion.equal(f, ff)

            Dim g As Int64 = 0
            Dim gg As Int64 = 0
            'maxInt64 is covered above
            g = rnd_int64(min_int64, max_int64)
            buff = int64_bytes(g)
            assertion.is_true(bytes_str(buff).bit_int64(gg))
            assertion.equal(g, gg)

            Dim h As UInt64 = 0
            Dim hh As UInt64 = 0
            'maxUInt64 is covered above
            h = rnd_uint64(0, max_uint64)
            buff = uint64_bytes(h)
            assertion.is_true(bytes_str(buff).bit_uint64(hh))
            assertion.equal(h, hh)
        Next

        assertion.is_false("2".bit_int8(Nothing))
        assertion.is_false("2".bit_uint8(Nothing))
        assertion.is_false("2".bit_int16(Nothing))
        assertion.is_false("2".bit_uint16(Nothing))
        assertion.is_false("2".bit_int32(Nothing))
        assertion.is_false("2".bit_uint32(Nothing))
        assertion.is_false("2".bit_int64(Nothing))
        assertion.is_false("2".bit_uint64(Nothing))

        For Each empty_s As String In {"", CType(Nothing, String)}
            assertion.is_false(empty_s.bit_int8(Nothing))
            assertion.is_false(empty_s.bit_uint8(Nothing))
            assertion.is_false(empty_s.bit_int16(Nothing))
            assertion.is_false(empty_s.bit_uint16(Nothing))
            assertion.is_false(empty_s.bit_int32(Nothing))
            assertion.is_false(empty_s.bit_uint32(Nothing))
            assertion.is_false(empty_s.bit_int64(Nothing))
            assertion.is_false(empty_s.bit_uint64(Nothing))
        Next

        assertion.is_false("11111111".bit_int16(Nothing))
        assertion.is_false("11111111".bit_uint16(Nothing))
        assertion.is_false("11111111".bit_int32(Nothing))
        assertion.is_false("11111111".bit_uint32(Nothing))
        assertion.is_false("11111111".bit_int64(Nothing))
        assertion.is_false("11111111".bit_uint64(Nothing))

        assertion.is_false("1111111111111111".bit_int32(Nothing))
        assertion.is_false("1111111111111111".bit_uint32(Nothing))
        assertion.is_false("1111111111111111".bit_int64(Nothing))
        assertion.is_false("1111111111111111".bit_uint64(Nothing))

        assertion.is_false("11111111111111111111111111111111".bit_int64(Nothing))
        assertion.is_false("11111111111111111111111111111111".bit_uint64(Nothing))

        assertion.is_false("1111111".bit_int8(Nothing))
        assertion.is_false("11111112".bit_int8(Nothing))
        assertion.is_false("111111111".bit_int8(Nothing))
        assertion.is_false("1111111111111111".bit_int8(Nothing))

        assertion.is_false("1111111".bit_uint8(Nothing))
        assertion.is_false("11111112".bit_uint8(Nothing))
        assertion.is_false("111111111".bit_uint8(Nothing))
        assertion.is_false("1111111111111111".bit_uint8(Nothing))

        assertion.is_false("111111111111111".bit_int16(Nothing))
        assertion.is_false("1111111111111112".bit_int16(Nothing))
        assertion.is_false("11111111111111111".bit_int16(Nothing))
        assertion.is_false("11111111111111111111111111111111".bit_int16(Nothing))

        assertion.is_false("111111111111111".bit_uint16(Nothing))
        assertion.is_false("1111111111111112".bit_uint16(Nothing))
        assertion.is_false("11111111111111111".bit_uint16(Nothing))
        assertion.is_false("11111111111111111111111111111111".bit_uint16(Nothing))

        assertion.is_false("1111111111111111111111111111111".bit_int32(Nothing))
        assertion.is_false("11111111111111111111111111111112".bit_int32(Nothing))
        assertion.is_false("111111111111111111111111111111111".bit_int32(Nothing))
        assertion.is_false("1111111111111111111111111111111111111111111111111111111111111111".bit_int32(Nothing))

        assertion.is_false("1111111111111111111111111111111".bit_uint32(Nothing))
        assertion.is_false("11111111111111111111111111111112".bit_uint32(Nothing))
        assertion.is_false("111111111111111111111111111111111".bit_uint32(Nothing))
        assertion.is_false("1111111111111111111111111111111111111111111111111111111111111111".bit_uint32(Nothing))

        assertion.is_false("111111111111111111111111111111111111111111111111111111111111111".bit_int64(Nothing))
        assertion.is_false("1111111111111111111111111111111111111111111111111111111111111112".bit_int64(Nothing))
        assertion.is_false("11111111111111111111111111111111111111111111111111111111111111111".bit_int64(Nothing))
        assertion.is_false(strcat("1111111111111111111111111111111111111111111111111111111111111111",
                            "1111111111111111111111111111111111111111111111111111111111111111").bit_int64(Nothing))

        assertion.is_false("111111111111111111111111111111111111111111111111111111111111111".bit_uint64(Nothing))
        assertion.is_false("1111111111111111111111111111111111111111111111111111111111111112".bit_uint64(Nothing))
        assertion.is_false("11111111111111111111111111111111111111111111111111111111111111111".bit_uint64(Nothing))
        assertion.is_false(strcat("1111111111111111111111111111111111111111111111111111111111111111",
                            "1111111111111111111111111111111111111111111111111111111111111111").bit_uint64(Nothing))
        Dim bit_buff(2) As Byte
        assertion.is_true("1010101001010101".bit_bytes(bit_buff, 1))
        assertion.array_equal(bit_buff, {0, &HAA, &H55})
        assertion.is_false("10101010".bit_bytes(bit_buff, -1))
        assertion.is_false("10101010".bit_bytes(bit_buff, max_int32))
        assertion.is_false("1010101".bit_bytes(bit_buff, 0))
        assertion.is_false("10101012".bit_bytes(bit_buff, 0))

        Dim sentinel_buff() As Byte = {&H11, &H22, &H33, &H44}
        assertion.is_false("1010X010".bit_bytes(sentinel_buff, 0))
        assertion.array_equal(sentinel_buff, {&H11, &H22, &H33, &H44})
        assertion.is_false("010101010101X000".bit_bytes(sentinel_buff, 0))
        assertion.array_equal(sentinel_buff, {&H11, &H22, &H33, &H44})
        assertion.is_false("010101011111000010101012".bit_bytes(sentinel_buff, 1))
        assertion.array_equal(sentinel_buff, {&H11, &H22, &H33, &H44})

        Dim s8 As SByte = -42
        assertion.is_false("0101X010".bit_int8(s8))
        assertion.equal(s8, CSByte(-42))
        Dim u8 As Byte = &H5A
        assertion.is_false("0101X010".bit_uint8(u8))
        assertion.equal(u8, CByte(&H5A))
        Return True
    End Function

    Private Shared Function _1count_case() As Boolean
        For i As Int32 = sizeof_int8 \ sizeof_int8 To sizeof_int64 \ sizeof_int8
            For j As Int32 = 0 To 1024 * 32 - 1
                Dim s As String = Nothing
                Dim c As Byte = 0
                For k As Int32 = 0 To i - 1
                    For l As Int32 = 0 To bit_count_in_byte - 1
                        Dim v As Boolean = rnd_bool()
                        s += If(v, character._0, character._1)
                        c += If(v, 0, 1)
                    Next
                Next
                If i = 1 Then
                    Dim a As SByte = 0
                    Dim b As Byte = 0
                    assertion.is_true(s.bit_int8(a))
                    assertion.equal(a._1count(), c)
                    assertion.is_true(s.bit_uint8(b))
                    assertion.equal(b._1count(), c)
                ElseIf i = 2 Then
                    Dim a As Int16 = 0
                    Dim b As UInt16 = 0
                    assertion.is_true(s.bit_int16(a))
                    assertion.equal(a._1count(), c)
                    assertion.is_true(s.bit_uint16(b))
                    assertion.equal(b._1count(), c)
                ElseIf i = 4 Then
                    Dim a As Int32 = 0
                    Dim b As UInt32 = 0
                    assertion.is_true(s.bit_int32(a))
                    assertion.equal(a._1count(), c)
                    assertion.is_true(s.bit_uint32(b))
                    assertion.equal(b._1count(), c)
                ElseIf i = 8 Then
                    Dim a As Int64 = 0
                    Dim b As UInt64 = 0
                    assertion.is_true(s.bit_int64(a))
                    assertion.equal(a._1count(), c)
                    assertion.is_true(s.bit_uint64(b))
                    assertion.equal(b._1count(), c)
                End If
            Next
        Next

        Return True
    End Function

    Private Shared Function setbit_case_byte() As Boolean
        Dim i As Byte = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint8 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_sbyte() As Boolean
        Dim i As SByte = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int8 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_uint16() As Boolean
        Dim i As UInt16 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint16 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_int16() As Boolean
        Dim i As Int16 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int16 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_uint32() As Boolean
        Dim i As UInt32 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint32 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_int32() As Boolean
        Dim i As Int32 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int32 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_uint64() As Boolean
        Dim i As UInt64 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint64 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case_int64() As Boolean
        Dim i As Int64 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int64 - 1
            i.setbit(j, True)
            assertion.is_true(i.getbit(j))
            assertion.equal(i._1count(), 1)
            i.setbit(j, False)
            assertion.is_false(i.getbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setbit_case() As Boolean
        Return setbit_case_byte() AndAlso
               setbit_case_sbyte() AndAlso
               setbit_case_uint16() AndAlso
               setbit_case_int16() AndAlso
               setbit_case_uint32() AndAlso
               setbit_case_int32() AndAlso
               setbit_case_uint64() AndAlso
               setbit_case_int64()
    End Function

    Private Shared Function setrbit_case_byte() As Boolean
        Dim i As Byte = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint8 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_sbyte() As Boolean
        Dim i As SByte = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int8 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_uint16() As Boolean
        Dim i As UInt16 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint16 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_int16() As Boolean
        Dim i As Int16 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int16 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_uint32() As Boolean
        Dim i As UInt32 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint32 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_int32() As Boolean
        Dim i As Int32 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int32 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_uint64() As Boolean
        Dim i As UInt64 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_uint64 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case_int64() As Boolean
        Dim i As Int64 = 0
        For j As Int32 = 0 To bit_count_in_byte * sizeof_int64 - 1
            i.setrbit(j, True)
            assertion.is_true(i.getrbit(j))
            assertion.equal(i._1count(), 1)
            i.setrbit(j, False)
            assertion.is_false(i.getrbit(j))
            assertion.equal(i._1count(), 0)
        Next
        Return True
    End Function

    Private Shared Function setrbit_case() As Boolean
        Return setrbit_case_byte() AndAlso
               setrbit_case_sbyte() AndAlso
               setrbit_case_uint16() AndAlso
               setrbit_case_int16() AndAlso
               setrbit_case_uint32() AndAlso
               setrbit_case_int32() AndAlso
               setrbit_case_uint64() AndAlso
               setrbit_case_int64()
    End Function

    Private Shared Function power_of_2_case() As Boolean
        assertion.is_false(CSByte(0).power_of_2())
        assertion.is_false(CSByte(-1).power_of_2())
        assertion.is_false(CSByte(-2).power_of_2())
        assertion.is_false(min_int8.power_of_2())
        assertion.is_false(max_int8.power_of_2())
        assertion.is_false(CSByte(3).power_of_2())
        For i As Int32 = 0 To 6
            assertion.is_true(CSByte(1 << i).power_of_2())
        Next

        assertion.is_false(CByte(0).power_of_2())
        assertion.is_false(CByte(3).power_of_2())
        assertion.is_false(max_uint8.power_of_2())
        For i As Int32 = 0 To 7
            assertion.is_true(CByte(1 << i).power_of_2())
        Next

        assertion.is_false(CShort(0).power_of_2())
        assertion.is_false(CShort(-1).power_of_2())
        assertion.is_false(CShort(-4).power_of_2())
        assertion.is_false(min_int16.power_of_2())
        assertion.is_false(max_int16.power_of_2())
        assertion.is_false(CShort(6).power_of_2())
        For i As Int32 = 0 To 14
            assertion.is_true(CShort(1 << i).power_of_2())
        Next

        assertion.is_false(CUShort(0).power_of_2())
        assertion.is_false(CUShort(6).power_of_2())
        assertion.is_false(max_uint16.power_of_2())
        For i As Int32 = 0 To 15
            assertion.is_true(CUShort(1 << i).power_of_2())
        Next

        assertion.is_false(0.power_of_2())
        assertion.is_false((-1).power_of_2())
        assertion.is_false((-8).power_of_2())
        assertion.is_false(min_int32.power_of_2())
        assertion.is_false(max_int32.power_of_2())
        assertion.is_false(7.power_of_2())
        For i As Int32 = 0 To 30
            assertion.is_true((1 << i).power_of_2())
        Next

        assertion.is_false(0UI.power_of_2())
        assertion.is_false(7UI.power_of_2())
        assertion.is_false(max_uint32.power_of_2())
        For i As Int32 = 0 To 31
            assertion.is_true((1UI << i).power_of_2())
        Next

        assertion.is_false(0L.power_of_2())
        assertion.is_false((-1L).power_of_2())
        assertion.is_false((-16L).power_of_2())
        assertion.is_false(min_int64.power_of_2())
        assertion.is_false(max_int64.power_of_2())
        assertion.is_false(9L.power_of_2())
        For i As Int32 = 0 To 62
            assertion.is_true((1L << i).power_of_2())
        Next

        assertion.is_false(0UL.power_of_2())
        assertion.is_false(9UL.power_of_2())
        assertion.is_false(max_uint64.power_of_2())
        For i As Int32 = 0 To 63
            assertion.is_true((1UL << i).power_of_2())
        Next

        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return bit_num_case() AndAlso
               _1count_case() AndAlso
               setbit_case() AndAlso
               setrbit_case() AndAlso
               power_of_2_case()
    End Function
End Class
