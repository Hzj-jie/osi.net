
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt

Public NotInheritable Class enum_def_test
    Inherits [case]

    Private Enum test_enum
        a
        b
        c
        d
        e
        f

        COUNT
    End Enum

    Private Enum alias_enum
        Primary = 1
        AliasOne = 1
        Second = 2
    End Enum

    Private Enum sbyte_enum As SByte
        min = min_int8
        neg = -1
        zero = 0
        max = max_int8
    End Enum

    Private Enum byte_enum As Byte
        zero = 0
        low = 1
        high = &H80
        max = max_uint8
    End Enum

    Private Enum uint16_enum As UInt16
        zero = 0
        low = 1
        high = &H8000US
        max = max_uint16
    End Enum

    Private Enum uint32_enum As UInt32
        zero = 0
        low = 1
        high = &H80000000UI
        max = max_uint32
    End Enum

    Private Enum uint64_enum As UInt64
        zero = 0
        low = 1
        high = &H8000000000000000UL
        max = max_uint64
    End Enum

    Private Shared ReadOnly test_enum_str() As String = {"a", "b", "c", "d", "e", "f", "COUNT"}

    Private Shared Function traversal_case() As Boolean
        assertion.equal(enum_def(Of test_enum).count_i(), test_enum.COUNT + 1)
        enum_def(Of test_enum).foreach(Sub(ByVal x As test_enum, ByVal y As String)
                                           assertion.equal(test_enum_str(cast(Of Int32).from(x)), y)
                                       End Sub)

        assertion.is_false(type_info(Of String).is_enum)

        assertion.death(Sub()
                            enum_def(Of test_enum).
                                 foreach(direct_cast(Of Action(Of test_enum, String))(Nothing))
                        End Sub)

        Dim i As Int32 = 0
        Const target As test_enum = test_enum.d
        enum_def(Of test_enum).foreach(Sub(ByVal x As test_enum, ByVal y As String)
                                           i += 1
                                           If x = target Then
                                               break_lambda.at_here()
                                           End If
                                       End Sub)
        assertion.equal(i, target + 1)

        Return True
    End Function

    Private Shared Function has_case() As Boolean
        For i As Int32 = test_enum.a To test_enum.COUNT
            assertion.is_true(enum_def(Of test_enum).has(i))
        Next
        For i As Int32 = -100 To test_enum.a - 1
            assertion.is_false(enum_def(Of test_enum).has(i))
        Next
        For i As Int32 = test_enum.COUNT + 1 To 100
            assertion.is_false(enum_def(Of test_enum).has(i))
        Next

        Return True
    End Function

    Private Shared Function cast_case() As Boolean
        Dim i As Int32 = test_enum.a
        enum_def(Of test_enum).foreach(Sub(ByVal x As test_enum, ByVal y As String)
                                           Dim o As test_enum = Nothing
                                           assertion.is_true(enum_def.from(i, o))
                                           assertion.equal(o, x)
                                           assertion.is_true(enum_def.from(y, o))
                                           assertion.equal(o, x)
                                           assertion.equal(enum_def(Of test_enum).from(y), x)
                                           i += 1
                                       End Sub)
        assertion.death(Sub()
                            enum_def(Of test_enum).from("not_a_member")
                        End Sub)
        assertion.death(Sub()
                            enum_def(Of test_enum).from(direct_cast(Of String)(Nothing))
                        End Sub)
        Return True
    End Function

    Private Shared Function cast_case2() As Boolean
        enum_def(Of test_enum).foreach(
            Sub(ByVal x As test_enum, ByVal y As String)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of SByte)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of Byte)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of Int16)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of UInt16)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of Int32)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of UInt32)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of Int64)(x)), x)
                assertion.equal(enum_def(Of test_enum).from(enum_def(Of test_enum).to(Of UInt64)(x)), x)
            End Sub)
        Return True
    End Function

    Private Shared Function to_string_case() As Boolean
        Dim o() As String = enum_def(Of test_enum).strings()
        assertion.is_not_null(o)
        assertion.array_equal(o, test_enum_str)
        Return True
    End Function

    Private Shared Sub verify_bytes_roundtrip(Of E)()
        enum_def(Of E).foreach(Sub(ByVal i As E)
                                   Dim b() As Byte = bytes_serializer.to_bytes(i)
                                   assertion.equal(array_size_i(b), CInt(enum_def(Of E).width()))
                                   Dim y As E = Nothing
                                   assertion.is_true(bytes_serializer.from_bytes(b, y))
                                   assertion.equal(i, y)

                                   Using ms As New MemoryStream()
                                       assertion.is_true(enum_def.to(i, ms))
                                       assertion.equal(ms.Length(), CLng(enum_def(Of E).width()))
                                       ms.Position() = 0
                                       Dim z As E = Nothing
                                       assertion.is_true(enum_def.from(ms, z))
                                       assertion.equal(i, z)
                                   End Using
                               End Sub)
        Using empty_ms As New MemoryStream()
            Dim z As E = Nothing
            assertion.is_false(enum_def.from(empty_ms, z))
        End Using
    End Sub

    Private Shared Function bytes_case() As Boolean
        verify_bytes_roundtrip(Of test_enum)()
        verify_bytes_roundtrip(Of sbyte_enum)()
        verify_bytes_roundtrip(Of byte_enum)()
        verify_bytes_roundtrip(Of uint16_enum)()
        verify_bytes_roundtrip(Of uint32_enum)()
        verify_bytes_roundtrip(Of uint64_enum)()
        Return True
    End Function

    Private Shared Function str_case() As Boolean
        enum_def(Of test_enum).foreach(Sub(ByVal i As test_enum)
                                           Dim s As String = Nothing
                                           assertion.is_true(string_serializer.to_str(i, s))
                                           Dim y As test_enum = Nothing
                                           assertion.is_true(string_serializer.from_str(s, y))
                                           assertion.equal(i, y)
                                       End Sub)
        Return True
    End Function

    Private Shared Function alias_case() As Boolean
        Dim seen_primary As Boolean = False
        Dim seen_alias As Boolean = False
        Dim seen_second As Boolean = False
        Dim count As Int32 = 0
        enum_def(Of alias_enum).foreach(Sub(ByVal v As alias_enum, ByVal s As String)
                                            count += 1
                                            Select Case s
                                                Case "Primary"
                                                    assertion.equal(v, alias_enum.Primary)
                                                    seen_primary = True
                                                Case "AliasOne"
                                                    assertion.equal(v, alias_enum.AliasOne)
                                                    seen_alias = True
                                                Case "Second"
                                                    assertion.equal(v, alias_enum.Second)
                                                    seen_second = True
                                                Case Else
                                                    assertion.is_true(False, s)
                                            End Select
                                        End Sub)
        assertion.equal(count, 3)
        assertion.is_true(seen_primary)
        assertion.is_true(seen_alias)
        assertion.is_true(seen_second)
        assertion.is_true(enum_def(Of alias_enum).has(1))
        assertion.is_true(enum_def(Of alias_enum).has(2))
        assertion.is_false(enum_def(Of alias_enum).has(3))
        Dim parsed As alias_enum = Nothing
        assertion.is_true(enum_def(Of alias_enum).from(1, parsed))
        assertion.equal(parsed, alias_enum.Primary)
        Dim names() As String = enum_def(Of alias_enum).strings()
        assertion.equal(array_size_i(names), 3)
        assertion.is_true(Array.IndexOf(names, "Primary") >= 0)
        assertion.is_true(Array.IndexOf(names, "AliasOne") >= 0)
        assertion.is_true(Array.IndexOf(names, "Second") >= 0)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return traversal_case() AndAlso
               has_case() AndAlso
               cast_case() AndAlso
               cast_case2() AndAlso
               bytes_case() AndAlso
               str_case() AndAlso
               to_string_case() AndAlso
               alias_case()
    End Function
End Class
