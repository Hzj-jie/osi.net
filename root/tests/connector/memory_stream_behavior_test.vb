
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

    Public Overrides Function run() As Boolean
        Return write_after_shrink() AndAlso
               new_overflow_bounds()
    End Function
End Class
