
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class union_int_test
    <test>
    Private Shared Sub union_byte_case()
        Dim x As union_byte = Nothing
        x.u_value = max_uint8
        assertion.equal(x.s_value, CSByte(-1))
        x.u_value = &H80
        assertion.equal(x.s_value, min_int8)
        x.u_value = &H7F
        assertion.equal(x.s_value, max_int8)

        x.s_value = -2
        assertion.equal(x.u_value, CByte(&HFE))
    End Sub

    <test>
    Private Shared Sub union_int16_case()
        Dim x As union_int16 = Nothing
        x.u_value = &H80FFUS
        assertion.equal(x.s_value, CShort(-32513))
        If BitConverter.IsLittleEndian Then
            assertion.equal(x.first_u8, CByte(&HFF))
            assertion.equal(x.first_s8, CSByte(-1))
            assertion.equal(x.second_u8, CByte(&H80))
            assertion.equal(x.second_s8, min_int8)

            x = Nothing
            x.first_s8 = -2
            x.second_s8 = -1
            assertion.equal(x.u_value, &HFFFEUS)
            assertion.equal(x.s_value, CShort(-2))
        Else
            assertion.equal(x.first_u8, CByte(&H80))
            assertion.equal(x.first_s8, min_int8)
            assertion.equal(x.second_u8, CByte(&HFF))
            assertion.equal(x.second_s8, CSByte(-1))
        End If
    End Sub

    <test>
    Private Shared Sub union_int32_case()
        Dim x As union_int32 = Nothing
        x.u_value = &H8001FFFFUI
        assertion.equal(x.s_value, &H8001FFFF)
        If BitConverter.IsLittleEndian Then
            assertion.equal(x.first_u16, &HFFFFUS)
            assertion.equal(x.first_s16, CShort(-1))
            assertion.equal(x.second_u16, &H8001US)
            assertion.equal(x.second_s16, CShort(-32767))

            x = Nothing
            x.first_u16 = &H5678US
            x.second_u16 = &H1234US
            assertion.equal(x.u_value, &H12345678UI)
            assertion.equal(x.s_value, &H12345678)

            x.second_s16 = -1
            assertion.equal(x.first_u16, &H5678US)
            assertion.equal(x.u_value, &HFFFF5678UI)
        Else
            assertion.equal(x.first_u16, &H8001US)
            assertion.equal(x.first_s16, CShort(-32767))
            assertion.equal(x.second_u16, &HFFFFUS)
            assertion.equal(x.second_s16, CShort(-1))
        End If
    End Sub

    <test>
    Private Shared Sub union_int64_case()
        Dim x As union_int64 = Nothing
        x.u_value = &H80000001FFFFFFFFUL
        assertion.equal(x.s_value, &H80000001FFFFFFFFL)
        If BitConverter.IsLittleEndian Then
            assertion.equal(x.first_u32, max_uint32)
            assertion.equal(x.first_s32, -1)
            assertion.equal(x.second_u32, &H80000001UI)
            assertion.equal(x.second_s32, min_int32 + 1)

            x = Nothing
            x.first_u32 = &H90ABCDEFUI
            x.second_u32 = &H12345678UI
            assertion.equal(x.u_value, &H1234567890ABCDEFUL)
            assertion.equal(x.s_value, &H1234567890ABCDEFL)
        Else
            assertion.equal(x.first_u32, &H80000001UI)
            assertion.equal(x.first_s32, min_int32 + 1)
            assertion.equal(x.second_u32, max_uint32)
            assertion.equal(x.second_s32, -1)
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
