
Imports osi.root.connector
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

    Private Sub New()
    End Sub
End Class
