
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
        Public wrap_nested As Boolean = False
        Public gate_seek As Boolean = False
        Public op_calls As Int32 = 0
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
            System.Threading.Interlocked.Increment(op_calls)
            If gate_seek Then
                Return sync_async(Sub()
                                      If Not mutate Is Nothing Then
                                          mutate()
                                      End If
                                  End Sub)
            End If
            Return make_gated(mutate, fail_op)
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
            If gate_seek Then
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
                                     ByVal expect_cancellable As Boolean,
                                     ByVal invoke As Func(Of event_comb),
                                     ByVal reset_sentinel As Action,
                                     ByVal assert_sentinel As Action,
                                     ByVal assert_committed As Action)
        backend.key_exists = key_exists
        backend.gate_seek = False
        backend.wrap_nested = False
        backend.started = Nothing
        backend.allow = Nothing
        backend.done = Nothing
        backend.fail_op = True
        reset_sentinel()
        assertion.is_false(async_sync(invoke()))
        assert_sentinel()

        backend.fail_op = False
        For Each use_timeout As Boolean In {False, True}
            Dim modes() As Boolean = If(expect_cancellable, New Boolean() {False, True}, New Boolean() {False})
            For Each nested As Boolean In modes
                Dim s As New signal_event()
                Dim a As New signal_event()
                Dim d As New signal_event()
                backend.wrap_nested = nested
                backend.inner_ec = Nothing
                backend.started = s
                backend.allow = a
                backend.done = d
                reset_sentinel()
                Dim ec As event_comb = invoke()
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(5000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                    assertion.is_false(ec.end_result())
                    If expect_cancellable AndAlso Not nested Then
                        assertion.is_true(sleep_wait_until(Function() backend.inner_ec.end(), 1, 5000))
                        assertion.is_false(backend.inner_ec.end_result())
                        assertion.is_false(d.wait(50))
                    ElseIf Not expect_cancellable Then
                        assertion.is_false(backend.inner_ec.end())
                    End If
                Finally
                    a.mark()
                    If Not expect_cancellable OrElse nested Then
                        assertion.is_true(d.wait(5000))
                        assertion.is_true(sleep_wait_until(Function() backend.inner_ec.end(), 1, 5000))
                        assertion.is_true(backend.inner_ec.end_result())
                        sleep(20)
                    End If
                End Try
                assert_sentinel()
            Next
        Next

        backend.wrap_nested = False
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

        verify_staged(backend, True, False, Function() kv.append(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, False, False, Function() kv.append(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, True, False, Function() kv.delete(k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, True, False, Function() kv.modify(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, False, False, Function() kv.modify(k, k, br),
                      Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_staged(backend, True, True, Function() kv.read(k, vr),
                      Sub() vr.set(sentinel_bytes),
                      Sub() assertion.reference_equal(+vr, sentinel_bytes),
                      Sub() assertion.array_equal(+vr, New Byte() {3, 4}))
        verify_staged(backend, True, True, Function() kv.sizeof(k, sr),
                      Sub() sr.set(-77L), Sub() assertion.equal(+sr, -77L), Sub() assertion.equal(+sr, 42L))

        ' read and sizeof also forward cancel/timeout during seek (step 0) without invoking step 1.
        backend.gate_seek = True
        backend.key_exists = True
        backend.fail_op = False
        For Each use_timeout As Boolean In {False, True}
            For Each nested As Boolean In {False, True}
                For Each is_read As Boolean In {True, False}
                    Dim s As New signal_event()
                    Dim a As New signal_event()
                    Dim d As New signal_event()
                    backend.wrap_nested = nested
                    backend.inner_ec = Nothing
                    backend.op_calls = 0
                    backend.started = s
                    backend.allow = a
                    backend.done = d
                    vr.set(sentinel_bytes)
                    sr.set(-77L)
                    Dim ec As event_comb = If(is_read, kv.read(k, vr), kv.sizeof(k, sr))
                    Try
                        assert_begin(ec)
                        assertion.is_true(s.wait(5000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                        assertion.is_false(ec.end_result())
                        If Not nested Then
                            assertion.is_true(sleep_wait_until(Function() backend.inner_ec.end(), 1, 5000))
                            assertion.is_false(backend.inner_ec.end_result())
                            assertion.is_false(d.wait(50))
                            assertion.equal(osi.root.lock.atomic.read(backend.op_calls), 0)
                        End If
                    Finally
                        a.mark()
                        If nested Then
                            assertion.is_true(d.wait(5000))
                            sleep(20)
                        End If
                    End Try
                    assertion.equal(osi.root.lock.atomic.read(backend.op_calls), 0)
                    If is_read Then
                        assertion.reference_equal(+vr, sentinel_bytes)
                    Else
                        assertion.equal(+sr, -77L)
                    End If
                Next
            Next
        Next

        assertion.is_true(async_sync(kv.stop()))
        sleep_wait_until(Function() queue_runner.size() <= 1UI, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
