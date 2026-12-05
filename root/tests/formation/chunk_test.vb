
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
Public NotInheritable Class chunk_test
    <test>
    <repeat(1000, 40000)>
    Private Shared Sub random_case()
        Dim c As New chunks()
        For i As Int32 = 0 To rnd_int(20, 100) - 1
            c.emplace(next_bytes(rnd_uint(0, 256)))
        Next

        Dim d As chunks = Nothing
        ' TODO: How to compare null with empty array?
        assertion.is_true(chunks.[New](c.export(), d))
        assertion.equal(c, d)
    End Sub

    <test>
    Private Shared Sub predefined_case()
        Dim c As New chunks()
        c.insert(1)
        c.insert(1.0)
        c.insert("abc")
        c.insert(map.of(pair.of("abc", "def"), pair.of("efg", "hij")))
        c.insert(vector.of(1, 2, 3))

        Dim b() As Byte = Nothing
        b = c.export()

        Dim d As chunks = Nothing
        assertion.is_true(chunks.[New](b, d))

        assertion.equal(c, d)

        Using code_block
            Dim i As Int32 = 0
            assertion.is_true(d.read(0, i))
            assertion.equal(i, 1)
        End Using

        Using code_block
            Dim i As Double = 0
            assertion.is_true(d.read(1, i))
            assertion.equal(i, 1.0)
        End Using

        Using code_block
            Dim i As String = Nothing
            assertion.is_true(d.read(2, i))
            assertion.equal(i, "abc")
        End Using

        Using code_block
            Dim i As map(Of String, String) = Nothing
            assertion.is_true(d.read(3, i))
            assertion.equal(i, map.of(pair.of("abc", "def"), pair.of("efg", "hij")))
        End Using

        Using code_block
            Dim i As vector(Of Int32) = Nothing
            assertion.is_true(d.read(4, i))
            assertion.equal(i, vector.of(1, 2, 3))
        End Using
    End Sub

    <test>
    Private Shared Sub parse_head()
        Dim b() As Byte = Nothing
        b = rnd_bytes(rnd_uint(10, 100))
        Dim serialized() As Byte = Nothing
        Using ms As MemoryStream = New MemoryStream()
            assertion.is_true(chunk.append_to(b, ms))
            serialized = ms.ToArray()
        End Using
        assertion.is_true(chunk.parse_head(serialized, serialized))
        assertion.equal(array_size(serialized), array_size(b))
    End Sub

    <test>
    Private Shared Sub consume_from_and_parse_head_reject_truncated_and_overflow()
        Using ms As New MemoryStream()
            Dim payload() As Byte = {1, 2, 3, 4, 5, 6}
            assertion.is_true(chunk.append_to(payload, ms))
            ' Truncate Length while Capacity still holds the full header and payload bytes.
            ms.SetLength(CLng(chunk.head_size) + 2)
            ms.Position() = 0
            Dim o() As Byte = Nothing
            assertion.is_false(chunk.consume_from(ms, o))
            assertion.equal(ms.Position(), 0)

            ms.SetLength(4)
            ms.Position() = 0
            assertion.is_false(chunk.consume_from(ms, o))
            assertion.equal(ms.Position(), 0)
        End Using

        ' Craft a header whose length > max_int32 with matching checksum.
        Dim zero_hdr() As Byte = Nothing
        Using ms As New MemoryStream()
            assertion.is_true(chunk.append_to(DirectCast(Nothing, Byte()), ms))
            zero_hdr = ms.ToArray()
        End Using
        Dim checksum As UInt32 = 0
        Dim p As UInt32 = sizeof_uint32
        assertion.is_true(bytes_serializer.consume_from(zero_hdr, p, checksum))
        Dim bad_hdr() As Byte = array_concat(uint32_bytes(max_uint32), uint32_bytes(max_uint32 Xor checksum))
        Dim parsed() As Byte = Nothing
        assertion.is_false(chunk.parse_head(bad_hdr, parsed))
        Using ms As MemoryStream = memory_stream.of(bad_hdr)
            assertion.is_false(chunk.consume_from(ms, parsed))
            assertion.equal(ms.Position(), 0)
        End Using
    End Sub

    <test>
    Private Shared Sub read_roundtrips_zero_byte_payloads_and_rejects_fixed_size_types()
        Dim c As New chunks()
        c.insert("")
        c.insert(New vector(Of Int32)())
        c.insert(New map(Of String, String)())

        Dim d As chunks = Nothing
        assertion.is_true(chunks.[New](c.export(), d))
        assertion.equal(d.size(), CUInt(3))

        Dim s As String = Nothing
        assertion.is_true(d.read(0, s))
        assertion.equal(s, "")

        Dim v As vector(Of Int32) = Nothing
        assertion.is_true(d.read(1, v))
        assertion.is_not_null(v)
        assertion.is_true(v.empty())

        Dim m As map(Of String, String) = Nothing
        assertion.is_true(d.read(2, m))
        assertion.is_not_null(m)
        assertion.is_true(m.empty())

        Dim n As Int32 = 123
        assertion.is_false(d.read(0, n))
    End Sub

    <test>
    Private Shared Sub import_memory_stream_validates_stream_and_is_atomic_on_corruption()
        Dim c As New chunks()
        c.insert(123)

        assertion.is_false(c.import(DirectCast(Nothing, MemoryStream)))
        assertion.equal(c.size(), uint32_1)

        Dim closed As New MemoryStream(New Byte() {1, 2, 3})
        closed.Close()
        assertion.is_false(closed.CanRead())
        assertion.is_false(c.import(closed))
        assertion.equal(c.size(), uint32_1)

        Using ms As New MemoryStream()
            Dim prefix() As Byte = {9, 8, 7}
            ms.Write(prefix, 0, prefix.Length())
            assertion.is_true(chunk.append_to(New Byte() {10, 20, 30}, ms))
            Dim garbage() As Byte = {&H10, 0, 0, 0, &HFF}
            ms.Write(garbage, 0, garbage.Length())
            ms.Position() = prefix.Length()

            assertion.is_false(c.import(ms))
            assertion.equal(ms.Position(), CLng(prefix.Length()))
            assertion.equal(c.size(), uint32_1)
        End Using

        Using ms As New MemoryStream()
            Dim prefix() As Byte = {9, 8, 7}
            ms.Write(prefix, 0, prefix.Length())
            assertion.is_true(chunk.append_to(New Byte() {10, 20}, ms))
            assertion.is_true(chunk.append_to(New Byte() {30, 40}, ms))
            ms.Position() = prefix.Length()

            assertion.is_true(c.import(ms))
            assertion.equal(c.size(), CUInt(3))
            Dim first_val As Int32 = 0
            assertion.is_true(c.read(0, first_val))
            assertion.equal(first_val, 123)
            assertion.array_equal(c.raw_data()(1), New Byte() {10, 20})
            assertion.array_equal(c.raw_data()(2), New Byte() {30, 40})
        End Using
    End Sub

    <test>
    Private Shared Sub compare_to_object_handles_null_and_unrelated_types()
        Dim a As New chunks()
        a.insert(1)
        Dim b As New chunks()
        b.insert(1)
        Dim c As New chunks()
        c.insert(2)

        assertion.more(a.CompareTo(DirectCast(Nothing, Object)), 0)
        assertion.more(a.CompareTo(DirectCast("wrong", Object)), 0)
        assertion.more(a.CompareTo(DirectCast(42, Object)), 0)
        assertion.equal(a.CompareTo(DirectCast(b, Object)), 0)
        assertion.not_equal(a.CompareTo(DirectCast(c, Object)), 0)
    End Sub

    <test>
    Private Shared Sub new_preserves_output_on_null_or_corrupted_bytes()
        Dim sentinel As New chunks()
        sentinel.insert(42)
        Dim o As chunks = sentinel

        assertion.is_false(chunks.[New](DirectCast(Nothing, Byte()), o))
        assertion.reference_equal(o, sentinel)
        assertion.equal(o.size(), uint32_1)

        Dim corrupted() As Byte = {&H10, 0, 0, 0, &HFF}
        assertion.is_false(chunks.[New](corrupted, o))
        assertion.reference_equal(o, sentinel)
        assertion.equal(o.size(), uint32_1)

        Dim v As Int32 = 0
        assertion.is_true(o.read(0, v))
        assertion.equal(v, 42)
    End Sub

    <test>
    Private Shared Sub equals_and_get_hash_code()
        Dim e1 As New chunks()
        Dim e2 As New chunks()
        assertion.is_true(e1.Equals(e2))
        assertion.equal(e1.GetHashCode(), e2.GetHashCode())

        Dim a As New chunks()
        a.emplace(New Byte() {1, 2})
        a.emplace(New Byte() {3, 4, 5})
        Dim b As New chunks()
        b.emplace(New Byte() {1, 2})
        b.emplace(New Byte() {3, 4, 5})
        Dim c As New chunks()
        c.emplace(New Byte() {1, 2})
        c.emplace(New Byte() {3, 4, 6})

        assertion.is_true(a.Equals(a))
        assertion.is_true(a.Equals(b))
        assertion.is_true(b.Equals(a))
        assertion.is_true(a.Equals(CObj(b)))
        assertion.equal(a.GetHashCode(), b.GetHashCode())
        assertion.is_false(a.Equals(c))
        assertion.is_false(a.Equals(CObj(c)))
        assertion.is_false(a.Equals(DirectCast(Nothing, chunks)))
        assertion.is_false(a.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(a.Equals(CObj("not-chunks")))
        assertion.more(a.CompareTo(CObj("not-chunks")), 0)

        Dim hs As New System.Collections.Generic.HashSet(Of chunks)()
        assertion.is_true(hs.Add(a))
        assertion.is_true(hs.Contains(b))
        assertion.is_false(hs.Contains(c))
        Dim dict As New System.Collections.Generic.Dictionary(Of chunks, String)()
        dict(a) = "ok"
        assertion.is_true(dict.ContainsKey(b))
        assertion.equal(dict(b), "ok")
        Dim us As New unordered_set(Of chunks)()
        assertion.is_true(us.emplace(a).second)
        assertion.not_equal(us.find(b), us.end())
        Dim um As New unordered_map(Of chunks, String)()
        um(a) = "found"
        assertion.not_equal(um.find(b), um.end())
        assertion.equal(um(b), "found")
    End Sub

    Private NotInheritable Class chunked_read_stream
        Inherits IO.Stream

        Private ReadOnly inner As IO.Stream
        Private ReadOnly max_chunk As Int32

        Public Sub New(ByVal inner As IO.Stream, ByVal max_chunk As Int32)
            Me.inner = inner
            Me.max_chunk = max_chunk
        End Sub

        Public Overrides ReadOnly Property CanRead As Boolean
            Get
                Return inner.CanRead
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek As Boolean
            Get
                Return inner.CanSeek
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property Length As Long
            Get
                Return inner.Length
            End Get
        End Property

        Public Overrides Property Position As Long
            Get
                Return inner.Position
            End Get
            Set(ByVal value As Long)
                inner.Position = value
            End Set
        End Property

        Public Overrides Sub Flush()
            inner.Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            Return inner.Read(buffer, offset, Math.Min(count, max_chunk))
        End Function

        Public Overrides Function Seek(ByVal offset As Long, ByVal origin As IO.SeekOrigin) As Long
            Return inner.Seek(offset, origin)
        End Function

        Public Overrides Sub SetLength(ByVal value As Long)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            Throw New NotSupportedException()
        End Sub
    End Class

    Private Shared Sub verify_chunk_and_piece(ByVal ms As IO.MemoryStream,
                                              ByVal first() As Byte,
                                              ByVal second() As Byte,
                                              ByVal raw() As Byte)
        ms.Position() = 0
        Dim full_piece As piece = Nothing
        assertion.is_true(piece.create(ms, full_piece))
        assertion.array_equal(full_piece.export(), raw)

        ms.Position() = 2
        Dim sub_piece As piece = Nothing
        assertion.is_true(piece.create(ms, 4UI, sub_piece))
        assertion.array_equal(sub_piece.export(), New Byte() {raw(2), raw(3), raw(4), raw(5)})

        ms.Position() = 0
        Dim got1() As Byte = Nothing
        Dim got2() As Byte = Nothing
        assertion.is_true(chunk.consume_from(ms, got1))
        assertion.array_equal(got1, first)
        assertion.is_true(chunk.consume_from(ms, got2))
        assertion.array_equal(got2, second)
        assertion.equal(ms.Position(), CLng(raw.Length))
    End Sub

    <test>
    Private Shared Sub consume_from_and_piece_create_support_sliced_non_exposable_and_wrapped_streams()
        Dim first() As Byte = {10, 20, 30, 40}
        Dim second() As Byte = {50, 60, 70}
        Dim raw() As Byte = Nothing
        Using builder As New IO.MemoryStream()
            assertion.is_true(chunk.append_to(first, builder))
            assertion.is_true(chunk.append_to(second, builder))
            raw = builder.ToArray()
        End Using

        Dim backing(raw.Length + 4) As Byte
        backing(0) = &HFF
        backing(1) = &HFE
        backing(2) = &HFD
        System.Array.Copy(raw, 0, backing, 3, raw.Length)
        Using sliced As New IO.MemoryStream(backing, 3, raw.Length, True, True)
            verify_chunk_and_piece(sliced, first, second, raw)
        End Using

        Using non_exposable As New IO.MemoryStream(raw)
            verify_chunk_and_piece(non_exposable, first, second, raw)
        End Using

        Using inner As New IO.MemoryStream(raw),
              chunked As New chunked_read_stream(inner, 2),
              wrapped As IO.MemoryStream = memory_stream.wrap(chunked)
            verify_chunk_and_piece(wrapped, first, second, raw)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
