
Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage
Imports store_t = osi.root.formation.unordered_map(Of osi.root.connector.array_ref(Of Byte), Byte())

Public Class ikeyvalue2_ikeyvalue_test
    Inherits istrkeyvt_case

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        Return adapt(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
    End Function
End Class

<test>
Public NotInheritable Class ikeyvalue2_ikeyvalue_modify_rollback_test
    Private NotInheritable Class controllable_kv2
        Implements ikeyvalue2(Of store_t.iterator)

        Private ReadOnly inner As ikeyvalue2(Of store_t.iterator)
        Public fail_next_write_new As Boolean
        Public reject_next_write_new As Boolean
        Public reject_next_delete_existing As Boolean

        Public Sub New(ByVal inner As ikeyvalue2(Of store_t.iterator))
            Me.inner = inner
        End Sub

        Public Function read_existing(ByVal r As store_t.iterator, ByVal value As ref(Of Byte())) As event_comb Implements ikeyvalue2(Of store_t.iterator).read_existing
            Return inner.read_existing(r, value)
        End Function

        Public Function append_existing(ByVal r As store_t.iterator, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).append_existing
            Return inner.append_existing(r, value, result)
        End Function

        Public Function delete_existing(ByVal r As store_t.iterator, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).delete_existing
            If reject_next_delete_existing Then
                reject_next_delete_existing = False
                Return sync_async(Sub()
                                      eva(result, False)
                                  End Sub)
            End If
            Return inner.delete_existing(r, result)
        End Function

        Public Function seek(ByVal key() As Byte, ByVal r As ref(Of store_t.iterator), ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).seek
            Return inner.seek(key, r, result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue2(Of store_t.iterator).list
            Return inner.list(result)
        End Function

        Public Function write_new(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of store_t.iterator).write_new
            If reject_next_write_new Then
                reject_next_write_new = False
                Return sync_async(Sub()
                                      eva(result, False)
                                  End Sub)
            End If
            If fail_next_write_new Then
                fail_next_write_new = False
                Return event_comb.failed()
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

    <test>
    Private Shared Sub modify_restores_old_value_on_rejection_and_failure()
        Dim bounded As ikeyvalue = adapter.ikeyvalue2_ikeyvalue(adapter.isynckeyvalue2_ikeyvalue2(New memory2(10)))
        Dim key() As Byte = {1}
        Dim orig() As Byte = {1, 2, 3, 4}
        Dim r As New ref(Of Boolean)()
        Dim read_val As New ref(Of Byte())()
        Dim vs As New ref(Of Int64)()

        assertion.is_true(async_sync(bounded.modify(key, orig, r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync(bounded.modify(key, New Byte(10) {}, r)))
        assertion.is_false(+r)
        assertion.is_true(async_sync(bounded.read(key, read_val)))
        assertion.array_equal(+read_val, orig)
        assertion.is_true(async_sync(bounded.valuesize(vs)))
        assertion.equal(+vs, 4L)
        assertion.is_true(async_sync(bounded.stop()))

        Dim ctrl As New controllable_kv2(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Dim kv As ikeyvalue = adapter.ikeyvalue2_ikeyvalue(ctrl)
        assertion.is_true(async_sync(kv.modify(key, orig, r)))
        assertion.is_true(+r)
        ctrl.fail_next_write_new = True
        r.set(False)
        assertion.is_false(async_sync(kv.modify(key, New Byte() {9, 8}, r)))
        assertion.is_false(+r)
        assertion.is_true(async_sync(kv.read(key, read_val)))
        assertion.array_equal(+read_val, orig)
        assertion.is_true(async_sync(kv.valuesize(vs)))
        assertion.equal(+vs, 4L)

        ctrl.reject_next_delete_existing = True
        r.set(True)
        assertion.is_false(async_sync(kv.modify(key, New Byte() {9, 8}, r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync(kv.read(key, read_val)))
        assertion.array_equal(+read_val, orig)

        ctrl.reject_next_write_new = True
        ctrl.fail_next_write_new = True
        r.set(True)
        assertion.is_false(async_sync(kv.modify(key, New Byte() {9, 8}, r)))
        assertion.is_true(+r)

        assertion.is_true(async_sync(kv.modify(key, orig, r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync(kv.modify(key, New Byte() {5, 6}, Nothing)))
        assertion.is_true(async_sync(kv.read(key, read_val)))
        assertion.array_equal(+read_val, New Byte() {5, 6})
        ctrl.reject_next_write_new = True
        assertion.is_true(async_sync(kv.modify(key, New Byte() {7, 8}, Nothing)))
        assertion.is_true(async_sync(kv.read(key, read_val)))
        assertion.array_equal(+read_val, New Byte() {5, 6})
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private NotInheritable Class delayed_mutating_kv2
        Implements ikeyvalue2(Of Int32)

        Public key_exists As Boolean = True
        Public fail_op As Boolean = False
        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event

        Private Function run_op(ByVal mutate As Action) As event_comb
            Dim s As signal_event = started
            Dim a As signal_event = allow
            Dim d As signal_event = done
            Dim should_fail As Boolean = fail_op
            Return New event_comb(Function() As Boolean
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
        End Function

        Public Function read_existing(ByVal r As Int32, ByVal value As ref(Of Byte())) As event_comb Implements ikeyvalue2(Of Int32).read_existing
            Return run_op(Sub() eva(value, New Byte() {3, 4}))
        End Function

        Public Function append_existing(ByVal r As Int32, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).append_existing
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function delete_existing(ByVal r As Int32, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).delete_existing
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function seek(ByVal key() As Byte, ByVal r As ref(Of Int32), ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).seek
            Dim ex As Boolean = key_exists
            Return sync_async(Sub()
                                  eva(r, 1)
                                  eva(result, ex)
                              End Sub)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue2(Of Int32).list
            Return event_comb.succeeded()
        End Function

        Public Function write_new(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).write_new
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function sizeof_existing(ByVal r As Int32, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).sizeof_existing
            Return run_op(Sub() eva(result, 42L))
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).full
            Return event_comb.succeeded()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).empty
            Return event_comb.succeeded()
        End Function

        Public Function retire() As event_comb Implements ikeyvalue2(Of Int32).retire
            Return event_comb.succeeded()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).capacity
            Return event_comb.succeeded()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).valuesize
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).keycount
            Return event_comb.succeeded()
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue2(Of Int32).heartbeat
            Return event_comb.succeeded()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue2(Of Int32).stop
            Return event_comb.succeeded()
        End Function
    End Class

    Private Shared Sub verify_staged(ByVal backend As delayed_mutating_kv2,
                                     ByVal key_exists As Boolean,
                                     ByVal invoke As Func(Of event_comb),
                                     ByVal reset_sentinel As Action,
                                     ByVal assert_sentinel As Action,
                                     ByVal assert_committed As Action)
        backend.key_exists = key_exists
        backend.started = Nothing
        backend.allow = Nothing
        backend.done = Nothing
        backend.fail_op = True
        reset_sentinel()
        assertion.is_false(async_sync(invoke()))
        assert_sentinel()

        backend.fail_op = False
        Dim s As New signal_event()
        Dim a As New signal_event()
        Dim d As New signal_event()
        backend.started = s
        backend.allow = a
        backend.done = d
        reset_sentinel()
        Dim ec As event_comb = invoke()
        Try
            assert_begin(ec)
            assertion.is_true(s.wait(5000))
            ec.cancel()
            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
            assertion.is_false(ec.end_result())
        Finally
            a.mark()
            assertion.is_true(d.wait(5000))
            sleep(20)
        End Try
        assert_sentinel()

        backend.started = Nothing
        backend.allow = Nothing
        backend.done = Nothing
        reset_sentinel()
        assertion.is_true(async_sync(invoke()))
        assert_committed()
    End Sub

    <test>
    Private Shared Sub key_ops_stage_output_refs_on_failure_and_cancel()
        Dim backend As New delayed_mutating_kv2()
        Dim kv As ikeyvalue = adapter.ikeyvalue2_ikeyvalue(backend)
        Dim k() As Byte = {1}
        Dim br As New ref(Of Boolean)()
        Dim sentinel_bytes() As Byte = {9}
        Dim vr As New ref(Of Byte())()
        Dim sr As New ref(Of Int64)()

        verify_staged(backend, True, Function() kv.append(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, False, Function() kv.append(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, True, Function() kv.delete(k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, True, Function() kv.modify(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, False, Function() kv.modify(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, True, Function() kv.read(k, vr),
                      Sub() vr.set(sentinel_bytes),
                      Sub() assertion.reference_equal(+vr, sentinel_bytes),
                      Sub() assertion.array_equal(+vr, New Byte() {3, 4}))
        verify_staged(backend, True, Function() kv.sizeof(k, sr),
                      Sub() sr.set(-77L), Sub() assertion.equal(+sr, -77L), Sub() assertion.equal(+sr, 42L))
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class
