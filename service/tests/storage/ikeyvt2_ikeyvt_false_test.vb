
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage
Imports store_t = osi.root.formation.unordered_map(Of osi.root.connector.array_ref(Of Byte), Byte())

Public Class ikeyvt2_ikeyvt_false_test
    Inherits istrkeyvt_case

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        Return adapt(adapter.ikeyvalue2_ikeyvt2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()),
                                                adapter.isynckeyvalue2_ikeyvalue2(New memory2())))
    End Function
End Class

<test>
Public NotInheritable Class ikeyvt2_ikeyvt_false_modify_rollback_test
    Private NotInheritable Class controllable_kv2
        Implements ikeyvalue2(Of store_t.iterator)

        Private ReadOnly inner As ikeyvalue2(Of store_t.iterator)
        Public fail_next_write_new As Boolean
        Public reject_next_write_new As Boolean
        Public fail_read_existing As Boolean
        Public override_list As Boolean
        Public list_value As vector(Of Byte())

        Public Sub New(ByVal inner As ikeyvalue2(Of store_t.iterator))
            Me.inner = inner
        End Sub

        Public Function read_existing(ByVal r As store_t.iterator, ByVal value As ref(Of Byte())) As event_comb Implements ikeyvalue2(Of store_t.iterator).read_existing
            If fail_read_existing Then
                Return event_comb.failed()
            End If
            Return inner.read_existing(r, value)
        End Function

        Public Function append_existing(ByVal r As store_t.iterator, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).append_existing
            Return inner.append_existing(r, value, result)
        End Function

        Public Function delete_existing(ByVal r As store_t.iterator, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).delete_existing
            Return inner.delete_existing(r, result)
        End Function

        Public Function seek(ByVal key() As Byte, ByVal r As ref(Of store_t.iterator), ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).seek
            Return inner.seek(key, r, result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue2(Of store_t.iterator).list
            If override_list Then
                Return sync_async(Sub()
                                      eva(result, list_value)
                                  End Sub)
            End If
            Return inner.list(result)
        End Function

        Public Function write_new(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).write_new
            If fail_next_write_new Then
                fail_next_write_new = False
                Return event_comb.failed()
            End If
            If reject_next_write_new Then
                reject_next_write_new = False
                Return sync_async(Sub()
                                      eva(result, False)
                                  End Sub)
            End If
            Return inner.write_new(key, value, result)
        End Function

        Public Function sizeof_existing(ByVal r As store_t.iterator, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of store_t.iterator).sizeof_existing
            Return inner.sizeof_existing(r, result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).full
            Return inner.full(result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).empty
            Return inner.empty(result)
        End Function

        Public Function retire() As event_comb Implements ikeyvalue2(Of store_t.iterator).retire
            Return inner.retire()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of store_t.iterator).capacity
            Return inner.capacity(result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of store_t.iterator).valuesize
            Return inner.valuesize(result)
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of store_t.iterator).keycount
            Return inner.keycount(result)
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue2(Of store_t.iterator).heartbeat
            Return inner.heartbeat()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue2(Of store_t.iterator).stop
            Return inner.stop()
        End Function
    End Class

    Private Shared Sub verify_state(ByVal kv As ikeyvt(Of _false),
                                    ByVal key() As Byte,
                                    ByVal expected_val() As Byte,
                                    ByVal expected_ts As Int64)
        Dim found As New ref(Of Boolean)()
        assertion.is_true(async_sync(kv.seek(key, found)))
        assertion.is_true(+found)

        Dim val As New ref(Of Byte())()
        Dim ts As New ref(Of Int64)()
        assertion.is_true(async_sync(kv.read(key, val, ts)))
        assertion.array_equal(+val, expected_val)
        assertion.equal(+ts, expected_ts)

        Dim kc As New ref(Of Int64)()
        assertion.is_true(async_sync(kv.keycount(kc)))
        assertion.equal(+kc, 1L)

        Dim keys As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync(kv.list(keys)))
        If assertion.is_not_null(+keys) Then
            assertion.equal((+keys).size(), uint32_1)
            assertion.array_equal((+keys)(0), key)
        End If
    End Sub

    <test>
    Private Shared Sub modify_restores_value_and_timestamp_on_rejection_and_failure()
        Dim data_ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2(10)))
        Dim ts_ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Dim kv As New ikeyvt2_ikeyvt_false(Of pair(Of store_t.iterator, store_t.iterator))(
            adapter.ikeyvalue2_ikeyvt2(data_ctrl, ts_ctrl))
        Dim key() As Byte = {1}
        Dim orig() As Byte = {1, 2, 3, 4}
        Dim r As New ref(Of Boolean)()

        assertion.is_true(async_sync(kv.modify(key, orig, 100L, r)))
        assertion.is_true(+r)

        ' Data store rejects oversized value: original value, timestamp, seek, keycount, and list preserved.
        assertion.is_true(async_sync(kv.modify(key, New Byte(10) {}, 200L, r)))
        assertion.is_false(+r)
        verify_state(kv, key, orig, 100L)

        ' Data store fails write_new: original value and timestamp preserved.
        data_ctrl.fail_next_write_new = True
        assertion.is_false(async_sync(kv.modify(key, New Byte() {9, 8}, 200L, r)))
        verify_state(kv, key, orig, 100L)

        ' Timestamp store rejects write_new: old timestamp restored so seek/keycount/list stay consistent.
        Dim updated1() As Byte = {5, 6}
        ts_ctrl.reject_next_write_new = True
        assertion.is_true(async_sync(kv.modify(key, updated1, 300L, r)))
        assertion.is_false(+r)
        verify_state(kv, key, updated1, 100L)

        ' Timestamp store fails write_new: old timestamp restored so seek/keycount/list stay consistent.
        Dim updated2() As Byte = {7, 8, 9}
        ts_ctrl.fail_next_write_new = True
        assertion.is_false(async_sync(kv.modify(key, updated2, 400L, r)))
        verify_state(kv, key, updated2, 100L)

        assertion.is_true(async_sync(kv.stop()))
    End Sub

    <test>
    Private Shared Sub read_preserves_outputs_when_timestamp_read_fails()
        Dim data_ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Dim ts_ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Dim raw_kv As New ikeyvt2_ikeyvt_false(Of pair(Of store_t.iterator, store_t.iterator))(
            adapter.ikeyvalue2_ikeyvt2(data_ctrl, ts_ctrl))
        Dim key() As Byte = str_bytes("k")
        Dim payload() As Byte = {1, 2, 3, 4}
        Dim r As New ref(Of Boolean)()
        assertion.is_true(async_sync(raw_kv.modify(key, payload, 1234L, r)))
        assertion.is_true(+r)

        Dim sentinel_val() As Byte = {99}
        Dim val As New ref(Of Byte())(sentinel_val)
        Dim ts As New ref(Of Int64)(777L)
        ts_ctrl.fail_read_existing = True
        assertion.is_false(async_sync(raw_kv.read(key, val, ts)))
        assertion.reference_equal(+val, sentinel_val)
        assertion.equal(+ts, 777L)
        ts_ctrl.fail_read_existing = False

        assertion.is_true(async_sync(raw_kv.read(key, val, ts)))
        assertion.array_equal(+val, payload)
        assertion.equal(+ts, 1234L)

        Dim adapted As istrkeyvt = adapt(adapter.ikeyvalue2_ikeyvt2(data_ctrl, ts_ctrl))
        val.set(sentinel_val)
        ts.set(777L)
        ts_ctrl.fail_read_existing = True
        assertion.is_false(async_sync(adapted.read("k", val, ts)))
        assertion.is_null(+val)
        assertion.equal(+ts, npos)
        ts_ctrl.fail_read_existing = False

        assertion.is_true(async_sync(adapted.read("k", val, ts)))
        assertion.array_equal(+val, payload)
        assertion.equal(+ts, 1234L)
        assertion.is_true(async_sync(adapted.stop()))
    End Sub

    <test>
    Private Shared Sub list_treats_null_and_empty_vectors_as_consistent()
        Dim data_ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Dim ts_ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        data_ctrl.override_list = True
        ts_ctrl.override_list = True
        Dim kv2 As ikeyvt2(Of pair(Of store_t.iterator, store_t.iterator)) =
            adapter.ikeyvalue2_ikeyvt2(data_ctrl, ts_ctrl)

        Dim keys As New ref(Of vector(Of Byte()))()
        data_ctrl.list_value = Nothing
        ts_ctrl.list_value = New vector(Of Byte())()
        assertion.is_true(async_sync(kv2.list(keys)))
        assertion.is_true((+keys).null_or_empty())

        data_ctrl.list_value = New vector(Of Byte())()
        ts_ctrl.list_value = Nothing
        assertion.is_true(async_sync(kv2.list(keys)))
        assertion.is_true((+keys).null_or_empty())

        data_ctrl.list_value = Nothing
        ts_ctrl.list_value = Nothing
        assertion.is_true(async_sync(kv2.list(keys)))
        assertion.is_true((+keys).null_or_empty())

        Dim one As New vector(Of Byte())()
        one.emplace_back(New Byte() {1})
        Dim two As New vector(Of Byte())()
        two.emplace_back(New Byte() {1})
        two.emplace_back(New Byte() {2})

        data_ctrl.list_value = one
        ts_ctrl.list_value = Nothing
        assertion.is_false(async_sync(kv2.list(keys)))

        data_ctrl.list_value = Nothing
        ts_ctrl.list_value = one
        assertion.is_false(async_sync(kv2.list(keys)))

        data_ctrl.list_value = one
        ts_ctrl.list_value = New vector(Of Byte())()
        assertion.is_false(async_sync(kv2.list(keys)))

        data_ctrl.list_value = one
        ts_ctrl.list_value = two
        assertion.is_false(async_sync(kv2.list(keys)))

        data_ctrl.list_value = one
        ts_ctrl.list_value = one
        assertion.is_true(async_sync(kv2.list(keys)))
        assertion.equal((+keys).size(), uint32_1)
        assertion.is_true(async_sync(kv2.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class
