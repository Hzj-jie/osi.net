
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

Public Class compress_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New compress_case(), 1024)
    End Sub

    Private Class compress_case
        Inherits [case]

        Private Shared Function run_case(ByVal compress As _do_val_ref(Of Byte(), Byte(), Boolean),
                                         ByVal decompress As _do_val_ref(Of Byte(), Byte(), Boolean)) As Boolean
            assert(Not compress Is Nothing)
            assert(Not decompress Is Nothing)
            Dim unzipped() As Byte = Nothing
            Dim zipped() As Byte = Nothing
            unzipped = rnd_bytes(rnd_int(1024, 65536))
            If assertion.is_true(compress(unzipped, zipped)) Then
                Dim zipunzipped() As Byte = Nothing
                If assertion.is_true(decompress(zipped, zipunzipped)) Then
                    assertion.array_equal(unzipped, zipunzipped)
                    assertion.array_not_equal(zipped, unzipped)
                End If
            End If
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Return run_case(AddressOf gzip, AddressOf ungzip) AndAlso
                   run_case(AddressOf deflate, AddressOf undeflate)
        End Function
    End Class
End Class

<test>
Public NotInheritable Class compress_bounds_test
    <test>
    Private Shared Sub offset_count_overflow()
        Dim b() As Byte = {1, 2, 3}
        Dim o() As Byte = Nothing
        assertion.is_false(b.gzip(max_uint32, CUInt(2), o))
        assertion.is_false(b.gzip(CUInt(2), max_uint32, o))
        assertion.is_false(b.deflate(max_uint32, CUInt(2), o))
        assertion.is_false(b.deflate(CUInt(2), max_uint32, o))
    End Sub

    <test>
    Private Shared Sub null_and_empty_inputs_round_trip()
        Dim inputs()() As Byte = {CType(Nothing, Byte()), New Byte() {}}
        For Each src() As Byte In inputs
            Dim zipped() As Byte = Nothing
            Dim unzipped() As Byte = Nothing

            assertion.is_true(src.gzip(zipped))
            assertion.is_true(zipped.ungzip(unzipped))
            assertion.is_true(isemptyarray(unzipped))

            zipped = Nothing
            unzipped = Nothing
            assertion.is_true(src.gzip(uint32_0, uint32_0, zipped))
            assertion.is_true(zipped.ungzip(unzipped))
            assertion.is_true(isemptyarray(unzipped))

            zipped = Nothing
            unzipped = Nothing
            assertion.is_true(src.deflate(zipped))
            assertion.is_true(zipped.undeflate(unzipped))
            assertion.is_true(isemptyarray(unzipped))

            zipped = Nothing
            unzipped = Nothing
            assertion.is_true(src.deflate(uint32_0, uint32_0, zipped))
            assertion.is_true(zipped.undeflate(unzipped))
            assertion.is_true(isemptyarray(unzipped))

            assertion.is_false(src.gzip(uint32_1, uint32_0, zipped))
            assertion.is_false(src.gzip(uint32_0, uint32_1, zipped))
            assertion.is_false(src.deflate(uint32_1, uint32_0, zipped))
            assertion.is_false(src.deflate(uint32_0, uint32_1, zipped))
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
