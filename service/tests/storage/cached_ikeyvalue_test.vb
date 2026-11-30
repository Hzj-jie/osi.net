
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.storage

Public Class cached_ikeyvalue_test
    Inherits istrkeyvt_case

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        Return adapt(adapter.cached(New memory()))
    End Function
End Class

<attributes.test>
Public NotInheritable Class cached_ikeyvalue_large_value_test
    <attributes.test>
    Private Shared Sub modify_large_value_invalidates_stale_value_and_negative_cache()
        Dim kv As ikeyvalue = adapter.cached(New memory(), CULng(16), CULng(8))
        Dim k() As Byte = str_bytes("k1")
        Dim small_val() As Byte = str_bytes("abc")
        Dim large_val() As Byte = str_bytes("0123456789ab")

        Dim ok As New ref(Of Boolean)()
        Dim got As New ref(Of Byte())()
        Dim sz As New ref(Of Int64)()
        Dim exists As New ref(Of Boolean)()

        assertion.is_true(async_sync(kv.modify(k, small_val, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.read(k, got)))
        assertion.array_equal(+got, small_val)

        ' Overwrite cached small value with a value >= max_value_size.
        assertion.is_true(async_sync(kv.modify(k, large_val, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.read(k, got)))
        assertion.array_equal(+got, large_val)
        assertion.is_true(async_sync(kv.sizeof(k, sz)))
        assertion.equal(+sz, CLng(array_size(large_val)))
        assertion.is_true(async_sync(kv.seek(k, exists)))
        assertion.is_true(+exists)

        ' Delete (populates negative v = Nothing), then write a value >= max_value_size.
        assertion.is_true(async_sync(kv.delete(k, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.seek(k, exists)))
        assertion.is_false(+exists)

        assertion.is_true(async_sync(kv.modify(k, large_val, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.seek(k, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync(kv.sizeof(k, sz)))
        assertion.equal(+sz, CLng(array_size(large_val)))
        assertion.is_true(async_sync(kv.read(k, got)))
        assertion.array_equal(+got, large_val)
    End Sub

    Private Sub New()
    End Sub
End Class
