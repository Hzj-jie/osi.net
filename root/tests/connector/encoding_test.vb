
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt

Public NotInheritable Class encoding_test
    Inherits [case]

    Private Shared Sub try_get_encoding_test()
        Dim encs() As EncodingInfo = Encoding.GetEncodings()
        assertion.is_false(encs.isemptyarray())
        For i As Int32 = 0 To encs.array_size_i() - 1
            If Not assertion.is_not_null(encs(i)) Then
                Continue For
            End If
            Dim n As String = strcat(encs(i).Name(), " [", encs(i).DisplayName(), "] - ", encs(i).CodePage())
            Dim e As Encoding = Nothing
            If assertion.is_true(try_get_encoding(encs(i).Name(), e),
                                 "failed to get encoding from name, ",
                                 n) Then
                assertion.is_not_null(e, n)
            End If
            If assertion.is_true(try_get_encoding(encs(i).CodePage(), e),
                                 "failed to get encoding from codepage, ",
                                 n) Then
                assertion.is_not_null(e, n)
            End If
        Next
    End Sub

    Private Shared Sub guess_encoding_test()
        assertion.equal(memory_stream.of(utf8).guess_encoding(), encodings.utf8_nobom, utf8.hex_str())

        Dim t() As pair(Of Byte(), Encoding) = {
            pair.of(utf8_2, encodings.utf8_nobom),
            pair.of(unicode_be, Encoding.BigEndianUnicode),
            pair.of(unicode, Encoding.Unicode),
            pair.of(utf8, encodings.utf8_nobom),
            pair.of(utf8_bom, Encoding.UTF8),
            pair.of(gbk, encodings.gbk)
        }
        For i As Int32 = 0 To t.array_size_i() - 1
            assertion.equal(memory_stream.of(t(i).first).guess_encoding(), t(i).second, t(i).first.hex_str())
        Next

        Using empty As New System.IO.MemoryStream()
            Dim p_nobom As Double = empty.encoding_possibility(encodings.utf8_nobom)
            assertion.is_false(Double.IsNaN(p_nobom))
            assertion.equal(p_nobom, 0)
            assertion.equal(empty.encoding_possibility(Encoding.UTF8), 0)
            Dim mp As Double = -1
            empty.guess_encoding(mp)
            assertion.equal(mp, 0)
        End Using

        Using ms_bom As System.IO.MemoryStream = memory_stream.of(utf8_bom)
            ms_bom.Position = 5
            assertion.equal(ms_bom.guess_encoding(), Encoding.UTF8)
            assertion.equal(ms_bom.Position, 5L)
        End Using

        Using ms_eof As System.IO.MemoryStream = memory_stream.of(utf8)
            ms_eof.Position = ms_eof.Length
            assertion.equal(ms_eof.guess_encoding(), encodings.utf8_nobom)
            assertion.equal(ms_eof.Position, ms_eof.Length)
        End Using
    End Sub

    Private Shared Sub try_get_string_test()
        Dim s As String = Nothing
        Dim b() As Byte = {65, 66}
        assertion.is_true(Encoding.UTF8.try_get_string(b, 1, 1, s))
        assertion.equal(s, "B")
        assertion.is_false(Encoding.UTF8.try_get_string(b, 1, max_int32, s))
        assertion.is_false(Encoding.UTF8.try_get_string(b, max_int32, 1, s))
    End Sub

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

    Private Shared Sub chunked_stream_test()
        Dim cases() As pair(Of Byte(), Encoding) = {
            pair.of(utf8_bom, Encoding.UTF8),
            pair.of(utf8, encodings.utf8_nobom),
            pair.of(unicode, Encoding.Unicode),
            pair.of(unicode_be, Encoding.BigEndianUnicode)
        }
        For chunk_size As Int32 = 1 To 3
            For i As Int32 = 0 To cases.array_size_i() - 1
                Dim expected_pos As Int64 = Math.Min(5L, CLng(cases(i).first.Length))
                Using raw As MemoryStream = memory_stream.of(cases(i).first),
                      cs As New chunked_stream(raw, chunk_size)
                    cs.Position = expected_pos
                    assertion.equal(cs.encoding_possibility(cases(i).second),
                                    raw.encoding_possibility(cases(i).second))
                    assertion.equal(cs.Position, expected_pos)
                    assertion.equal(cs.guess_encoding(), cases(i).second)
                    assertion.equal(cs.Position, expected_pos)

                    cs.Position = cs.Length
                    assertion.equal(cs.guess_encoding(), cases(i).second)
                    assertion.equal(cs.Position, cs.Length)
                End Using
            Next
        Next
    End Sub

    Public Overrides Function run() As Boolean
        try_get_encoding_test()
        guess_encoding_test()
        chunked_stream_test()
        try_get_string_test()
        Return True
    End Function
End Class
