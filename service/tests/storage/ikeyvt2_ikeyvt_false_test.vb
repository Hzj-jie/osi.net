
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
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

    Private NotInheritable Class delayed_mutating_ikeyvt2
        Implements ikeyvt2(Of Int32)

        Public key_exists As Boolean = True
        Public fail_op As Boolean = False
        Public fail_write_new_with_mutation As Boolean = False
        Public reject_write_new_once As Boolean = False
        Public restore_called As Boolean = False
        Public wrap_nested As Boolean = False
        Public gate_target As Int32 = 0
        Public read_existing_calls As Int32 = 0
        Public read_ts_calls As Int32 = 0
        Public sizeof_calls As Int32 = 0
        Public inner_ec As event_comb
        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event

        Private Function make_gated(ByVal mutate As Action, ByVal should_fail As Boolean) As event_comb
            Dim s As signal_event = started
            Dim a As signal_event = allow
            Dim d As signal_event = done
            Dim nested As Boolean = wrap_nested
            Dim inner As New event_comb(Function() As Boolean
                                            If Not s Is Nothing Then
                                                s.mark()
                                            End If
                                            If Not a Is Nothing Then
                                                Return waitfor(a) AndAlso goto_next()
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
                                            If should_fail Then
                                                Return False
                                            End If
                                            Return goto_end()
                                        End Function)
            inner_ec = inner
            If Not nested Then
                Return inner
            End If
            Return New event_comb(Function() As Boolean
                                      Return waitfor(inner) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return inner.end_result() AndAlso goto_end()
                                  End Function)
        End Function

        Private Function run_op(ByVal mutate As Action) As event_comb
            If gate_target <> 0 Then
                Return sync_async(Sub()
                                      If Not mutate Is Nothing Then
                                          mutate()
                                      End If
                                  End Sub)
            End If
            Return make_gated(mutate, fail_op)
        End Function

        Public Function append_existing(ByVal key As Int32, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).append_existing
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of Int32).capacity
            Return event_comb.succeeded()
        End Function

        Public Function delete_existing(ByVal key As Int32, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).delete_existing
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function delete_existing_timestamp(ByVal key As Int32, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).delete_existing_timestamp
            Return sync_async(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).empty
            Return event_comb.succeeded()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).full
            Return event_comb.succeeded()
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvt2(Of Int32).heartbeat
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of Int32).keycount
            Return event_comb.succeeded()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt2(Of Int32).list
            Return event_comb.succeeded()
        End Function

        Public Function read_existing(ByVal key As Int32, ByVal result As ref(Of Byte())) As event_comb Implements ikeyvt2(Of Int32).read_existing
            System.Threading.Interlocked.Increment(read_existing_calls)
            Return run_op(Sub() eva(result, New Byte() {3, 4}))
        End Function

        Public Function read_existing_timestamp(ByVal key As Int32, ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt2(Of Int32).read_existing_timestamp
            System.Threading.Interlocked.Increment(read_ts_calls)
            If gate_target = 2 Then
                Return make_gated(Sub() eva(ts, 555L), False)
            End If
            Return sync_async(Sub() eva(ts, 555L))
        End Function

        Public Function retire() As event_comb Implements ikeyvt2(Of Int32).retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal r As ref(Of Int32), ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).seek
            Dim ex As Boolean = key_exists
            If gate_target = 1 Then
                Return make_gated(Sub()
                                      eva(r, 1)
                                      eva(result, ex)
                                  End Sub,
                                  False)
            End If
            Return sync_async(Sub()
                                  eva(r, 1)
                                  eva(result, ex)
                              End Sub)
        End Function

        Public Function sizeof_existing(ByVal key As Int32, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of Int32).sizeof_existing
            System.Threading.Interlocked.Increment(sizeof_calls)
            Return run_op(Sub() eva(result, 64L))
        End Function

        Public Function [stop]() As event_comb Implements ikeyvt2(Of Int32).stop
            Return event_comb.succeeded()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of Int32).valuesize
            Return event_comb.succeeded()
        End Function

        Public Function write_new(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).write_new
            If fail_write_new_with_mutation Then
                fail_write_new_with_mutation = False
                Return sync_async(Function() As Boolean
                                      eva(result, True)
                                      Return False
                                  End Function)
            End If
            If reject_write_new_once Then
                reject_write_new_once = False
                Return sync_async(Sub() eva(result, False))
            End If
            If memcmp(value, New Byte() {3, 4}) = 0 Then
                restore_called = True
            End If
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function write_new_timestamp(ByVal key() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of Int32).write_new_timestamp
            Return sync_async(Sub() eva(result, True))
        End Function
    End Class

    Private Shared Sub verify_staged(ByVal key_exists As Boolean,
                                     ByVal expect_cancellable As Boolean,
                                     ByVal invoke As Func(Of ikeyvt2_ikeyvt_false(Of Int32), event_comb),
                                     ByVal reset_sentinel As Action,
                                     ByVal assert_sentinel As Action,
                                     ByVal assert_committed As Action)
        Dim fail_backend As New delayed_mutating_ikeyvt2() With {
            .key_exists = key_exists,
            .fail_op = True
        }
        reset_sentinel()
        assertion.is_false(async_sync(invoke(New ikeyvt2_ikeyvt_false(Of Int32)(fail_backend))))
        assert_sentinel()

        For Each use_timeout As Boolean In {False, True}
            Dim modes() As Boolean = If(expect_cancellable, New Boolean() {False, True}, New Boolean() {False})
            For Each nested As Boolean In modes
                Dim s As New signal_event()
                Dim a As New signal_event()
                Dim d As New signal_event()
                Dim iter_backend As New delayed_mutating_ikeyvt2() With {
                    .key_exists = key_exists,
                    .wrap_nested = nested,
                    .started = s,
                    .allow = a,
                    .done = d
                }
                reset_sentinel()
                Dim ec As event_comb = invoke(New ikeyvt2_ikeyvt_false(Of Int32)(iter_backend))
                Dim gated_ec As event_comb = Nothing
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(5000))
                    gated_ec = iter_backend.inner_ec
                    assertion.is_not_null(gated_ec)
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                    assertion.is_false(ec.end_result())
                    If expect_cancellable AndAlso Not nested Then
                        assertion.is_true(sleep_wait_until(Function() gated_ec.end(), 1, 5000))
                        assertion.is_false(gated_ec.end_result())
                        assertion.is_false(d.wait(50))
                        assertion.equal(osi.root.lock.atomic.read(iter_backend.read_ts_calls), 0)
                    ElseIf Not expect_cancellable Then
                        assertion.is_false(gated_ec.end())
                    End If
                Finally
                    iter_backend.started = Nothing
                    iter_backend.allow = Nothing
                    iter_backend.done = Nothing
                    a.mark()
                    If Not expect_cancellable OrElse nested Then
                        assertion.is_true(d.wait(5000))
                        If assertion.is_not_null(gated_ec) Then
                            assertion.is_true(sleep_wait_until(Function() gated_ec.end(), 1, 5000))
                            assertion.is_true(gated_ec.end_result())
                        End If
                        sleep(20)
                    End If
                End Try
                assert_sentinel()
            Next
        Next

        Dim ok_backend As New delayed_mutating_ikeyvt2() With {.key_exists = key_exists}
        reset_sentinel()
        assertion.is_true(async_sync(invoke(New ikeyvt2_ikeyvt_false(Of Int32)(ok_backend))))
        assert_committed()
    End Sub

    <test>
    Private Shared Sub key_ops_and_delete_then_write_stage_output_refs_on_failure_and_cancel()
        Dim k() As Byte = {1}
        Dim br As New ref(Of Boolean)()
        Dim sentinel_bytes() As Byte = {9}
        Dim vr As New ref(Of Byte())()
        Dim tr As New ref(Of Int64)()
        Dim sr As New ref(Of Int64)()

        verify_staged(True, False, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.append(k, k, 10L, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(False, False, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.append(k, k, 10L, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(True, False, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.delete(k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(True, False, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.modify(k, k, 10L, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(False, False, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.modify(k, k, 10L, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(True, True, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.read(k, vr, tr),
                      Sub()
                          vr.set(sentinel_bytes)
                          tr.set(-12L)
                      End Sub,
                      Sub()
                          assertion.reference_equal(+vr, sentinel_bytes)
                          assertion.equal(+tr, -12L)
                      End Sub,
                      Sub()
                          assertion.array_equal(+vr, New Byte() {3, 4})
                          assertion.equal(+tr, 555L)
                      End Sub)
        verify_staged(True, True, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.sizeof(k, sr),
                      Sub() sr.set(-88L), Sub() assertion.equal(+sr, -88L), Sub() assertion.equal(+sr, 64L))
        verify_staged(False, False, Function(ByVal kv As ikeyvt2_ikeyvt_false(Of Int32)) kv.unique_write(k, k, 10L, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))

        ' Verify cancel/timeout forwarding in read step 0 (seek), read step 2 (read_existing_timestamp),
        ' and sizeof step 0 (seek).
        For Each use_timeout As Boolean In {False, True}
            For Each nested As Boolean In {False, True}
                For Each mode As Int32 In {0, 1, 2}
                    Dim s As New signal_event()
                    Dim a As New signal_event()
                    Dim d As New signal_event()
                    Dim iter_backend As New delayed_mutating_ikeyvt2() With {
                        .key_exists = True,
                        .gate_target = If(mode = 1, 2, 1),
                        .wrap_nested = nested,
                        .started = s,
                        .allow = a,
                        .done = d
                    }
                    Dim iter_kv As New ikeyvt2_ikeyvt_false(Of Int32)(iter_backend)
                    vr.set(sentinel_bytes)
                    tr.set(-12L)
                    sr.set(-88L)
                    Dim ec As event_comb = If(mode = 2, iter_kv.sizeof(k, sr), iter_kv.read(k, vr, tr))
                    Dim gated_ec As event_comb = Nothing
                    Try
                        assert_begin(ec)
                        assertion.is_true(s.wait(5000))
                        gated_ec = iter_backend.inner_ec
                        assertion.is_not_null(gated_ec)
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                        assertion.is_false(ec.end_result())
                        If Not nested Then
                            assertion.is_true(sleep_wait_until(Function() gated_ec.end(), 1, 5000))
                            assertion.is_false(gated_ec.end_result())
                            assertion.is_false(d.wait(50))
                        End If
                    Finally
                        iter_backend.started = Nothing
                        iter_backend.allow = Nothing
                        iter_backend.done = Nothing
                        a.mark()
                        If nested Then
                            assertion.is_true(d.wait(5000))
                            If assertion.is_not_null(gated_ec) Then
                                assertion.is_true(sleep_wait_until(Function() gated_ec.end(), 1, 5000))
                                assertion.is_true(gated_ec.end_result())
                            End If
                            sleep(20)
                        End If
                    End Try
                    If mode = 0 Then
                        assertion.equal(osi.root.lock.atomic.read(iter_backend.read_existing_calls), 0)
                        assertion.equal(osi.root.lock.atomic.read(iter_backend.read_ts_calls), 0)
                        assertion.reference_equal(+vr, sentinel_bytes)
                        assertion.equal(+tr, -12L)
                    ElseIf mode = 1 Then
                        assertion.equal(osi.root.lock.atomic.read(iter_backend.read_existing_calls), 1)
                        assertion.equal(osi.root.lock.atomic.read(iter_backend.read_ts_calls), 1)
                        assertion.reference_equal(+vr, sentinel_bytes)
                        assertion.equal(+tr, -12L)
                    Else
                        assertion.equal(osi.root.lock.atomic.read(iter_backend.sizeof_calls), 0)
                        assertion.equal(+sr, -88L)
                    End If
                Next
            Next
        Next

        Dim backend As New delayed_mutating_ikeyvt2() With {
            .key_exists = True,
            .fail_write_new_with_mutation = True
        }
        Dim kv_restore As New ikeyvt2_ikeyvt_false(Of Int32)(backend)
        br.set(False)
        assertion.is_false(async_sync(kv_restore.modify(k, New Byte() {7, 8}, 10L, br)))
        assertion.is_false(+br)
        assertion.is_true(backend.restore_called)

        backend.restore_called = False
        backend.reject_write_new_once = True
        br.set(True)
        assertion.is_true(async_sync(kv_restore.modify(k, New Byte() {7, 8}, 10L, br)))
        assertion.is_false(+br)
        assertion.is_true(backend.restore_called)
        assertion.is_true(async_sync(kv_restore.stop()))
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
