
Option Explicit On
Option Infer Off
Option Strict On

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

    Public Overrides Function run() As Boolean
        try_get_encoding_test()
        guess_encoding_test()
        try_get_string_test()
        Return True
    End Function
End Class
