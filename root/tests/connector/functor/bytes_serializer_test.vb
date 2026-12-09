
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class bytes_serializer_test
    <test>
    Private Shared Sub decimal_serializer()
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(New Decimal(1000))
        Dim d As Decimal = 0
        assertion.is_true(bytes_serializer.from_bytes(b, d))
        assertion.equal(d, New Decimal(1000))
    End Sub

    <test>
    Private Shared Sub cannot_parse_invalid_decimal()
        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(0, ms))
            assertion.is_true(bytes_serializer.append_to(0, ms))
            assertion.is_true(bytes_serializer.append_to(0, ms))
            assertion.is_true(bytes_serializer.append_to(-1, ms))
            ms.Position() = 0
            Dim d As Decimal = 0
            assertion.is_false(bytes_serializer.read_from(ms, d))
            assertion.equal(ms.Position(), 0L)
        End Using
    End Sub

    <test>
    Private Shared Sub byte_size_and_stream_edge_cases()
        ' Malformed length prefix > unread_length (and > max_int32) must fail cleanly without reading past Length.
        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to("hello world", ms))
            ms.SetLength(sizeof_uint32 + 3)
            ms.Position() = 0
            Dim s As String = Nothing
            assertion.is_false(bytes_serializer.consume_from(ms, s))
            assertion.equal(ms.Position(), 0L)
        End Using

        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(max_uint32, ms))
            ms.Position() = 0
            Dim b() As Byte = Nothing
            assertion.is_false(bytes_serializer.consume_from(ms, b))
            assertion.equal(ms.Position(), 0L)
            Dim o_ms As MemoryStream = Nothing
            assertion.is_false(bytes_serializer.consume_from(ms, o_ms))
            assertion.equal(ms.Position(), 0L)
        End Using

        ' Empty Byte() must clear any pre-existing output array.
        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(DirectCast(Nothing, Byte()), ms))
            ms.Position() = 0
            Dim b() As Byte = {1, 2, 3}
            assertion.is_true(bytes_serializer.consume_from(ms, b))
            assertion.is_null(b)
        End Using

        ' MemoryStream with Position > 0 must serialize all Length bytes without advancing its Position.
        Using src As MemoryStream = memory_stream.of(New Byte() {10, 20, 30, 40, 50})
            src.Position() = 3
            Dim encoded() As Byte = bytes_serializer.to_bytes(src)
            assertion.equal(src.Position(), 3L)
            Dim dst As MemoryStream = Nothing
            assertion.is_true(bytes_serializer.from_bytes(encoded, dst))
            assertion.is_not_null(dst)
            assertion.array_equal(dst.ToArray(), New Byte() {10, 20, 30, 40, 50})
        End Using

        ' read_from (consume = False) must restore Position and preserve o when trailing bytes remain.
        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(123, ms))
            assertion.is_true(bytes_serializer.append_to(456, ms))
            ms.Position() = 0
            Dim v As Int32 = 999
            assertion.is_false(bytes_serializer.read_from(ms, v))
            assertion.equal(v, 999)
            assertion.equal(ms.Position(), 0L)
        End Using

        ' Failed consume_from and read_from must preserve caller o across Byte(), Decimal, and String.
        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(CUInt(10), ms))
            ms.Write(New Byte() {1, 2}, 0, 2)
            ms.Position() = 0
            Dim keep_b() As Byte = {7, 8}
            Dim b() As Byte = keep_b
            assertion.is_false(bytes_serializer.consume_from(ms, b))
            assertion.reference_equal(b, keep_b)
            assertion.array_equal(b, New Byte() {7, 8})
            assertion.equal(ms.Position(), 0L)

            Dim s As String = "keep"
            assertion.is_false(bytes_serializer.consume_from(ms, s))
            assertion.equal(s, "keep")
            assertion.equal(ms.Position(), 0L)
        End Using

        Using ms As MemoryStream = New MemoryStream()
            ms.Write(New Byte() {1, 2}, 0, 2)
            ms.Position() = 0
            Dim keep_b() As Byte = {7, 8}
            Dim b() As Byte = keep_b
            assertion.is_false(bytes_serializer.consume_from(ms, b))
            assertion.reference_equal(b, keep_b)
            assertion.equal(ms.Position(), 0L)

            Dim s As String = "keep"
            assertion.is_false(bytes_serializer.consume_from(ms, s))
            assertion.equal(s, "keep")
            assertion.equal(ms.Position(), 0L)
        End Using

        Dim keep_null_b() As Byte = {7, 8}
        Dim null_b() As Byte = keep_null_b
        assertion.is_false(bytes_serializer.read_from(DirectCast(Nothing, MemoryStream), null_b))
        assertion.reference_equal(null_b, keep_null_b)
        Dim null_s As String = "keep"
        assertion.is_false(bytes_serializer.read_from(DirectCast(Nothing, MemoryStream), null_s))
        assertion.equal(null_s, "keep")

        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(uint64_0, ms))
            ms.Position() = 0
            Dim d As Decimal = 123.45D
            assertion.is_false(bytes_serializer.consume_from(ms, d))
            assertion.equal(d, 123.45D)
            assertion.is_false(bytes_serializer.read_from(ms, d))
            assertion.equal(d, 123.45D)
            assertion.equal(ms.Position(), 0L)
        End Using

        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(55.25D, ms))
            assertion.is_true(bytes_serializer.append_to(CByte(1), ms))
            ms.Position() = 0
            Dim d As Decimal = 123.45D
            assertion.is_false(bytes_serializer.read_from(ms, d))
            assertion.equal(d, 123.45D)
            assertion.equal(ms.Position(), 0L)
        End Using
    End Sub

    <test>
    Private Shared Sub cannot_parse_insufficent_bytes()
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(uint64_0)
        Dim d As Decimal = 0
        assertion.is_false(bytes_serializer.from_bytes(b, d))
    End Sub

    <test>
    Private Shared Sub from_empty_vector()
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(New vector(Of String)())
        assertion.is_not_null(b)
        assertion.array_empty(b)
        Dim v As vector(Of String) = Nothing
        assertion.is_true(bytes_serializer.from_bytes(b, v))
        assertions.of(v).empty()
    End Sub

    <test>
    Private Shared Sub byte_serializer()
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(CByte(123))
        assertion.is_not_null(b)
        assertion.equal(array_size(b), uint32_1)
        Dim o As Byte = 0
        assertion.is_true(bytes_serializer.from_bytes(b, o))
        assertion.equal(o, CByte(123))

        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(CByte(12), ms))
            assertion.is_true(bytes_serializer.append_to(CByte(34), ms))
            assertion.equal(ms.Length(), 2L)
            ms.Position() = 0
            Dim b1 As Byte = 0
            Dim b2 As Byte = 0
            assertion.is_true(bytes_serializer.consume_from(ms, b1))
            assertion.is_true(bytes_serializer.consume_from(ms, b2))
            assertion.equal(b1, CByte(12))
            assertion.equal(b2, CByte(34))
            assertion.equal(ms.Position(), 2L)
        End Using
    End Sub

    <test>
    Private Shared Sub sbyte_serializer()
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(CSByte(-123))
        assertion.is_not_null(b)
        assertion.equal(array_size(b), uint32_1)
        Dim o As SByte = 0
        assertion.is_true(bytes_serializer.from_bytes(b, o))
        assertion.equal(o, CSByte(-123))

        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(CSByte(-12), ms))
            assertion.is_true(bytes_serializer.append_to(CSByte(34), ms))
            assertion.equal(ms.Length(), 2L)
            ms.Position() = 0
            Dim s1 As SByte = 0
            Dim s2 As SByte = 0
            assertion.is_true(bytes_serializer.consume_from(ms, s1))
            assertion.is_true(bytes_serializer.consume_from(ms, s2))
            assertion.equal(s1, CSByte(-12))
            assertion.equal(s2, CSByte(34))
            assertion.equal(ms.Position(), 2L)
        End Using
    End Sub

    Private NotInheritable Class failing_json_type
        Shared Sub New()
            json_serializer(Of failing_json_type).register(
                Function(ByVal i As failing_json_type, ByVal o As StringWriter) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    <test>
    Private Shared Sub json_fallback_failure_returns_false_without_asserting()
        Using ms As New MemoryStream()
            assertion.is_false(bytes_serializer.write_to(New failing_json_type(), ms))
            assertion.equal(ms.Length(), 0L)
            assertion.is_false(bytes_serializer.append_to(New failing_json_type(), ms))
            assertion.equal(ms.Length(), 0L)
        End Using
    End Sub

    Private NotInheritable Class empty_registered_struct
        Shared Sub New()
            struct(Of empty_registered_struct).register()
        End Sub
    End Class

    <test>
    Private Shared Sub container_deserialization_handles_zero_byte_elements_and_preserves_output()
        Dim dummy As New empty_registered_struct()
        assertion.is_not_null(dummy)

        Dim empty_vec As vector(Of empty_registered_struct) = Nothing
        assertion.is_true(bytes_serializer.from_bytes(New Byte() {}, empty_vec))
        assertions.of(empty_vec).empty()

        Dim keep_empty As vector(Of empty_registered_struct) = vector.emplace_of(dummy)
        Dim out_empty As vector(Of empty_registered_struct) = keep_empty
        Using ms As MemoryStream = memory_stream.of(New Byte() {7, 1})
            ms.Position() = 1
            assertion.is_false(bytes_serializer.read_from(ms, out_empty))
            assertion.equal(ms.Position(), 1L)
            assertion.reference_equal(out_empty, keep_empty)
            assertion.equal(out_empty.size(), uint32_1)
        End Using

        Dim keep_ints As vector(Of Int32) = vector.of(99)
        Dim out_ints As vector(Of Int32) = keep_ints
        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(123, ms))
            ms.WriteByte(1)
            ms.WriteByte(2)
            ms.Position() = 0
            assertion.is_false(bytes_serializer.read_from(ms, out_ints))
            assertion.equal(ms.Position(), 0L)
            assertion.reference_equal(out_ints, keep_ints)
            assertion.equal(out_ints, vector.of(99))
        End Using

        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(CUInt(2), ms))
            assertion.is_true(bytes_serializer.append_to(123, ms))
            ms.Position() = 0
            assertion.is_false(bytes_serializer.consume_from(ms, out_ints))
            assertion.equal(ms.Position(), 0L)
            assertion.reference_equal(out_ints, keep_ints)
            assertion.equal(out_ints, vector.of(99))
        End Using

        Dim keep_set As [set](Of Int32) = [set].of(77)
        Dim out_set As [set](Of Int32) = keep_set
        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(5, ms))
            assertion.is_true(bytes_serializer.append_to(5, ms))
            ms.Position() = 0
            assertion.is_false(bytes_serializer.read_from(ms, out_set))
            assertion.equal(ms.Position(), 0L)
            assertion.reference_equal(out_set, keep_set)
            assertion.equal(out_set, [set].of(77))
        End Using

        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(CUInt(2), ms))
            assertion.is_true(bytes_serializer.append_to(5, ms))
            assertion.is_true(bytes_serializer.append_to(5, ms))
            ms.Position() = 0
            assertion.is_false(bytes_serializer.consume_from(ms, out_set))
            assertion.equal(ms.Position(), 0L)
            assertion.reference_equal(out_set, keep_set)
            assertion.equal(out_set, [set].of(77))
        End Using
    End Sub

    <test>
    Private Shared Sub memory_stream_write_returns_false_on_undersized_fixed_buffer()
        Dim payload() As Byte = {1, 2, 3, 4, 5}
        Using src As New MemoryStream(payload, 0, payload.Length(), False, True)
            Using small_write As New MemoryStream(New Byte(2) {}, 0, 3, True, True)
                assertion.is_false(bytes_serializer.write_to(src, small_write))
            End Using

            Using small_append As New MemoryStream(New Byte(5) {}, 0, 6, True, True)
                assertion.is_false(bytes_serializer.append_to(src, small_append))
            End Using

            Dim small_bytes(7) As Byte
            Dim offset As UInt32 = 2
            assertion.is_false(bytes_serializer.append_to(src, small_bytes, offset))
            assertion.equal(offset, CUInt(2))

            Using ok_write As New MemoryStream(New Byte(4) {}, 0, 5, True, True)
                assertion.is_true(bytes_serializer.write_to(src, ok_write))
                assertion.equal(ok_write.Position(), 5L)
                assertion.array_equal(ok_write.ToArray(), payload)
            End Using

            Using ok_append As New MemoryStream(New Byte(8) {}, 0, 9, True, True)
                assertion.is_true(bytes_serializer.append_to(src, ok_append))
                assertion.equal(ok_append.Position(), 9L)
                ok_append.Position() = 0
                Dim decoded As MemoryStream = Nothing
                assertion.is_true(bytes_serializer.consume_from(ok_append, decoded))
                Using decoded
                    assertion.array_equal(decoded.ToArray(), payload)
                End Using
            End Using

            Dim ok_bytes(10) As Byte
            offset = 2
            assertion.is_true(bytes_serializer.append_to(src, ok_bytes, offset))
            assertion.equal(offset, CUInt(11))

            Using readonly_dst As New MemoryStream(New Byte(10) {}, 0, 11, False, True)
                assertion.is_false(bytes_serializer.write_to(src, readonly_dst))
            End Using

            Dim disposed_dst As New MemoryStream()
            disposed_dst.Dispose()
            assertion.thrown(Of ObjectDisposedException)(
                Sub()
                    bytes_serializer.write_to(src, disposed_dst)
                End Sub)
        End Using

        Dim disposed_src As New MemoryStream(payload)
        disposed_src.Dispose()
        Using dst As New MemoryStream()
            assertion.thrown(Of ObjectDisposedException)(
                Sub()
                    bytes_serializer.write_to(disposed_src, dst)
                End Sub)
        End Using
    End Sub

    Private NotInheritable Class unregistered_field_type
    End Class

    Private NotInheritable Class registered_unregistered_field_struct
        Public ReadOnly bad As unregistered_field_type

        Shared Sub New()
            struct(Of registered_unregistered_field_struct).register()
        End Sub

        Public Sub New(ByVal bad As unregistered_field_type)
            Me.bad = bad
        End Sub
    End Class

    <test>
    Private Shared Sub registered_struct_with_unregistered_field_returns_false()
        Dim v As New registered_unregistered_field_struct(New unregistered_field_type())
        Using ms As New MemoryStream()
            assertion.is_false(bytes_serializer.append_to(v, ms))
            assertion.equal(ms.Length(), 0L)
            assertion.is_false(bytes_serializer.write_to(v, ms))
            assertion.equal(ms.Length(), 0L)
        End Using

        Using ms As MemoryStream = memory_stream.of(New Byte() {1, 2, 3, 4})
            Dim o As registered_unregistered_field_struct = v
            assertion.is_false(bytes_serializer.consume_from(ms, o))
            assertion.reference_equal(o, v)
            assertion.equal(ms.Position(), 0L)
            assertion.is_false(bytes_serializer.read_from(ms, o))
            assertion.reference_equal(o, v)
            assertion.equal(ms.Position(), 0L)
        End Using
    End Sub

    <test>
    Private Shared Sub unregistered_type_returns_false_without_recursion()
        Dim sentinel As New unregistered_field_type()
        Using ms As New MemoryStream()
            assertion.is_false(bytes_serializer.write_to(sentinel, ms))
            assertion.equal(ms.Length(), 0L)
            assertion.equal(ms.Position(), 0L)
            assertion.is_false(bytes_serializer.append_to(sentinel, ms))
            assertion.equal(ms.Length(), 0L)
            assertion.equal(ms.Position(), 0L)
        End Using

        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to("{}", ms))
            ms.Position() = 0
            Dim o As unregistered_field_type = sentinel
            assertion.is_false(bytes_serializer.consume_from(ms, o))
            assertion.reference_equal(o, sentinel)
            assertion.equal(ms.Position(), 0L)
        End Using

        Using ms As MemoryStream = memory_stream.of(bytes_serializer.to_bytes("{}"))
            Dim o As unregistered_field_type = sentinel
            assertion.is_false(bytes_serializer.read_from(ms, o))
            assertion.reference_equal(o, sentinel)
            assertion.equal(ms.Position(), 0L)
        End Using

        Dim o_from_bytes As unregistered_field_type = sentinel
        assertion.is_false(bytes_serializer.from_bytes(bytes_serializer.to_bytes("{}"), o_from_bytes))
        assertion.reference_equal(o_from_bytes, sentinel)

        Dim v_sentinel As vector(Of unregistered_field_type) = vector.emplace_of(sentinel)
        Using ms As New MemoryStream()
            assertion.is_false(bytes_serializer.write_to(v_sentinel, ms))
            assertion.equal(ms.Length(), 0L)
            assertion.equal(ms.Position(), 0L)
            assertion.is_false(bytes_serializer.append_to(v_sentinel, ms))
        End Using

        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(uint32_1, ms))
            assertion.is_true(bytes_serializer.append_to("{}", ms))
            ms.Position() = 0
            Dim vo As vector(Of unregistered_field_type) = v_sentinel
            assertion.is_false(bytes_serializer.consume_from(ms, vo))
            assertion.reference_equal(vo, v_sentinel)
            assertion.equal(ms.Position(), 0L)
        End Using

        Using ms As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to("{}", ms))
            ms.Position() = 0
            Dim vo As vector(Of unregistered_field_type) = v_sentinel
            assertion.is_false(bytes_serializer.read_from(ms, vo))
            assertion.reference_equal(vo, v_sentinel)
            assertion.equal(ms.Position(), 0L)
            assertion.is_false(bytes_serializer.from_bytes(ms.ToArray(), vo))
            assertion.reference_equal(vo, v_sentinel)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
