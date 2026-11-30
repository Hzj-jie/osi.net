
Imports System.IO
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
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return write_after_shrink() AndAlso
               new_overflow_bounds()
    End Function
End Class
