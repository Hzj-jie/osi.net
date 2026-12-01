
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

    Public Overrides Function run() As Boolean
        Return write_after_shrink() AndAlso
               new_overflow_bounds() AndAlso
               clone_is_exposable_and_expandable()
    End Function
End Class
