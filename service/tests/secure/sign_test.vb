
Imports System.Security.Cryptography
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.template
Imports osi.root.utt
Imports osi.service.argument
Imports osi.service.secure
Imports osi.service.secure.sign

Public Class sign_test
    Inherits chained_case_wrapper

    Private Shared Function c(ByVal ParamArray s() As signer) As [case]()
        assert(Not isemptyarray(s))
        Dim r() As [case] = Nothing
        ReDim r(array_size(s) - uint32_1)
        For i As UInt32 = uint32_0 To array_size(s) - uint32_1
            r(i) = repeat(New sign_case(s(i)), 1000)
        Next
        Return r
    End Function

    Public Sub New()
        MyBase.New(c(sign.all_signers()))
    End Sub

    Private Class sign_case
        Inherits [case]

        Private ReadOnly s As signer

        Public Sub New(ByVal s As signer)
            assert(Not s Is Nothing)
            Me.s = s
        End Sub

        Public Overrides Function run() As Boolean
            Dim k() As Byte = Nothing
            Dim b() As Byte = Nothing
            Dim o() As Byte = Nothing
            Dim o2() As Byte = Nothing
            k = rnd_bytes(rnd_uint(100, 200))
            b = rnd_bytes(rnd_uint(2048, 4096))
            assertion.is_true(s.sign(k, b, o))
            assertion.is_true(s.sign(k, b, o2))
            assertion.array_equal(o, o2)
            Dim l As UInt32 = uint32_0
            Dim r As UInt32 = uint32_0
            l = rnd_uint(10, 100)
            r = rnd_uint(500, 1000)
            assertion.is_true(s.sign(k, b, l, r, o))
            assertion.is_true(s.sign(k, b, l, r, o2))
            assertion.array_equal(o, o2)
            Dim slice(CInt(r) - 1) As Byte
            arrays.copy(slice, uint32_0, b, l, r)
            assertion.is_true(s.sign(k, slice, o2))
            assertion.array_equal(o, o2)

            For i As Int32 = 0 To 3
                Dim b2() As Byte = Nothing
                b2 = rnd_bytes(rnd_uint(2048, 4096))
                assertion.is_true(s.sign(k, b, o))
                assertion.is_true(s.sign(k, b2, o2))
                If memcmp(o, o2) <> 0 Then
                    Return True
                End If
            Next
            assertion.is_true(False)
            Return True
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class merge_hasher_test
    <attributes.test>
    Private Shared Sub concat_computes_single_hash()
        Dim k() As Byte = {1, 2, 3}
        Dim d() As Byte = {4, 5, 6, 7}
        Dim kd() As Byte = {1, 2, 3, 4, 5, 6, 7}
        Dim o() As Byte = Nothing

        assertion.is_true(md5_merge_hasher.concat.sign(k, d, o))
        Using h As MD5 = MD5.Create()
            assertion.array_equal(o, h.ComputeHash(kd))
        End Using

        assertion.is_true(hash_algorithm_merge_hasher(Of hash_algorithm_merge_hasher.sha256_new).concat.sign(k, d, o))
        Using h As SHA256 = SHA256.Create()
            assertion.array_equal(o, h.ComputeHash(kd))
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class hasher_bounds_test
    <attributes.test>
    Private Shared Sub offset_count_overflow_and_empty()
        Dim k() As Byte = {1, 2, 3}
        Dim d() As Byte = {4, 5, 6}
        Dim o() As Byte = Nothing
        assertion.is_false(md5_merge_hasher.concat.sign(k, d, max_uint32, CUInt(2), o))
        assertion.is_false(md5_merge_hasher.concat.sign(k, d, CUInt(2), max_uint32, o))
        assertion.is_false(md5_merge_hasher.concat.sign(Nothing, d, uint32_0, CUInt(2), o))
        assertion.is_true(md5_merge_hasher.concat.sign(k, d, uint32_0, uint32_0, o))
        assertion.is_true(isemptyarray(o))
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class signer_constructor_resolve_test
    Private Shared Function resolve_and_sign(ByVal args As String) As Byte()
        Dim s As signer = Nothing
        assertion.is_true(osi.service.device.constructor.resolve(New var(args), s))
        assertion.is_not_null(s)
        Dim k() As Byte = {1, 2, 3, 4}
        Dim d() As Byte = {5, 6, 7, 8, 9}
        Dim o() As Byte = Nothing
        assertion.is_true(s.sign(k, d, o))
        assertion.is_false(isemptyarray(o))
        Return o
    End Function

    <attributes.test>
    Private Shared Sub resolve_all_signer_families()
        Dim hmac_sha256_sig() As Byte = resolve_and_sign("--type=hmac_sha256")
        assertion.equal(array_size(hmac_sha256_sig), CUInt(32))

        Dim hmac_md5_sig() As Byte = resolve_and_sign("--type=hmac_md5")
        assertion.equal(array_size(hmac_md5_sig), CUInt(16))

        Dim md5_concat() As Byte = resolve_and_sign("--type=md5")
        Dim md5_ring() As Byte = resolve_and_sign("--type=md5 --merger=ring")
        Dim md5_xor() As Byte = resolve_and_sign("--type=md5 --merger=xor")
        assertion.equal(array_size(md5_concat), CUInt(16))
        assertion.equal(array_size(md5_ring), CUInt(16))
        assertion.equal(array_size(md5_xor), CUInt(16))
        assertion.array_not_equal(md5_concat, md5_ring)
        assertion.array_not_equal(md5_concat, md5_xor)

        Dim sha256_concat() As Byte = resolve_and_sign("--type=sha256")
        Dim sha256_ring() As Byte = resolve_and_sign("--type=sha256 --merger=ring")
        Dim sha256_xor() As Byte = resolve_and_sign("--type=sha256 --merger=xor")
        assertion.equal(array_size(sha256_concat), CUInt(32))
        assertion.equal(array_size(sha256_ring), CUInt(32))
        assertion.equal(array_size(sha256_xor), CUInt(32))
        assertion.array_not_equal(sha256_concat, sha256_ring)
        assertion.array_not_equal(sha256_concat, sha256_xor)

        resolve_and_sign("--type=bypass")
        resolve_and_sign("--type=xor")
        resolve_and_sign("--type=ring")
    End Sub

    Private Sub New()
    End Sub
End Class
