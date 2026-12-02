
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class piece_test
    Private Shared Function random_piece() As piece
        If rnd_bool_trues(6) Then
            Return piece.blank
        Else
            Dim b() As Byte = Nothing
            b = next_bytes(rnd_uint(1024, 4096))
            Dim s As UInt32 = rnd_uint(0, array_size(b))
            Dim l As UInt32 = rnd_uint(0, array_size(b) - s)
            Return New piece(b, s, l)
        End If
    End Function

    Private Shared Function random_serialized_piece(ByRef v As vector(Of piece)) As piece
        v.renew()
        For i As Int32 = 0 To rnd_int(1, 10) - 1
            v.emplace_back(random_piece())
        Next
        Return bytes_serializer(Of vector(Of piece)).r.to_piece(v)
    End Function

    Private Shared Sub empty_to_null(ByVal i As vector(Of piece))
        assert(Not i Is Nothing)
        Dim j As UInt32 = 0
        While j < i.size()
            If i(j).null_or_empty() Then
                i(j) = Nothing
            End If
            j += uint32_1
        End While
    End Sub

    <test>
    <repeat(500, 50000)>
    Private Shared Sub serializable()
        Dim original As vector(Of piece) = Nothing
        Dim p As piece = random_serialized_piece(original)

        Dim v As vector(Of piece) = Nothing
        assertion.is_true(bytes_serializer(Of vector(Of piece)).r.from_piece(p, v))
        assertion.equal(v, original)

        ' TODO: Should compare support delegating null to the implementation?
        empty_to_null(original)

        Dim bytes As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer(Of vector(Of Byte())).r.from_piece(p, bytes))
        assertion.is_true(deep_compare(+bytes, +original) = 0)

        Dim serialized() As Byte = Nothing
        serialized = bytes_serializer(Of vector(Of Byte())).r.to_bytes(bytes)
        assertion.is_true(compare(p, serialized) = 0)
    End Sub

    <test>
    Private Shared Sub null_serializable()
        Dim p As piece = Nothing
        Dim r() As Byte = Nothing
        r = bytes_serializer.to_bytes(p)
        assertion.is_true(bytes_serializer.from_bytes(r, p))
        assertion.is_not_null(p)
        assertion.is_true(p.empty())
    End Sub

    <test>
    Private Shared Sub valid_overflow()
        Dim b() As Byte = {1, 2, 3}
        assertion.is_false(piece.valid(b, max_uint32, CUInt(2)))
        assertion.is_false(piece.valid(b, CUInt(2), max_uint32))
        assertion.is_true(piece.valid(b, CUInt(1), CUInt(2)))
    End Sub

    <test>
    Private Shared Sub consume_overflow()
        Dim p As New piece({1, 2, 3})
        Dim dst(2) As Byte
        Dim o As piece = Nothing
        assertion.is_false(p.consume(dst, max_uint32, CUInt(2), o))
        assertion.is_false(p.consume(dst, CUInt(2), max_uint32, o))
        Dim consumed As UInt32 = uint32_0
        assertion.is_true(p.consume(dst, CUInt(1), CUInt(2), o, consumed))
        assertion.equal(consumed, CUInt(2))
        assertion.array_equal(dst, {0, 1, 2})
    End Sub

    <test>
    Private Shared Sub create_from_memory_stream_respects_length_not_capacity()
        Dim p As piece = Nothing
        assertion.is_false(piece.create(DirectCast(Nothing, MemoryStream), uint32_0, p))

        Using ms As New MemoryStream(64)
            ms.Write(New Byte() {10, 20, 30, 40}, 0, 4)

            ms.Position = 0
            assertion.is_false(piece.create(ms, CUInt(5), p))
            assertion.is_true(piece.create(ms, CUInt(4), p))
            assertion.array_equal(p.export(), New Byte() {10, 20, 30, 40})
            assertion.is_true(piece.create(ms, CUInt(2), p))
            assertion.array_equal(p.export(), New Byte() {10, 20})
            assertion.is_true(piece.create(ms, uint32_0, p))
            assertion.is_true(p.empty())

            ms.Position = 2
            assertion.is_false(piece.create(ms, CUInt(3), p))
            assertion.is_true(piece.create(ms, CUInt(2), p))
            assertion.array_equal(p.export(), New Byte() {30, 40})
            assertion.is_true(piece.create(ms, uint32_0, p))
            assertion.is_true(p.empty())

            ms.Position = 4
            assertion.is_false(piece.create(ms, uint32_1, p))
            assertion.is_true(piece.create(ms, uint32_0, p))
            assertion.is_true(p.empty())
        End Using
    End Sub

    <test>
    Private Shared Sub from_piece_accepts_blank_piece_and_rejects_null()
        For Each empty_piece As piece In {piece.blank, New piece(DirectCast(Nothing, Byte()))}
            Dim s As String = "stale"
            assertion.is_true(bytes_serializer(Of String).r.from_piece(empty_piece, s))
            assertion.equal(s, "")

            Dim v As vector(Of Int32) = Nothing
            assertion.is_true(bytes_serializer(Of vector(Of Int32)).r.from_piece(empty_piece, v))
            assertions.of(v).empty()

            Dim b() As Byte = {1, 2}
            assertion.is_true(bytes_serializer(Of Byte()).r.from_piece(empty_piece, b))
            assertion.is_null(b)

            Dim p As piece = Nothing
            assertion.is_true(bytes_serializer(Of piece).r.from_piece(empty_piece, p))
            assertion.is_not_null(p)
            assertion.is_true(p.empty())

            Dim iv As Int32 = 77
            assertion.is_false(bytes_serializer(Of Int32).r.from_piece(empty_piece, iv))
            assertion.equal(iv, 77)
        Next

        Dim ns As String = "keep"
        assertion.is_false(bytes_serializer(Of String).r.from_piece(piece.null, ns))
        assertion.equal(ns, "keep")
        Dim nv As vector(Of Int32) = Nothing
        assertion.is_false(bytes_serializer(Of vector(Of Int32)).r.from_piece(piece.null, nv))
        Dim nb() As Byte = {3}
        assertion.is_false(bytes_serializer(Of Byte()).r.from_piece(piece.null, nb))
        assertion.array_equal(nb, {3})
        Dim np As piece = Nothing
        assertion.is_false(bytes_serializer(Of piece).r.from_piece(piece.null, np))
    End Sub

    <test>
    Private Shared Sub write_returns_false_on_undersized_fixed_buffer()
        Dim payload() As Byte = {10, 20, 30, 40, 50}
        Dim p As New piece(payload)

        Using small_write As New MemoryStream(New Byte(2) {}, 0, 3, True, True)
            assertion.is_false(bytes_serializer.write_to(p, small_write))
        End Using

        Using small_append As New MemoryStream(New Byte(5) {}, 0, 6, True, True)
            assertion.is_false(bytes_serializer.append_to(p, small_append))
        End Using

        Dim small_bytes(7) As Byte
        Dim offset As UInt32 = 2
        assertion.is_false(bytes_serializer.append_to(p, small_bytes, offset))
        assertion.equal(offset, CUInt(2))

        Using ok_write As New MemoryStream(New Byte(4) {}, 0, 5, True, True)
            assertion.is_true(bytes_serializer.write_to(p, ok_write))
            assertion.equal(ok_write.Position(), 5L)
            assertion.array_equal(ok_write.ToArray(), payload)
        End Using

        Using ok_append As New MemoryStream(New Byte(8) {}, 0, 9, True, True)
            assertion.is_true(bytes_serializer.append_to(p, ok_append))
            assertion.equal(ok_append.Position(), 9L)
            ok_append.Position() = 0
            Dim decoded As piece = Nothing
            assertion.is_true(bytes_serializer.consume_from(ok_append, decoded))
            assertion.equal(decoded, p)
        End Using

        Dim ok_bytes(10) As Byte
        offset = 2
        assertion.is_true(bytes_serializer.append_to(p, ok_bytes, offset))
        assertion.equal(offset, CUInt(11))
    End Sub

    <test>
    Private Shared Sub equals_and_get_hash_code()
        Dim sliced As New piece(New Byte() {0, 1, 2, 3}, 1UI, 2UI)
        Dim full As New piece(New Byte() {1, 2})
        Dim diff_val As New piece(New Byte() {1, 3})
        Dim diff_len As New piece(New Byte() {1, 2, 3})

        assertion.is_true(sliced.Equals(sliced))
        assertion.is_true(sliced.Equals(full))
        assertion.is_true(full.Equals(sliced))
        assertion.is_true(sliced.Equals(CObj(full)))
        assertion.equal(sliced.GetHashCode(), full.GetHashCode())
        assertion.is_false(sliced.Equals(diff_val))
        assertion.is_false(sliced.Equals(diff_len))
        assertion.is_false(sliced.Equals(piece.null))
        assertion.is_false(sliced.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(sliced.Equals(CObj("not-a-piece")))
        assertion.is_false(sliced.Equals(CObj(New Byte() {1, 2})))

        Dim empty_slice As New piece(New Byte() {9}, 1UI, 0UI)
        assertion.is_true(piece.blank.Equals(empty_slice))
        assertion.is_true(empty_slice.Equals(piece.blank))
        assertion.equal(piece.blank.GetHashCode(), 0)
        assertion.equal(empty_slice.GetHashCode(), 0)

        Dim hs As New HashSet(Of piece)()
        assertion.is_true(hs.Add(sliced))
        assertion.is_true(hs.Contains(full))
        assertion.is_false(hs.Contains(diff_val))
        Dim dict As New Dictionary(Of piece, String)()
        dict(sliced) = "ok"
        assertion.is_true(dict.ContainsKey(full))
        assertion.equal(dict(full), "ok")
        Dim us As New unordered_set(Of piece)()
        assertion.is_true(us.insert(sliced).second)
        assertion.not_equal(us.find(full), us.end())
        Dim um As New unordered_map(Of piece, String)()
        um(sliced) = "found"
        assertion.not_equal(um.find(full), um.end())
        assertion.equal(um(full), "found")
    End Sub

    Private Sub New()
    End Sub
End Class
