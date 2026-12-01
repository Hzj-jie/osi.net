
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

    <attributes.test>
    Private Shared Sub mutating_caller_key_buffer_does_not_corrupt_cache()
        Dim kv As ikeyvalue = adapter.cached(New memory(), CULng(32), CULng(64))
        Dim ok As New ref(Of Boolean)()
        Dim got As New ref(Of Byte())()
        Dim sz As New ref(Of Int64)()
        Dim exists As New ref(Of Boolean)()

        ' Write and read using a mutable key buffer, then mutate it in place.
        Dim key_buf() As Byte = {1, 2, 3}
        Dim orig_key() As Byte = {1, 2, 3}
        Dim mutated_key() As Byte = {9, 2, 3}
        Dim val() As Byte = str_bytes("hello")
        assertion.is_true(async_sync(kv.modify(key_buf, val, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.read(key_buf, got)))
        assertion.array_equal(+got, val)
        key_buf(0) = 9

        assertion.is_true(async_sync(kv.read(orig_key, got)))
        assertion.array_equal(+got, val)
        assertion.is_true(async_sync(kv.seek(orig_key, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync(kv.sizeof(orig_key, sz)))
        assertion.equal(+sz, CLng(array_size(val)))

        assertion.is_true(async_sync(kv.seek(mutated_key, exists)))
        assertion.is_false(+exists)
        assertion.is_true(async_sync(kv.read(mutated_key, got)))
        assertion.is_null(+got)
        assertion.is_true(async_sync(kv.sizeof(mutated_key, sz)))
        assertion.equal(+sz, CLng(-1))

        ' Negative seek/sizeof/delete caching must also isolate caller key buffers.
        Dim neg_buf() As Byte = {4, 5, 6}
        assertion.is_true(async_sync(kv.seek(neg_buf, exists)))
        assertion.is_false(+exists)
        assertion.is_true(async_sync(kv.sizeof(neg_buf, sz)))
        assertion.equal(+sz, CLng(-1))
        neg_buf(0) = 1
        neg_buf(1) = 2
        neg_buf(2) = 3
        assertion.is_true(async_sync(kv.seek(orig_key, exists)))
        assertion.is_true(+exists)

        ' Append + delete caching must also isolate caller key buffers.
        Dim app_buf() As Byte = {7, 8, 9}
        assertion.is_true(async_sync(kv.append(app_buf, str_bytes("xy"), ok)))
        assertion.is_true(+ok)
        app_buf(0) = 99
        assertion.is_true(async_sync(kv.seek(New Byte() {99, 8, 9}, exists)))
        assertion.is_false(+exists)
        assertion.is_true(async_sync(kv.read(New Byte() {7, 8, 9}, got)))
        assertion.array_equal(+got, str_bytes("xy"))

        Dim del_buf() As Byte = {7, 8, 9}
        assertion.is_true(async_sync(kv.delete(del_buf, ok)))
        assertion.is_true(+ok)
        del_buf(0) = 1
        del_buf(1) = 2
        del_buf(2) = 3
        assertion.is_true(async_sync(kv.seek(orig_key, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync(kv.read(orig_key, got)))
        assertion.array_equal(+got, val)
    End Sub

    Private Sub New()
    End Sub
End Class
