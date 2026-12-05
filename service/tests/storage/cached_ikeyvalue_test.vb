
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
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

    <attributes.test>
    Private Shared Sub mutating_caller_value_buffer_does_not_corrupt_cache()
        Dim backing As isynckeyvalue = New memory()
        Dim kv As ikeyvalue = adapter.cached(backing, CULng(32), CULng(64))
        Dim ok As New ref(Of Boolean)()
        Dim got As New ref(Of Byte())()
        Dim k1() As Byte = str_bytes("val_k1")
        Dim expected1() As Byte = {10, 20, 30, 40}
        Dim write_buf() As Byte = {10, 20, 30, 40}

        assertion.is_true(async_sync(kv.modify(k1, write_buf, ok)))
        assertion.is_true(+ok)
        write_buf(0) = 99
        assertion.is_true(async_sync(kv.read(k1, got)))
        assertion.array_equal(+got, expected1)

        got.get()(1) = 88
        assertion.is_true(async_sync(kv.read(k1, got)))
        assertion.array_equal(+got, expected1)

        ' Cold read populating the cache must also isolate returned value buffers.
        Dim k2() As Byte = str_bytes("val_k2")
        Dim expected2() As Byte = {5, 6, 7}
        Dim sync_ok As Boolean = False
        assertion.is_true(backing.modify(k2, expected2, sync_ok))
        assertion.is_true(sync_ok)
        assertion.is_true(async_sync(kv.read(k2, got)))
        assertion.array_equal(+got, expected2)
        got.get()(2) = 77
        assertion.is_true(async_sync(kv.read(k2, got)))
        assertion.array_equal(+got, expected2)

        ' Negative-cached missing key remains Nothing.
        assertion.is_true(async_sync(kv.read(str_bytes("missing"), got)))
        assertion.is_null(+got)
        assertion.is_true(async_sync(kv.read(str_bytes("missing"), got)))
        assertion.is_null(+got)
    End Sub

    Private NotInheritable Class mutating_failing_ikeyvalue
        Implements ikeyvalue

        Private ReadOnly inner As isynckeyvalue
        Public fail_ops As Boolean
        Public fail_bool As Boolean = True

        Public Sub New(ByVal inner As isynckeyvalue)
            Me.inner = inner
        End Sub

        Public Function append(ByVal key() As Byte,
                               ByVal value() As Byte,
                               ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.append
            Return sync_async(Function() As Boolean
                                  If fail_ops Then
                                      result.set(fail_bool)
                                      Return False
                                  End If
                                  Dim r As Boolean = False
                                  Dim ok As Boolean = inner.append(key, value, r)
                                  result.set(r)
                                  Return ok
                              End Function)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.capacity
            Return sync_async(Function() As Boolean
                                  Dim r As Int64 = 0
                                  Dim ok As Boolean = inner.capacity(r)
                                  If Not result Is Nothing Then
                                      result.set(r)
                                  End If
                                  Return ok
                              End Function)
        End Function

        Public Function delete(ByVal key() As Byte,
                               ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.delete
            Return sync_async(Function() As Boolean
                                  If fail_ops Then
                                      result.set(fail_bool)
                                      Return False
                                  End If
                                  Dim r As Boolean = False
                                  Dim ok As Boolean = inner.delete(key, r)
                                  result.set(r)
                                  Return ok
                              End Function)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.empty
            Return sync_async(Function() As Boolean
                                  Dim r As Boolean = False
                                  Dim ok As Boolean = inner.empty(r)
                                  If Not result Is Nothing Then
                                      result.set(r)
                                  End If
                                  Return ok
                              End Function)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.full
            Return sync_async(Function() As Boolean
                                  Dim r As Boolean = False
                                  Dim ok As Boolean = inner.full(r)
                                  If Not result Is Nothing Then
                                      result.set(r)
                                  End If
                                  Return ok
                              End Function)
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue.heartbeat
            Return sync_async(Function() inner.heartbeat())
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.keycount
            Return sync_async(Function() As Boolean
                                  Dim r As Int64 = 0
                                  Dim ok As Boolean = inner.keycount(r)
                                  If Not result Is Nothing Then
                                      result.set(r)
                                  End If
                                  Return ok
                              End Function)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue.list
            Return sync_async(Function() As Boolean
                                  Dim r As vector(Of Byte()) = Nothing
                                  Dim ok As Boolean = inner.list(r)
                                  If Not result Is Nothing Then
                                      result.set(r)
                                  End If
                                  Return ok
                              End Function)
        End Function

        Public Function modify(ByVal key() As Byte,
                               ByVal value() As Byte,
                               ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.modify
            Return sync_async(Function() As Boolean
                                  If fail_ops Then
                                      result.set(fail_bool)
                                      Return False
                                  End If
                                  Dim r As Boolean = False
                                  Dim ok As Boolean = inner.modify(key, value, r)
                                  result.set(r)
                                  Return ok
                              End Function)
        End Function

        Public Function read(ByVal key() As Byte,
                             ByVal value As ref(Of Byte())) As event_comb Implements ikeyvalue.read
            Return sync_async(Function() As Boolean
                                  If fail_ops Then
                                      value.set(New Byte() {9, 9})
                                      Return False
                                  End If
                                  Dim r() As Byte = Nothing
                                  Dim ok As Boolean = inner.read(key, r)
                                  value.set(r)
                                  Return ok
                              End Function)
        End Function

        Public Function retire() As event_comb Implements ikeyvalue.retire
            Return sync_async(Function() inner.retire())
        End Function

        Public Function seek(ByVal key() As Byte,
                             ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.seek
            Return sync_async(Function() As Boolean
                                  If fail_ops Then
                                      result.set(fail_bool)
                                      Return False
                                  End If
                                  Dim r As Boolean = False
                                  Dim ok As Boolean = inner.seek(key, r)
                                  result.set(r)
                                  Return ok
                              End Function)
        End Function

        Public Function sizeof(ByVal key() As Byte,
                               ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.sizeof
            Return sync_async(Function() As Boolean
                                  If fail_ops Then
                                      result.set(42L)
                                      Return False
                                  End If
                                  Dim r As Int64 = 0
                                  Dim ok As Boolean = inner.sizeof(key, r)
                                  result.set(r)
                                  Return ok
                              End Function)
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue.stop
            Return sync_async(Function() inner.stop())
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.valuesize
            Return sync_async(Function() As Boolean
                                  Dim r As Int64 = 0
                                  Dim ok As Boolean = inner.valuesize(r)
                                  If Not result Is Nothing Then
                                      result.set(r)
                                  End If
                                  Return ok
                              End Function)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub failing_impl_preserves_caller_refs_and_does_not_poison_cache()
        Dim backing As New memory()
        Dim mock As New mutating_failing_ikeyvalue(backing)
        Dim kv As ikeyvalue = adapter.cached(mock, CULng(32), CULng(64))
        Dim k() As Byte = str_bytes("k_fail")
        Dim payload() As Byte = {1, 2, 3}
        Dim sync_ok As Boolean = False
        assertion.is_true(backing.modify(k, payload, sync_ok))
        assertion.is_true(sync_ok)

        mock.fail_ops = True
        Dim bool_ref As New ref(Of Boolean)(False)
        Dim val_sentinel() As Byte = {7, 7}
        Dim val_ref As New ref(Of Byte())(val_sentinel)
        Dim sz_ref As New ref(Of Int64)(-77L)

        mock.fail_bool = True
        assertion.is_false(async_sync(kv.append(k, {4}, bool_ref)))
        assertion.is_false(+bool_ref)
        assertion.is_false(async_sync(kv.delete(k, bool_ref)))
        assertion.is_false(+bool_ref)
        assertion.is_false(async_sync(kv.modify(k, {5}, bool_ref)))
        assertion.is_false(+bool_ref)
        assertion.is_false(async_sync(kv.seek(k, bool_ref)))
        assertion.is_false(+bool_ref)
        assertion.is_false(async_sync(kv.read(k, val_ref)))
        assertion.reference_equal(+val_ref, val_sentinel)
        assertion.is_false(async_sync(kv.sizeof(k, sz_ref)))
        assertion.equal(+sz_ref, -77L)

        ' Null output refs also fail cleanly without throwing.
        assertion.is_false(async_sync(kv.append(k, {4}, Nothing)))
        assertion.is_false(async_sync(kv.delete(k, Nothing)))
        assertion.is_false(async_sync(kv.modify(k, {5}, Nothing)))
        assertion.is_false(async_sync(kv.seek(k, Nothing)))
        assertion.is_false(async_sync(kv.read(k, Nothing)))
        assertion.is_false(async_sync(kv.sizeof(k, Nothing)))

        ' Cache was not poisoned by any of the failed operations.
        mock.fail_ops = False
        assertion.is_true(async_sync(kv.seek(k, bool_ref)))
        assertion.is_true(+bool_ref)
        assertion.is_true(async_sync(kv.sizeof(k, sz_ref)))
        assertion.equal(+sz_ref, 3L)
        assertion.is_true(async_sync(kv.read(k, val_ref)))
        assertion.array_equal(+val_ref, payload)

        ' Null output refs succeed cleanly when impl succeeds.
        Dim k2() As Byte = str_bytes("k_null_ref")
        assertion.is_true(async_sync(kv.modify(k2, {8}, Nothing)))
        assertion.is_true(async_sync(kv.append(k2, {9}, Nothing)))
        assertion.is_true(async_sync(kv.seek(k2, Nothing)))
        assertion.is_true(async_sync(kv.sizeof(k2, Nothing)))
        assertion.is_true(async_sync(kv.read(k2, Nothing)))
        assertion.is_true(async_sync(kv.delete(k2, Nothing)))
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    <attributes.test>
    Private Shared Sub modify_null_and_empty_value_caches_existing_zero_byte_entry()
        Dim backing As New memory()
        Dim kv As ikeyvalue = adapter.cached(backing, CULng(16), CULng(64))
        Dim ok As New ref(Of Boolean)()
        Dim exists As New ref(Of Boolean)()
        Dim sz As New ref(Of Int64)()
        Dim got As New ref(Of Byte())()
        Dim backing_exists As Boolean = False

        Dim k_null() As Byte = str_bytes("k_null")
        assertion.is_true(async_sync(kv.modify(k_null, Nothing, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.seek(k_null, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync(kv.sizeof(k_null, sz)))
        assertion.equal(+sz, 0L)
        assertion.is_true(async_sync(kv.read(k_null, got)))
        assertion.is_not_null(+got)
        assertion.equal(array_size(+got), 0UI)
        assertion.is_true(async_sync(kv.delete(k_null, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.seek(k_null, exists)))
        assertion.is_false(+exists)
        assertion.is_true(async_sync(kv.sizeof(k_null, sz)))
        assertion.equal(+sz, -1L)
        assertion.is_true(async_sync(kv.read(k_null, got)))
        assertion.is_null(+got)
        assertion.is_true(backing.seek(k_null, backing_exists))
        assertion.is_false(backing_exists)

        Dim k_empty() As Byte = str_bytes("k_empty")
        assertion.is_true(async_sync(kv.modify(k_empty, New Byte() {}, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(kv.seek(k_empty, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync(kv.sizeof(k_empty, sz)))
        assertion.equal(+sz, 0L)
        assertion.is_true(async_sync(kv.read(k_empty, got)))
        assertion.is_not_null(+got)
        assertion.equal(array_size(+got), 0UI)
        assertion.is_true(async_sync(kv.delete(k_empty, ok)))
        assertion.is_true(+ok)
        assertion.is_true(backing.seek(k_empty, backing_exists))
        assertion.is_false(backing_exists)
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class cached_ikeyvalue_cancel_test
    Private NotInheritable Class blocking_ikeyvalue
        Implements ikeyvalue

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public ReadOnly read_calls As New atomic_int()
        Public ReadOnly seek_calls As New atomic_int()
        Public ReadOnly sizeof_calls As New atomic_int()

        Private Function run_op(ByVal mutate As Action) As event_comb
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not s Is Nothing Then
                                               s.mark()
                                           End If
                                           If Not g Is Nothing Then
                                               Return waitfor(g) AndAlso goto_next()
                                           End If
                                           Return goto_next()
                                       End Function,
                                       Function() As Boolean
                                           If Not mutate Is Nothing Then
                                               mutate()
                                           End If
                                           If Not d Is Nothing Then
                                               d.mark()
                                           End If
                                           Return goto_end()
                                       End Function)
            inner_ec.set(leaf)
            If wrap_nested Then
                Return New event_comb(Function() As Boolean
                                          Return waitfor(leaf) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return leaf.end_result() AndAlso goto_end()
                                      End Function)
            End If
            Return leaf
        End Function

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.append
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.capacity
            Return sync_async(Sub() eva(result, 1024L))
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.delete
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.empty
            Return sync_async(Sub() eva(result, False))
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.full
            Return sync_async(Sub() eva(result, False))
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue.heartbeat
            Return run_op(Nothing)
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.keycount
            Return sync_async(Sub() eva(result, 1L))
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue.list
            Return sync_async(Sub() eva(result, New vector(Of Byte())()))
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.modify
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte())) As event_comb Implements ikeyvalue.read
            read_calls.increment()
            Return run_op(Sub() eva(result, New Byte() {9, 8}))
        End Function

        Public Function retire() As event_comb Implements ikeyvalue.retire
            Return run_op(Nothing)
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.seek
            seek_calls.increment()
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.sizeof
            sizeof_calls.increment()
            Return run_op(Sub() eva(result, 2L))
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue.stop
            Return event_comb.succeeded()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.valuesize
            Return sync_async(Sub() eva(result, 2L))
        End Function
    End Class

    Private Shared Sub verify_cancel_and_timeout(ByVal backend As blocking_ikeyvalue,
                                                 ByVal invoke As Func(Of event_comb),
                                                 ByVal reset_sentinel As Action,
                                                 ByVal assert_sentinel As Action)
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                Dim s As New signal_event()
                Dim g As New signal_event()
                Dim d As New signal_event()
                backend.started = s
                backend.gate = g
                backend.done = d
                backend.wrap_nested = nested
                backend.inner_ec.clear()
                reset_sentinel()
                Dim ec As event_comb = invoke()
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(2000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+backend.inner_ec).pending(), 1, 2000))
                    End If
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                    If Not nested Then
                        If assertion.is_true(sleep_wait_until(Function() (+backend.inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+backend.inner_ec).end_result())
                        End If
                    End If
                Finally
                    g.mark()
                    If nested Then
                        assertion.is_true(d.wait(5000))
                        sleep(20)
                    ElseIf Not (+backend.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+backend.inner_ec).end(), 1, 2000)
                    End If
                End Try
                assert_sentinel()
            Next
        Next
        backend.started = Nothing
        backend.gate = Nothing
        backend.done = Nothing
        backend.wrap_nested = False
    End Sub

    <attributes.test>
    Private Shared Sub all_async_wrappers_forward_cancel_and_timeout_without_corrupting_cache()
        Dim backend As New blocking_ikeyvalue()
        Dim kv As ikeyvalue = adapter.cached(backend, CULng(16), CULng(64))
        Try
            Dim k_cached() As Byte = str_bytes("k_cached")
            Dim initial_val() As Byte = {1, 2, 3}
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(kv.modify(k_cached, initial_val, ok)))
            assertion.is_true(+ok)

            Dim br As New ref(Of Boolean)()
            Dim sentinel_bytes() As Byte = {7}
            Dim vr As New ref(Of Byte())()
            Dim sr As New ref(Of Int64)()

            ' append, delete, modify, heartbeat, retire on cached key leave cache intact.
            verify_cancel_and_timeout(backend,
                                      Function() kv.append(k_cached, New Byte() {4}, br),
                                      Sub() br.set(False),
                                      Sub() assertion.is_false(+br))
            verify_cancel_and_timeout(backend,
                                      Function() kv.delete(k_cached, br),
                                      Sub() br.set(False),
                                      Sub() assertion.is_false(+br))
            verify_cancel_and_timeout(backend,
                                      Function() kv.modify(k_cached, New Byte() {5}, br),
                                      Sub() br.set(False),
                                      Sub() assertion.is_false(+br))
            verify_cancel_and_timeout(backend,
                                      Function() kv.heartbeat(),
                                      Sub()
                                      End Sub,
                                      Sub()
                                      End Sub)
            verify_cancel_and_timeout(backend,
                                      Function() kv.retire(),
                                      Sub()
                                      End Sub,
                                      Sub()
                                      End Sub)

            backend.read_calls.exchange(0)
            assertion.is_true(async_sync(kv.read(k_cached, vr)))
            assertion.array_equal(+vr, initial_val)
            assertion.equal(+backend.read_calls, 0)

            ' read, seek, sizeof on uncached keys forward cancel/timeout and do not populate cache.
            Dim k_read() As Byte = str_bytes("k_read")
            verify_cancel_and_timeout(backend,
                                      Function() kv.read(k_read, vr),
                                      Sub() vr.set(sentinel_bytes),
                                      Sub() assertion.reference_equal(+vr, sentinel_bytes))
            backend.read_calls.exchange(0)
            assertion.is_true(async_sync(kv.read(k_read, vr)))
            assertion.equal(+backend.read_calls, 1)
            assertion.array_equal(+vr, New Byte() {9, 8})

            Dim k_seek() As Byte = str_bytes("k_seek")
            verify_cancel_and_timeout(backend,
                                      Function() kv.seek(k_seek, br),
                                      Sub() br.set(False),
                                      Sub() assertion.is_false(+br))
            backend.seek_calls.exchange(0)
            assertion.is_true(async_sync(kv.seek(k_seek, br)))
            assertion.equal(+backend.seek_calls, 1)
            assertion.is_true(+br)

            Dim k_sizeof() As Byte = str_bytes("k_sizeof")
            verify_cancel_and_timeout(backend,
                                      Function() kv.sizeof(k_sizeof, sr),
                                      Sub() sr.set(-33L),
                                      Sub() assertion.equal(+sr, -33L))
            backend.sizeof_calls.exchange(0)
            assertion.is_true(async_sync(kv.sizeof(k_sizeof, sr)))
            assertion.equal(+backend.sizeof_calls, 1)
            assertion.equal(+sr, 2L)
        Finally
            assertion.is_true(async_sync(kv.stop()))
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
