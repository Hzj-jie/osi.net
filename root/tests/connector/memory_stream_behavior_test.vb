
Imports System.IO
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class memory_stream_behavior_test
    Inherits [case]

    Private Shared Function write_after_shrink() As Boolean
        Dim ms As New MemoryStream()
        Dim buff() As Byte = Nothing
        buff = rnd_bytes()
        ms.Write(buff, 0, array_size(buff))
        assertion.equal(ms.Position(), array_size(buff))
        Dim buff2() As Byte = Nothing
        buff2 = ms.fit_buffer()
        assertion.array_equal(buff, buff2)
        ms.Write(buff, 0, array_size(buff))
        assertion.equal(ms.Position(), array_size(buff) << 1)
        buff2 = ms.fit_buffer()
        buff.append(buff)
        assertion.array_equal(buff, buff2)
        Return True
    End Function

    Private Shared Function new_overflow_bounds() As Boolean
        Dim ms As MemoryStream = Nothing
        Dim b() As Byte = {1, 2, 3}
        assertion.is_false(memory_stream.[New](b, max_int32, 2, ms))
        assertion.is_false(memory_stream.[New](b, 2, max_int32, ms))
        assertion.is_false(memory_stream.[New]("abc", max_int32, 2, ms))
        assertion.is_false(memory_stream.[New]("abc", 2, max_int32, ms))
        assertion.is_false(memory_stream.[New](CType(Nothing, String), ms))
        assertion.is_false(memory_stream.[New](CType(Nothing, String), 0, 0, Encoding.UTF8, ms))
        assertion.is_true(memory_stream.[New]("", ms))
        assertion.equal(ms.Length(), 0L)
        ms.Dispose()
        assertion.is_true(memory_stream.[New]("", 0, 0, Encoding.UTF8, ms))
        assertion.equal(ms.Length(), 0L)
        ms.Dispose()
        assertion.is_true(memory_stream.[New](b, 1, 2, ms))
        ms.Dispose()
        assertion.is_true(memory_stream.[New]("abc", 1, 2, ms))
        ms.Dispose()

        assertion.is_false(memory_stream.from_index(b, -1, ms))
        assertion.is_false(memory_stream.from_index(b, min_int32, ms))
        assertion.is_true(memory_stream.from_index(b, 1, ms))
        assertion.equal(ms.Position(), 1L)
        assertion.equal(ms.Length(), 3L)
        assertion.equal(ms.unread_length(), 2UI)
        assertion.array_equal(ms.trim_used().ToArray(), New Byte() {2, 3})
        ms.Dispose()
        assertion.is_true(memory_stream.from_index(b, 3, ms))
        assertion.equal(ms.Position(), 3L)
        assertion.equal(ms.Length(), 3L)
        assertion.equal(ms.unread_length(), 0UI)
        ms.Dispose()

        assertion.is_true(memory_stream.[New]("hello", Encoding.UTF8, ms))
        assertion.array_equal(ms.ToArray(), Encoding.UTF8.GetBytes("hello"))
        ms.Dispose()
        Using ms2 As MemoryStream = memory_stream.[of]("hello", Encoding.UTF8)
            assertion.array_equal(ms2.ToArray(), Encoding.UTF8.GetBytes("hello"))
        End Using
        Using ms3 As MemoryStream = memory_stream.[of]("hello", Encoding.Unicode)
            assertion.array_equal(ms3.ToArray(), Encoding.Unicode.GetBytes("hello"))
        End Using
        Return True
    End Function

    Private Shared Function clone_is_exposable_and_expandable() As Boolean
        Using ms As New MemoryStream()
            Dim src() As Byte = {1, 2, 3, 4, 5}
            ms.Write(src, 0, array_size_i(src))
            ms.Position() = 2
            Using c As MemoryStream = ms.clone()
                c.assert_valid()
                assertion.equal(c.Position(), 2L)
                assertion.equal(c.Length(), 5L)
                assertion.array_equal(c.ToArray(), src)
                assertion.equal(c.unread_compare_to(ms), 0)

                Dim buf() As Byte = Nothing
                Dim off As UInt32 = 0
                Dim len As UInt32 = 0
                c.get_buffer(buf, off, len)
                assertion.is_not_null(buf)
                assertion.equal(off, CUInt(2))
                assertion.equal(len, CUInt(5))

                Using c2 As MemoryStream = c.clone()
                    c2.assert_valid()
                    assertion.equal(c2.unread_compare_to(c), 0)
                    assertion.array_equal(c2.read_to_end(), New Byte() {3, 4, 5})
                End Using

                c.Position() = c.Length()
                c.Write(New Byte() {6, 7}, 0, 2)
                assertion.array_equal(c.fit_buffer(), New Byte() {1, 2, 3, 4, 5, 6, 7})
            End Using
            assertion.equal(ms.Position(), 2L)
            assertion.array_equal(ms.ToArray(), src)
        End Using
        Return True
    End Function

    Private NotInheritable Class chunked_stream
        Inherits Stream

        Private ReadOnly inner As Stream
        Private ReadOnly max_chunk As Int32

        Public Sub New(ByVal inner As Stream, ByVal max_chunk As Int32)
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

        Public Overrides Function Seek(ByVal offset As Long, ByVal origin As SeekOrigin) As Long
            Return inner.Seek(offset, origin)
        End Function

        Public Overrides Sub SetLength(ByVal value As Long)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            Throw New NotSupportedException()
        End Sub
    End Class

    Private NotInheritable Class throwing_write_stream
        Inherits Stream

        Public Overrides ReadOnly Property CanRead As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite As Boolean
            Get
                Return True
            End Get
        End Property

        Public Overrides ReadOnly Property Length As Long
            Get
                Throw New NotSupportedException()
            End Get
        End Property

        Public Overrides Property Position As Long
            Get
                Throw New NotSupportedException()
            End Get
            Set(ByVal value As Long)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            Throw New NotSupportedException()
        End Function

        Public Overrides Function Seek(ByVal offset As Long, ByVal origin As SeekOrigin) As Long
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Long)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            Throw New InvalidOperationException("write failed")
        End Sub
    End Class

    Private Shared Sub verify_stream_ops(ByVal ms As MemoryStream,
                                         ByVal expected_payload() As Byte,
                                         ByVal expected_int As Int32,
                                         ByVal expected_str As String,
                                         ByVal expected_origin As UInt32)
        ms.assert_valid()
        ms.Position() = 1
        Dim buf() As Byte = Nothing
        Dim off As UInt32 = 0
        Dim len As UInt32 = 0
        ms.get_buffer(buf, off, len)
        assertion.is_not_null(buf)
        assertion.equal(off, expected_origin + 1UI)
        assertion.equal(len, expected_origin + CUInt(expected_payload.Length))
        assertion.equal(buf(CInt(off)), expected_payload(1))

        Using reference As MemoryStream = memory_stream.of(expected_payload)
            reference.Position() = 1
            assertion.equal(ms.unread_compare_to(reference), 0)
            assertion.equal(reference.unread_compare_to(ms), 0)
        End Using

        Dim tail(expected_payload.Length - 2) As Byte
        assertion.is_true(ms.try_read(tail))
        assertion.equal(ms.Position(), CLng(expected_payload.Length))
        For i As Int32 = 0 To tail.Length - 1
            assertion.equal(tail(i), expected_payload(i + 1))
        Next

        ms.Position() = 2
        Dim too_big(expected_payload.Length) As Byte
        assertion.is_false(ms.try_read(too_big))
        assertion.equal(ms.Position(), 2L)

        ms.Position() = 0
        assertion.array_equal(ms.read_to_end(), expected_payload)

        ms.Position() = 0
        Dim got_int As Int32 = 0
        Dim got_str As String = Nothing
        assertion.is_true(bytes_serializer.consume_from(ms, got_int))
        assertion.equal(got_int, expected_int)
        assertion.is_true(bytes_serializer.consume_from(ms, got_str))
        assertion.equal(got_str, expected_str)
        assertion.equal(ms.Position(), CLng(expected_payload.Length))

        ms.Position() = sizeof_int32 + sizeof_uint32
        Dim read_str As String = Nothing
        assertion.is_true(bytes_serializer.read_from(ms, read_str))
        assertion.equal(read_str, expected_str)
        assertion.equal(ms.Position(), CLng(expected_payload.Length))
    End Sub

    Private Shared Function sliced_non_exposable_and_wrapped_streams() As Boolean
        Dim expected_int As Int32 = &H12345678
        Dim expected_str As String = "sliced-ok"
        Dim payload() As Byte = Nothing
        Using builder As New MemoryStream()
            assertion.is_true(bytes_serializer.append_to(expected_int, builder))
            assertion.is_true(bytes_serializer.append_to(expected_str, builder))
            payload = builder.ToArray()
        End Using

        ' (a) Sliced exposable MemoryStream with non-zero ArraySegment.Offset (decoy prefix bytes at 0..2).
        Dim backing(payload.Length + 4) As Byte
        backing(0) = &HDE
        backing(1) = &HAD
        backing(2) = &HBE
        Array.Copy(payload, 0, backing, 3, payload.Length)
        backing(payload.Length + 3) = &HEF
        backing(payload.Length + 4) = &H99
        Using sliced As New MemoryStream(backing, 3, payload.Length, True, True)
            verify_stream_ops(sliced, payload, expected_int, expected_str, 3UI)
        End Using

        ' (b) Standard non-exposable MemoryStream.
        Using non_exposable As New MemoryStream(payload)
            verify_stream_ops(non_exposable, payload, expected_int, expected_str, 0UI)
        End Using

        ' (c) memory_stream.wrap over a chunked stream (2 bytes per Read) + WriteTo Position restore on throw.
        Using inner As New MemoryStream(payload),
              chunked As New chunked_stream(inner, 2),
              wrapped As MemoryStream = memory_stream.wrap(chunked)
            verify_stream_ops(wrapped, payload, expected_int, expected_str, 0UI)
            assertion.array_equal(wrapped.ToArray(), payload)
            wrapped.Position() = 3
            assertion.thrown(Of InvalidOperationException)(
                Sub()
                    Using bad_dest As New throwing_write_stream()
                        wrapped.WriteTo(bad_dest)
                    End Using
                End Sub)
            assertion.equal(wrapped.Position(), 3L)
        End Using
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return write_after_shrink() AndAlso
               new_overflow_bounds() AndAlso
               clone_is_exposable_and_expandable() AndAlso
               sliced_non_exposable_and_wrapped_streams()
    End Function
End Class
