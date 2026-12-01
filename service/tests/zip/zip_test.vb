
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.zip

Public Class zip_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New zip_case(), 1024)
    End Sub

    Private Class zip_case
        Inherits [case]

        Private Shared Function run_case(ByVal parameter As String) As Boolean
            Dim zipper As zipper = Nothing
            If assertion.is_true(osi.service.zip.create(parameter, zipper)) AndAlso
               assertion.is_not_null(zipper) AndAlso
               assertion.is_true(Not zipper.bypass() OrElse
                           strsame(parameter, bypass_mode)) Then
                Dim raw() As Byte = Nothing
                raw = rnd_bytes(rnd_int(4096, 65536))
                assert(Not isemptyarray(raw))
                Dim zipped() As Byte = Nothing
                Dim unzipped() As Byte = Nothing
                If assertion.is_true(zipper.zip(raw, zipped)) AndAlso
                   assertion.is_true(zipper.unzip(zipped, unzipped)) Then
                    assertion.array_equal(raw, unzipped)
                    If zipper.bypass() OrElse zipper.bypass2() Then
                        assertion.array_equal(zipped, raw)
                    Else
                        assertion.array_not_equal(zipped, raw)
                    End If
                End If
            End If
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Return run_case("bypass") AndAlso
                   run_case("bypass2") AndAlso
                    run_case("deflate") AndAlso
                    run_case("gzip")
        End Function
    End Class
End Class

<test>
Public NotInheritable Class zip_bounds_test
    <test>
    Private Shared Sub string_zip_overflow_and_empty()
        Dim z As zipper = Nothing
        assertion.is_true(osi.service.zip.create("gzip", z))
        Dim o() As Byte = Nothing
        assertion.is_false(z.zip("abc", max_uint32, CUInt(2), o))
        assertion.is_false(z.zip("abc", CUInt(2), max_uint32, o))
        assertion.is_true(z.zip("", uint32_0, uint32_0, o))
        Dim u As String = Nothing
        assertion.is_true(z.unzip(o, u))
        assertion.equal(u, "")
    End Sub

    <test>
    Private Shared Sub empty_and_null_round_trip_across_all_zippers()
        For Each mode As String In {"bypass", "bypass2", "gzip", "deflate"}
            Dim z As zipper = Nothing
            assertion.is_true(osi.service.zip.create(mode, z), mode)

            For Each s As String In {"", CType(Nothing, String)}
                Dim c() As Byte = Nothing
                Dim u As String = Nothing
                assertion.is_true(z.zip(s, c), mode)
                assertion.is_true(z.unzip(c, u), mode)
                assertion.equal(u, "", mode)
            Next

            For Each b() As Byte In {New Byte() {}, CType(Nothing, Byte())}
                Dim c() As Byte = Nothing
                Dim ub() As Byte = Nothing
                assertion.is_true(z.zip(b, c), mode)
                assertion.is_true(z.unzip(c, ub), mode)
                assertion.is_true(isemptyarray(ub), mode)
            Next
        Next

        Dim out_str As String = Nothing
        assertion.is_true(osi.service.zip.bypass.instance.unzip(CType(Nothing, Byte()), out_str))
        assertion.equal(out_str, "")
        out_str = Nothing
        assertion.is_true(osi.service.zip.bypass2.instance.unzip(CType(Nothing, Byte()), out_str))
        assertion.equal(out_str, "")
    End Sub

    Private Sub New()
    End Sub
End Class
