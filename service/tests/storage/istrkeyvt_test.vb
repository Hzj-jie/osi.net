
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

Public Class istrkeyvt_test
    Inherits istrkeyvt_case

    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        Return adapt(New memory())
    End Function
End Class

Public Class istrkeyvt_perf_test
    Inherits istrkeyvt_test

    Public Sub New()
        MyBase.New(New default_istrkeyvt_perf_case())
    End Sub
End Class

<test>
Public NotInheritable Class memory_test
    <test>
    Private Shared Sub null_and_empty_values_store_non_null_empty_array()
        Dim m As New memory()
        Dim r As Boolean = False
        Dim sz As Int64 = 0
        Dim data() As Byte = Nothing
        Dim kc As Int64 = 0

        assertion.is_true(m.modify({1}, Nothing, r))
        assertion.is_true(r)
        assertion.is_true(m.seek({1}, r))
        assertion.is_true(r)
        assertion.is_true(m.sizeof({1}, sz))
        assertion.equal(sz, 0L)
        assertion.is_true(m.read({1}, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.append({1}, Nothing, r))
        assertion.is_true(r)
        assertion.is_true(m.read({1}, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.append({2}, Nothing, r))
        assertion.is_true(r)
        assertion.is_true(m.seek({2}, r))
        assertion.is_true(r)
        assertion.is_true(m.sizeof({2}, sz))
        assertion.equal(sz, 0L)
        assertion.is_true(m.read({2}, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.modify({3}, New Byte() {}, r))
        assertion.is_true(r)
        assertion.is_true(m.read({3}, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.append({4}, New Byte() {}, r))
        assertion.is_true(r)
        assertion.is_true(m.read({4}, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.keycount(kc))
        assertion.equal(kc, 4L)
        assertion.is_true(m.read({99}, data))
        assertion.is_null(data)
    End Sub

    <test>
    Private Shared Sub bounded_storage_and_full_transitions()
        Dim m As New memory(10)
        Dim cap As Int64 = 0
        Dim vs As Int64 = 0
        Dim is_full As Boolean = False
        Dim r As Boolean = False
        Dim data() As Byte = Nothing

        assertion.is_true(m.capacity(cap))
        assertion.equal(cap, 10L)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.append({1}, {1, 2, 3, 4, 5, 6}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.append({1}, {7, 8, 9, 10, 11}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(m.read({1}, data))
        assertion.array_equal(data, New Byte() {1, 2, 3, 4, 5, 6})

        assertion.is_true(m.append({1}, {7, 8, 9, 10}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 10L)
        assertion.is_true(m.full(is_full))
        assertion.is_true(is_full)

        assertion.is_true(m.modify({2}, {1}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 10L)

        assertion.is_true(m.modify({1}, {1, 2, 3}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 3L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.modify({1}, {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 3L)
        assertion.is_true(m.read({1}, data))
        assertion.array_equal(data, New Byte() {1, 2, 3})

        assertion.is_true(m.delete({1}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        Dim unbounded As New memory()
        assertion.is_true(unbounded.append({1}, {1, 2, 3, 4}, r))
        assertion.is_true(r)
        assertion.is_true(unbounded.modify({2}, {1, 2}, r))
        assertion.is_true(r)
        assertion.is_true(unbounded.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(unbounded.full(is_full))
        assertion.is_false(is_full)
    End Sub

    <test>
    Private Shared Sub key_value_and_list_do_not_alias_buffers()
        Dim m As New memory()
        Dim k1() As Byte = {1, 2, 3}
        Dim v1() As Byte = {10, 20, 30}
        Dim r As Boolean = False
        assertion.is_true(m.append(k1, v1, r))
        assertion.is_true(r)
        k1(0) = 99
        v1(0) = 88

        Dim data() As Byte = Nothing
        assertion.is_true(m.read({1, 2, 3}, data))
        assertion.array_equal(data, New Byte() {10, 20, 30})

        Dim k2() As Byte = {4, 5, 6}
        Dim v2() As Byte = {40, 50, 60}
        assertion.is_true(m.modify(k2, v2, r))
        assertion.is_true(r)
        k2(0) = 77
        v2(0) = 66

        assertion.is_true(m.read({4, 5, 6}, data))
        assertion.array_equal(data, New Byte() {40, 50, 60})

        Dim keys As vector(Of Byte()) = Nothing
        assertion.is_true(m.list(keys))
        assertion.equal(keys.size(), CUInt(2))
        keys(0)(0) = 123
        keys(1)(0) = 124

        assertion.is_true(m.seek({1, 2, 3}, r))
        assertion.is_true(r)
        assertion.is_true(m.seek({4, 5, 6}, r))
        assertion.is_true(r)
    End Sub

    Private NotInheritable Class value_read_override_kv
        Implements isynckeyvalue

        Private ReadOnly inner As New memory()
        Public hide_value As Boolean
        Public fail_value_read As Boolean
        Public corrupt_ts_read As Boolean
        Public fail_ts_modify As Boolean
        Public fail_value_delete As Boolean
        Public fail_value_seek As Boolean
        Public fail_heartbeat As Boolean

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByRef result As Boolean) As Boolean Implements isynckeyvalue.append
            Return inner.append(key, value, result)
        End Function

        Public Function capacity(ByRef result As Int64) As Boolean Implements isynckeyvalue.capacity
            Return inner.capacity(result)
        End Function

        Public Function delete(ByVal key() As Byte, ByRef result As Boolean) As Boolean Implements isynckeyvalue.delete
            If fail_value_delete AndAlso Not isemptyarray(key) AndAlso key(0) = str_bytes("v")(0) Then
                Return False
            End If
            Return inner.delete(key, result)
        End Function

        Public Function empty(ByRef result As Boolean) As Boolean Implements isynckeyvalue.empty
            Return inner.empty(result)
        End Function

        Public Function full(ByRef result As Boolean) As Boolean Implements isynckeyvalue.full
            Return inner.full(result)
        End Function

        Public Function heartbeat() As Boolean Implements isynckeyvalue.heartbeat
            If fail_heartbeat Then
                Return False
            End If
            Return inner.heartbeat()
        End Function

        Public Function keycount(ByRef result As Int64) As Boolean Implements isynckeyvalue.keycount
            Return inner.keycount(result)
        End Function

        Public Function list(ByRef result As vector(Of Byte())) As Boolean Implements isynckeyvalue.list
            Return inner.list(result)
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByRef result As Boolean) As Boolean Implements isynckeyvalue.modify
            If fail_ts_modify AndAlso Not isemptyarray(key) AndAlso key(0) = str_bytes("t")(0) Then
                Return False
            End If
            Return inner.modify(key, value, result)
        End Function

        Public Function read(ByVal key() As Byte, ByRef value() As Byte) As Boolean Implements isynckeyvalue.read
            If Not isemptyarray(key) Then
                If corrupt_ts_read AndAlso key(0) = str_bytes("t")(0) Then
                    value = {1, 2, 3}
                    Return True
                End If
                If key(0) = str_bytes("v")(0) Then
                    If fail_value_read Then
                        Return False
                    End If
                    If hide_value Then
                        value = Nothing
                        Return True
                    End If
                End If
            End If
            Return inner.read(key, value)
        End Function

        Public Function retire() As Boolean Implements isynckeyvalue.retire
            Return inner.retire()
        End Function

        Public Function seek(ByVal key() As Byte, ByRef result As Boolean) As Boolean Implements isynckeyvalue.seek
            If fail_value_seek AndAlso Not isemptyarray(key) AndAlso key(0) = str_bytes("v")(0) Then
                Return False
            End If
            Return inner.seek(key, result)
        End Function

        Public Function sizeof(ByVal key() As Byte, ByRef result As Int64) As Boolean Implements isynckeyvalue.sizeof
            Return inner.sizeof(key, result)
        End Function

        Public Function [stop]() As Boolean Implements isynckeyvalue.stop
            Return inner.stop()
        End Function

        Public Function valuesize(ByRef result As Int64) As Boolean Implements isynckeyvalue.valuesize
            Return inner.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub ikeyvalue_read_keeps_ts_npos_on_miss_or_value_error()
        Dim backing As New value_read_override_kv()
        Dim kv As istrkeyvt = adapt(backing)

        Dim val As New ref(Of Byte())()
        Dim ts As New ref(Of Int64)(999L)
        assertion.is_true(async_sync(kv.read("missing", val, ts)))
        assertion.is_null(+val)
        assertion.equal(+ts, npos)

        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync(kv.modify("k", {1, 2, 3}, 12345L, ok)))
        assertion.is_true(+ok)

        backing.hide_value = True
        ts.set(999L)
        assertion.is_true(async_sync(kv.read("k", val, ts)))
        assertion.is_null(+val)
        assertion.equal(+ts, npos)

        backing.hide_value = False
        backing.fail_value_read = True
        ts.set(npos)
        assertion.is_false(async_sync(kv.read("k", val, ts)))
        assertion.is_null(+val)
        assertion.equal(+ts, npos)

        backing.fail_value_read = False
        backing.corrupt_ts_read = True
        ts.set(npos)
        assertion.is_false(async_sync(kv.read("k", val, ts)))
        assertion.is_null(+val)
        assertion.equal(+ts, npos)

        backing.corrupt_ts_read = False
        ts.set(npos)
        assertion.is_true(async_sync(kv.read("k", val, ts)))
        assertion.array_equal(+val, New Byte() {1, 2, 3})
        assertion.equal(+ts, 12345L)
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    <test>
    Private Shared Sub ikeyvalue_ikeyvt_false_preserves_result_ref_on_second_step_failure()
        Dim backing As New value_read_override_kv()
        Dim kv As istrkeyvt = adapt(backing)
        Dim res As New ref(Of Boolean)()

        backing.fail_ts_modify = True
        res.set(False)
        assertion.is_false(async_sync(kv.modify("m", {1, 2}, 100L, res)))
        assertion.is_false(+res)

        res.set(False)
        assertion.is_false(async_sync(kv.append("a", {3, 4}, 100L, res)))
        assertion.is_false(+res)

        res.set(False)
        assertion.is_false(async_sync(kv.unique_write("u", {5, 6}, 100L, res)))
        assertion.is_false(+res)
        backing.fail_ts_modify = False

        assertion.is_true(async_sync(kv.modify("k", {7, 8}, 200L, res)))
        assertion.is_true(+res)

        backing.fail_value_seek = True
        res.set(False)
        assertion.is_false(async_sync(kv.seek("k", res)))
        assertion.is_false(+res)
        backing.fail_value_seek = False

        backing.fail_value_delete = True
        backing.fail_heartbeat = True
        res.set(False)
        assertion.is_false(async_sync(kv.delete("k", res)))
        assertion.is_false(+res)
        backing.fail_heartbeat = False
        backing.fail_value_delete = False

        assertion.is_true(async_sync(kv.stop()))
    End Sub

    <test>
    Private Shared Sub ikeyvt_false_rolls_back_orphaned_value_when_timestamp_exceeds_capacity()
        Dim assert_empty As Action(Of istrkeyvt, String) =
            Sub(ByVal target As istrkeyvt, ByVal key As String)
                Dim b As New ref(Of Boolean)()
                Dim n As New ref(Of Int64)()
                Dim keys As New ref(Of vector(Of String))()
                assertion.is_true(async_sync(target.empty(b)))
                assertion.is_true(+b)
                assertion.is_true(async_sync(target.valuesize(n)))
                assertion.equal(+n, 0L)
                assertion.is_true(async_sync(target.sizeof(key, n)))
                assertion.equal(+n, CLng(npos))
                assertion.is_true(async_sync(target.seek(key, b)))
                assertion.is_false(+b)
                assertion.is_true(async_sync(target.list(keys)))
                assertions.of(+keys).empty()
            End Sub

        Dim kv As istrkeyvt = adapt(New memory(12))
        Dim five() As Byte = {1, 2, 3, 4, 5}
        Dim res As New ref(Of Boolean)()

        assertion.is_true(async_sync(kv.modify("k", five, 100L, res)))
        assertion.is_false(+res)
        assert_empty(kv, "k")

        assertion.is_true(async_sync(kv.append("k", five, 100L, res)))
        assertion.is_false(+res)
        assert_empty(kv, "k")

        assertion.is_true(async_sync(kv.unique_write("k", five, 100L, res)))
        assertion.is_false(+res)
        assert_empty(kv, "k")

        Dim four1() As Byte = {1, 2, 3, 4}
        Dim four2() As Byte = {5, 6, 7, 8}
        assertion.is_true(async_sync(kv.modify("k", four1, 100L, res)))
        assertion.is_true(+res)
        assertion.is_true(async_sync(kv.modify("k", four2, 200L, res)))
        assertion.is_true(+res)

        Dim out_val As New ref(Of Byte())()
        Dim out_ts As New ref(Of Int64)()
        assertion.is_true(async_sync(kv.read("k", out_val, out_ts)))
        assertion.array_equal(+out_val, four2)
        assertion.equal(+out_ts, 200L)
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class ikeyvt_true_istrkeyvt_test
    Private NotInheritable Class list_mock_ikeyvt
        Implements ikeyvt(Of _true)

        Public leave_empty As Boolean
        Public list_result As vector(Of Byte())

        Public Function append(ByVal key() As Byte,
                               ByVal value() As Byte,
                               ByVal ts As Int64,
                               ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).append
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).capacity
            Return event_comb.failed()
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb _
                              Implements ikeyvt(Of _true).delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvt(Of _true).heartbeat
            Return event_comb.failed()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _true).list
            If leave_empty Then
                Return event_comb.succeeded()
            End If
            Return sync_async(Sub()
                                  result.set(list_result)
                              End Sub)
        End Function

        Public Function modify(ByVal key() As Byte,
                               ByVal value() As Byte,
                               ByVal ts As Int64,
                               ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).modify
            Return event_comb.failed()
        End Function

        Public Function read(ByVal key() As Byte,
                             ByVal result As ref(Of Byte()),
                             ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).read
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements ikeyvt(Of _true).retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb _
                            Implements ikeyvt(Of _true).seek
            Return event_comb.failed()
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb _
                              Implements ikeyvt(Of _true).sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvt(Of _true).stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key() As Byte,
                                     ByVal value() As Byte,
                                     ByVal ts As Int64,
                                     ByVal result As ref(Of Boolean)) As event_comb _
                                    Implements ikeyvt(Of _true).unique_write
            Return event_comb.failed()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub list_handles_empty_ref_and_empty_vector()
        Dim mock As New list_mock_ikeyvt()
        Dim kv As istrkeyvt = adapt(DirectCast(mock, ikeyvt(Of _true)))
        Dim res As New ref(Of vector(Of String))()

        mock.leave_empty = True
        assertion.is_true(async_sync(kv.list(res)))
        assertion.is_not_null(+res)
        assertion.is_true((+res).empty())

        mock.leave_empty = False
        mock.list_result = New vector(Of Byte())()
        res.clear()
        assertion.is_true(async_sync(kv.list(res)))
        assertion.is_not_null(+res)
        assertion.is_true((+res).empty())

        mock.list_result = vector.emplace_of(str_bytes("alpha"), str_bytes("beta"))
        res.clear()
        assertion.is_true(async_sync(kv.list(res)))
        assertion.is_not_null(+res)
        assertion.equal((+res).size(), uint32_2)
        assertion.equal((+res)(uint32_0), "alpha")
        assertion.equal((+res)(uint32_1), "beta")
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class istrkeyvt_extension_test
    Private NotInheritable Class failing_istrkeyvt
        Implements istrkeyvt

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return event_comb.failed()
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return event_comb.failed()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return event_comb.failed()
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return event_comb.failed()
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return event_comb.failed()
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return event_comb.failed()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub list_unique_push_back_handles_new_duplicate_and_failure()
        Dim kv As istrkeyvt = adapt(New memory())
        Dim r As New ref(Of Boolean)()

        assertion.is_true(async_sync(kv.unique_push_back("k", "alpha", r)))
        assertion.is_true(+r)

        ' Pushing a duplicate must succeed with result=False and not append a second copy.
        r.set(True)
        assertion.is_true(async_sync(kv.unique_push_back("k", "alpha", r)))
        assertion.is_false(+r)

        assertion.is_true(async_sync(kv.unique_push_back("k", "beta", r)))
        assertion.is_true(+r)

        Dim raw As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync(kv.read("k", raw)))
        assertion.is_not_null(+raw)
        assertion.equal((+raw).size(), uint32_2)
        assertion.array_equal((+raw)(uint32_0), str_bytes("alpha"))
        assertion.array_equal((+raw)(uint32_1), str_bytes("beta"))

        ' Failing underlying istrkeyvt must fail unique_push_back.
        Dim failing As istrkeyvt = New failing_istrkeyvt()
        assertion.is_false(async_sync(failing.unique_push_back("k", "alpha", r)))
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    <test>
    Private Shared Sub list_read_strings_handles_missing_key_and_empty_elements()
        Dim kv As istrkeyvt = adapt(New memory())
        Dim vs As New ref(Of vector(Of String))()
        Dim ts As New ref(Of Int64)()

        assertion.is_true(async_sync(kv.read("missing", vs)))
        assertion.is_null(+vs)

        vs.set(vector.emplace_of("stale"))
        assertion.is_true(async_sync(kv.read("missing", vs, ts)))
        assertion.is_null(+vs)

        Dim r As New ref(Of Boolean)()
        assertion.is_true(async_sync(kv.push_back("k", "", r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync(kv.push_back("k", "alpha", r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync(kv.push_back("k", "", r)))
        assertion.is_true(+r)

        assertion.is_true(async_sync(kv.read("k", vs)))
        assertion.is_not_null(+vs)
        assertion.array_equal(+(+vs), {"", "alpha", ""})
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    <test>
    Private Shared Sub synchronize_lock_and_locked_handle_timeout_failure_and_null_delegate()
        Dim failing As istrkeyvt = New failing_istrkeyvt()
        Dim r As New ref(Of Boolean)(True)
        assertion.is_false(async_sync(failing.lock("k", r, 0)))
        assertion.is_false(+r)

        Dim ran As Boolean = False
        r.set(True)
        assertion.is_false(async_sync(failing.locked("k",
                                                     Function() As event_comb
                                                         ran = True
                                                         Return event_comb.succeeded()
                                                     End Function,
                                                     r,
                                                     0)))
        assertion.is_false(ran)
        assertion.is_false(+r)

        Dim kv As istrkeyvt = adapt(New memory())
        ' Acquire lock, then verify a second caller timing out sees result=False despite stale True.
        r.set(False)
        assertion.is_true(async_sync(kv.lock("k", r, 0)))
        assertion.is_true(+r)

        Dim r2 As New ref(Of Boolean)(True)
        assertion.is_true(async_sync(kv.lock("k", r2, 0)))
        assertion.is_false(+r2)
        assertion.is_true(async_sync(kv.release("k")))

        ' When d() returns Nothing, locked must fail and still release the distributed lock.
        r.set(False)
        assertion.is_false(async_sync(kv.locked("k",
                                                Function() As event_comb
                                                    Return Nothing
                                                End Function,
                                                r,
                                                0)))
        assertion.is_true(+r)
        r2.set(False)
        assertion.is_true(async_sync(kv.lock("k", r2, 0)))
        assertion.is_true(+r2)
        assertion.is_true(async_sync(kv.release("k")))

        ' When d() returns an already-ended event_comb, locked must fail and still release the distributed lock.
        Dim ended As New event_comb(Function() As Boolean
                                        Return goto_end()
                                    End Function)
        assertion.is_true(async_sync(ended))
        r.set(False)
        assertion.is_false(async_sync(kv.locked("k",
                                                Function() As event_comb
                                                    Return ended
                                                End Function,
                                                r,
                                                0)))
        assertion.is_true(+r)
        r2.set(False)
        assertion.is_true(async_sync(kv.lock("k", r2, 0)))
        assertion.is_true(+r2)
        assertion.is_true(async_sync(kv.release("k")))

        ' Normal success and inner failure also release the lock.
        r.set(False)
        assertion.is_false(async_sync(kv.locked("k", Function() event_comb.failed(), r, 0)))
        assertion.is_true(+r)
        r.set(False)
        assertion.is_true(async_sync(kv.locked("k", Function() event_comb.succeeded(), r, 0)))
        assertion.is_true(+r)
        r2.set(False)
        assertion.is_true(async_sync(kv.lock("k", r2, 0)))
        assertion.is_true(+r2)
        assertion.is_true(async_sync(kv.release("k")))

        ' Short wait_ms budgets must not sleep the full 1000 ms retry interval.
        r.set(False)
        assertion.is_true(async_sync(kv.lock("k", r, 0)))
        assertion.is_true(+r)
        r2.set(True)
        Using assertion.timelimited_operation(0, 700)
            assertion.is_true(async_sync(kv.lock("k", r2, 100)))
        End Using
        assertion.is_false(+r2)
        assertion.is_true(async_sync(kv.release("k")))

        r.set(True)
        Using assertion.timelimited_operation(0, 700)
            assertion.is_false(async_sync(failing.lock("k", r, 100)))
        End Using
        assertion.is_false(+r)
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private NotInheritable Class null_returning_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly inner As istrkeyvt = adapt(New memory())
        Public return_null_on_heartbeat As Boolean
        Public return_null_on_seek As Boolean
        Public return_null_on_stop As Boolean
        Public ReadOnly captured_read_ts As New vector(Of ref(Of Int64))()

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return inner.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return inner.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return inner.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return inner.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return inner.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            If return_null_on_heartbeat Then
                Return Nothing
            End If
            Return inner.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return inner.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return inner.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return inner.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            captured_read_ts.emplace_back(ts)
            Return inner.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return inner.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            If return_null_on_seek Then
                Return Nothing
            End If
            Return inner.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return inner.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            If return_null_on_stop Then
                Return Nothing
            End If
            Return inner.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return inner.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return inner.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub stopable_istrkeyvt_does_not_leak_working_or_stopping_on_null_event_comb()
        Dim mock1 As New null_returning_istrkeyvt()
        mock1.return_null_on_heartbeat = True
        Dim w1 As New stopable_istrkeyvt(mock1)
        assertion.is_false(async_sync(w1.heartbeat()))
        assertion.is_true(async_sync(w1.stop(), seconds_to_milliseconds(5)))
        assertion.is_true(w1.stopped())

        Dim mock2 As New null_returning_istrkeyvt()
        mock2.return_null_on_stop = True
        Dim w2 As New stopable_istrkeyvt(mock2)
        assertion.is_false(async_sync(w2.stop()))
        assertion.is_false(w2.stopped())
        assertion.is_true(async_sync(w2.heartbeat()))
        mock2.return_null_on_stop = False
        assertion.is_true(async_sync(w2.stop(), seconds_to_milliseconds(5)))
        assertion.is_true(w2.stopped())
    End Sub

    <test>
    Private Shared Sub key_locked_istrkeyvt_releases_lock_on_null_event_comb()
        Dim mock As New null_returning_istrkeyvt()
        mock.return_null_on_seek = True
        Dim w As New key_locked_istrkeyvt(mock)
        Dim r As New ref(Of Boolean)()
        assertion.is_false(async_sync(w.seek("k", r)))

        mock.return_null_on_seek = False
        assertion.is_true(async_sync(w.seek("k", r), seconds_to_milliseconds(5)))
        assertion.is_false(+r)
        assertion.is_true(async_sync(w.stop()))
    End Sub

    Private NotInheritable Class mock_auto_heartbeat_ikeyvt_false
        Implements ikeyvt(Of _false)

        Public cap_value As Int64
        Public full_value As Boolean
        Public succeed_on_attempt As Int32
        Public write_calls As Int32
        Public heartbeat_calls As Int32

        Public Sub reset(ByVal cap As Int64, ByVal is_full As Boolean, ByVal succeed_at As Int32)
            cap_value = cap
            full_value = is_full
            succeed_on_attempt = succeed_at
            write_calls = 0
            heartbeat_calls = 0
        End Sub

        Private Function handle_write(ByVal result As ref(Of Boolean)) As event_comb
            write_calls += 1
            If succeed_on_attempt > 0 AndAlso write_calls >= succeed_on_attempt Then
                Return sync_async(Sub()
                                      result.set(True)
                                  End Sub)
            End If
            Return event_comb.failed()
        End Function

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).append
            Return handle_write(result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).capacity
            Return sync_async(Sub()
                                  result.set(cap_value)
                              End Sub)
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).full
            Return sync_async(Sub()
                                  result.set(full_value)
                              End Sub)
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvt(Of _false).heartbeat
            heartbeat_calls += 1
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _false).list
            Return event_comb.failed()
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).modify
            Return handle_write(result)
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).read
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements ikeyvt(Of _false).retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).seek
            Return event_comb.failed()
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvt(Of _false).stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).unique_write
            Return handle_write(result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub auto_heartbeat_not_full_retry_fails_when_full_and_retries_when_not_full()
        Dim mock As New mock_auto_heartbeat_ikeyvt_false()
        Dim wrapped As ikeyvt(Of _false) = adapter.auto_heartbeat(mock)
        Dim ops() As Func(Of ikeyvt(Of _false), ref(Of Boolean), event_comb) = {
            Function(w As ikeyvt(Of _false), r As ref(Of Boolean)) As event_comb
                Return w.append({1}, {2}, 1L, r)
            End Function,
            Function(w As ikeyvt(Of _false), r As ref(Of Boolean)) As event_comb
                Return w.modify({1}, {2}, 1L, r)
            End Function,
            Function(w As ikeyvt(Of _false), r As ref(Of Boolean)) As event_comb
                Return w.unique_write({1}, {2}, 1L, r)
            End Function
        }
        For Each op As Func(Of ikeyvt(Of _false), ref(Of Boolean), event_comb) In ops
            Dim r As New ref(Of Boolean)()

            mock.reset(0, False, 0)
            assertion.is_false(async_sync(op(wrapped, r)))
            assertion.equal(mock.write_calls, 1)
            assertion.equal(mock.heartbeat_calls, 0)

            mock.reset(100, True, 0)
            assertion.is_false(async_sync(op(wrapped, r)))
            assertion.equal(mock.write_calls, 1)
            assertion.equal(mock.heartbeat_calls, 0)

            mock.reset(100, False, 2)
            r.clear()
            assertion.is_true(async_sync(op(wrapped, r)))
            assertion.is_true(+r)
            assertion.equal(mock.write_calls, 2)
            assertion.equal(mock.heartbeat_calls, 1)

            mock.reset(100, False, 0)
            assertion.is_false(async_sync(op(wrapped, r)))
            assertion.equal(mock.write_calls, 2)
            assertion.equal(mock.heartbeat_calls, 1)
        Next
    End Sub

    <test>
    Private Shared Sub localfile_set_timestamp_handles_out_of_range_timestamps()
        Dim fp As String = IO.Path.Combine(IO.Path.GetTempPath(), strcat("osi_localfile_ts_", guid_str(), ".tmp"))
        IO.File.WriteAllBytes(fp, {1, 2, 3})
        Try
            Dim r As New ref(Of Boolean)(True)
            assertion.is_true(async_sync(_localfile.set_timestamp(fp, -1L, r)))
            assertion.is_false(+r)

            r.set(True)
            assertion.is_true(async_sync(_localfile.set_timestamp(fp, Int64.MaxValue, r)))
            assertion.is_false(+r)

            r.set(False)
            assertion.is_true(async_sync(_localfile.set_timestamp(fp, now_as_timestamp(), r)))
            assertion.is_true(+r)
        Finally
            If IO.File.Exists(fp) Then
                IO.File.Delete(fp)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub no_timestamp_read_passes_distinct_ts_ref_per_call()
        Dim mock As New null_returning_istrkeyvt()
        Dim kv As istrkeyvt = mock
        Dim r1 As New ref(Of Byte())()
        Dim r2 As New ref(Of Byte())()
        assertion.is_true(async_sync(kv.read("k1", r1)))
        assertion.is_true(async_sync(kv.read("k2", r2)))
        assertion.equal(mock.captured_read_ts.size(), uint32_2)
        assertion.is_not_null(mock.captured_read_ts(uint32_0))
        assertion.is_not_null(mock.captured_read_ts(uint32_1))
        assertion.is_false(Object.ReferenceEquals(mock.captured_read_ts(uint32_0), mock.captured_read_ts(uint32_1)))
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private NotInheritable Class failing_append_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly inner As istrkeyvt = adapt(New memory())

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return inner.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return inner.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return inner.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return inner.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return inner.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return inner.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return inner.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return inner.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return inner.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return inner.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return inner.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return inner.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return inner.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return inner.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return inner.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub unique_push_back_preserves_caller_ref_on_failure_and_allows_null_ref()
        Dim r As New ref(Of Boolean)(True)
        Dim null_kv As istrkeyvt = Nothing
        assertion.is_false(async_sync(null_kv.unique_push_back("k", {1, 2}, r)))
        assertion.is_true(+r)

        Dim failing As istrkeyvt = New failing_istrkeyvt()
        r.set(True)
        assertion.is_false(async_sync(failing.unique_push_back("k", {1, 2}, r)))
        assertion.is_true(+r)

        Dim fail_append As istrkeyvt = New failing_append_istrkeyvt()
        r.set(True)
        assertion.is_false(async_sync(fail_append.unique_push_back("k", {1, 2}, r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync(fail_append.stop()))

        Dim kv As istrkeyvt = adapt(New memory())
        assertion.is_true(async_sync(kv.unique_push_back("k", {1, 2}, Nothing)))
        Dim has As New ref(Of Boolean)()
        assertion.is_true(async_sync(kv.contains("k", {1, 2}, has)))
        assertion.is_true(+has)
        assertion.is_true(async_sync(kv.unique_push_back("k", {1, 2}, Nothing)))
        r.set(True)
        assertion.is_true(async_sync(kv.unique_push_back("k", {1, 2}, r)))
        assertion.is_false(+r)
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class key_locked_istrkeyvt_test
    Private NotInheritable Class controllable_istrkeyvt
        Implements istrkeyvt

        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event
        Public fail_op As Boolean
        Public ReadOnly active As New atomic_int()
        Public ReadOnly max_active As New atomic_int()
        Public ReadOnly calls As New atomic_int()

        Private Function run_op(ByVal mutate As Action) As event_comb
            Dim s As signal_event = started
            Dim a As signal_event = allow
            Dim d As signal_event = done
            Dim should_fail As Boolean = fail_op
            Return New event_comb(Function() As Boolean
                                      calls.increment()
                                      Dim cur As Int32 = active.increment()
                                      If cur > (+max_active) Then
                                          max_active.exchange(cur)
                                      End If
                                      If Not s Is Nothing Then
                                          s.mark()
                                      End If
                                      If Not a Is Nothing Then
                                          Return waitfor(a) AndAlso goto_next()
                                      End If
                                      Return goto_next()
                                  End Function,
                                  Function() As Boolean
                                      mutate()
                                      active.decrement()
                                      If Not d Is Nothing Then
                                          d.mark()
                                      End If
                                      If should_fail Then
                                          Return False
                                      End If
                                      Return goto_end()
                                  End Function)
        End Function

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return event_comb.succeeded()
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return event_comb.succeeded()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return event_comb.succeeded()
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return event_comb.succeeded()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return event_comb.succeeded()
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return run_op(Sub()
                              eva(result, New Byte() {7, 8})
                              eva(ts, 42L)
                          End Sub)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return run_op(Sub() eva(result, 99L))
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return event_comb.succeeded()
        End Function
    End Class

    Private Shared Sub verify_op(ByVal backend As controllable_istrkeyvt,
                                 ByVal invoke As Func(Of event_comb),
                                 ByVal reset_sentinel As Action,
                                 ByVal assert_sentinel As Action,
                                 ByVal assert_committed As Action)
        backend.started = Nothing
        backend.allow = Nothing
        backend.done = Nothing
        backend.fail_op = True
        reset_sentinel()
        assertion.is_false(async_sync(invoke()))
        assert_sentinel()

        backend.fail_op = False
        Dim s1 As New signal_event()
        Dim a1 As New signal_event()
        Dim d1 As New signal_event()
        backend.started = s1
        backend.allow = a1
        backend.done = d1
        backend.max_active.exchange(0)
        Dim calls_before As Int32 = +backend.calls

        reset_sentinel()
        Dim inflight_ec As event_comb = invoke()
        Dim queued_ec As event_comb = Nothing
        Dim follow_ec As event_comb = Nothing
        Try
            assert_begin(inflight_ec)
            assertion.is_true(s1.wait(5000))

            backend.started = Nothing
            backend.allow = Nothing
            backend.done = Nothing
            queued_ec = invoke()
            follow_ec = invoke()
            assert_begin(queued_ec)
            assertion.is_true(sleep_wait_until(Function() queued_ec.pending(), 1, 5000))
            assert_begin(follow_ec)
            assertion.is_true(sleep_wait_until(Function() follow_ec.pending(), 1, 5000))

            queued_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() queued_ec.end(), 1, 5000))
            assertion.is_false(queued_ec.end_result())

            inflight_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() inflight_ec.end(), 1, 5000))
            assertion.is_false(inflight_ec.end_result())
            sleep(30)
            assertion.is_false(follow_ec.end())
            assert_sentinel()
        Finally
            a1.mark()
            assertion.is_true(d1.wait(5000))
        End Try

        assertion.is_true(sleep_wait_until(Function() follow_ec.end(), 1, 5000))
        assertion.is_true(follow_ec.end_result())
        assertion.equal(+backend.max_active, 1)
        assertion.equal((+backend.calls) - calls_before, 2)
        assert_committed()

        Dim s2 As New signal_event()
        Dim a2 As New signal_event()
        Dim d2 As New signal_event()
        backend.started = s2
        backend.allow = a2
        backend.done = d2
        reset_sentinel()
        Dim cancel_only_ec As event_comb = invoke()
        Try
            assert_begin(cancel_only_ec)
            assertion.is_true(s2.wait(5000))
            cancel_only_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() cancel_only_ec.end(), 1, 5000))
            assertion.is_false(cancel_only_ec.end_result())
        Finally
            a2.mark()
            assertion.is_true(d2.wait(5000))
            sleep(20)
        End Try
        assert_sentinel()
    End Sub

    <test>
    Private Shared Sub key_locked_cancelling_queued_and_inflight_preserves_exclusion_and_refs()
        Dim backend As New controllable_istrkeyvt()
        Dim kv As New key_locked_istrkeyvt(backend)
        Dim br As New ref(Of Boolean)()
        Dim sentinel_bytes() As Byte = {5}
        Dim vr As New ref(Of Byte())()
        Dim tr As New ref(Of Int64)()
        Dim sr As New ref(Of Int64)()

        verify_op(backend,
                  Function() kv.append("k", New Byte() {1}, 10L, br),
                  Sub() br.set(False),
                  Sub() assertion.is_false(+br),
                  Sub() assertion.is_true(+br))
        verify_op(backend,
                  Function() kv.delete("k", br),
                  Sub() br.set(False),
                  Sub() assertion.is_false(+br),
                  Sub() assertion.is_true(+br))
        verify_op(backend,
                  Function() kv.modify("k", New Byte() {1}, 10L, br),
                  Sub() br.set(False),
                  Sub() assertion.is_false(+br),
                  Sub() assertion.is_true(+br))
        verify_op(backend,
                  Function() kv.read("k", vr, tr),
                  Sub()
                      vr.set(sentinel_bytes)
                      tr.set(-123L)
                  End Sub,
                  Sub()
                      assertion.reference_equal(+vr, sentinel_bytes)
                      assertion.equal(+tr, -123L)
                  End Sub,
                  Sub()
                      assertion.array_equal(+vr, New Byte() {7, 8})
                      assertion.equal(+tr, 42L)
                  End Sub)
        verify_op(backend,
                  Function() kv.seek("k", br),
                  Sub() br.set(False),
                  Sub() assertion.is_false(+br),
                  Sub() assertion.is_true(+br))
        verify_op(backend,
                  Function() kv.sizeof("k", sr),
                  Sub() sr.set(-77L),
                  Sub() assertion.equal(+sr, -77L),
                  Sub() assertion.equal(+sr, 99L))
        verify_op(backend,
                  Function() kv.unique_write("k", New Byte() {1}, 10L, br),
                  Sub() br.set(False),
                  Sub() assertion.is_false(+br),
                  Sub() assertion.is_true(+br))
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class stopable_istrkeyvt_test
    Private NotInheritable Class controllable_istrkeyvt
        Implements istrkeyvt

        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event
        Public fail_op As Boolean
        Public throw_op As Boolean
        Public return_null_op As Boolean
        Public stop_started As signal_event
        Public allow_stop As signal_event
        Public stop_done As signal_event
        Public fail_stop As Boolean
        Public ReadOnly stop_calls As New atomic_int()

        Private Function run_op(ByVal mutate As Action) As event_comb
            If throw_op Then
                Throw New InvalidOperationException("injected_stopable_op_error")
            End If
            If return_null_op Then
                Return Nothing
            End If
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

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return run_op(Sub() eva(result, 101L))
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return run_op(Nothing)
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return run_op(Sub() eva(result, 202L))
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return run_op(Sub() eva(result, vector.of("a")))
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return run_op(Sub()
                              eva(result, New Byte() {3, 4})
                              eva(ts, 303L)
                          End Sub)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return run_op(Nothing)
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return run_op(Sub() eva(result, 404L))
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            stop_calls.increment()
            Dim s As signal_event = stop_started
            Dim a As signal_event = allow_stop
            Dim d As signal_event = stop_done
            Dim should_fail As Boolean = fail_stop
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
                                      If Not d Is Nothing Then
                                          d.mark()
                                      End If
                                      If should_fail Then
                                          Return False
                                      End If
                                      Return goto_end()
                                  End Function)
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return run_op(Sub() eva(result, 505L))
        End Function
    End Class

    Private Shared Sub verify_op(ByVal backend As controllable_istrkeyvt,
                                 ByVal invoke As Func(Of event_comb),
                                 ByVal reset_sentinel As Action,
                                 ByVal assert_sentinel As Action,
                                 ByVal assert_committed As Action)
        backend.started = Nothing
        backend.allow = Nothing
        backend.done = Nothing
        backend.throw_op = False
        backend.return_null_op = False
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
    Private Shared Sub stopable_cancelling_ops_and_throwing_impl_never_deadlock_stop_and_stage_refs()
        Dim backend As New controllable_istrkeyvt()
        Dim kv As New stopable_istrkeyvt(backend)
        Dim br As New ref(Of Boolean)()
        Dim ir As New ref(Of Int64)()
        Dim sentinel_vec As vector(Of String) = vector.of("keep")
        Dim lr As New ref(Of vector(Of String))()
        Dim sentinel_bytes() As Byte = {9}
        Dim vr As New ref(Of Byte())()
        Dim tr As New ref(Of Int64)()

        verify_op(backend, Function() kv.append("k", New Byte() {1}, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.capacity(ir),
                  Sub() ir.set(-11L), Sub() assertion.equal(+ir, -11L), Sub() assertion.equal(+ir, 101L))
        verify_op(backend, Function() kv.delete("k", br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.empty(br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.full(br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.keycount(ir),
                  Sub() ir.set(-22L), Sub() assertion.equal(+ir, -22L), Sub() assertion.equal(+ir, 202L))
        verify_op(backend, Function() kv.list(lr),
                  Sub() lr.set(sentinel_vec),
                  Sub() assertion.reference_equal(+lr, sentinel_vec),
                  Sub() assertion.equal((+lr).size(), uint32_1))
        verify_op(backend, Function() kv.modify("k", New Byte() {1}, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.read("k", vr, tr),
                  Sub()
                      vr.set(sentinel_bytes)
                      tr.set(-33L)
                  End Sub,
                  Sub()
                      assertion.reference_equal(+vr, sentinel_bytes)
                      assertion.equal(+tr, -33L)
                  End Sub,
                  Sub()
                      assertion.array_equal(+vr, New Byte() {3, 4})
                      assertion.equal(+tr, 303L)
                  End Sub)
        verify_op(backend, Function() kv.seek("k", br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.sizeof("k", ir),
                  Sub() ir.set(-44L), Sub() assertion.equal(+ir, -44L), Sub() assertion.equal(+ir, 404L))
        verify_op(backend, Function() kv.unique_write("k", New Byte() {1}, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.valuesize(ir),
                  Sub() ir.set(-55L), Sub() assertion.equal(+ir, -55L), Sub() assertion.equal(+ir, 505L))

        backend.throw_op = True
        br.set(False)
        assertion.is_false(async_sync(kv.seek("k", br)))
        assertion.is_false(+br)
        backend.throw_op = False

        backend.return_null_op = True
        br.set(False)
        assertion.is_false(async_sync(kv.seek("k", br)))
        assertion.is_false(+br)
        backend.return_null_op = False

        Using assertion.timelimited_operation(0, 5000)
            assertion.is_true(async_sync(kv.stop()))
        End Using
        assertion.is_true(kv.stopped())
        assertion.is_false(async_sync(kv.seek("k", br)))
    End Sub

    <test>
    Private Shared Sub stopable_cancelling_stop_releases_stopping_flag()
        Dim backend As New controllable_istrkeyvt()
        Dim kv As New stopable_istrkeyvt(backend)

        Dim op_started As New signal_event()
        Dim allow_op As New signal_event()
        Dim op_done As New signal_event()
        backend.started = op_started
        backend.allow = allow_op
        backend.done = op_done

        Dim op_ec As event_comb = kv.heartbeat()
        Try
            assert_begin(op_ec)
            assertion.is_true(op_started.wait(5000))

            Dim stop_ec As event_comb = kv.stop()
            assert_begin(stop_ec)
            assertion.is_true(sleep_wait_until(Function() kv.stopped() AndAlso stop_ec.pending(), 1, 5000))
            stop_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() stop_ec.end(), 1, 5000))
            assertion.is_false(stop_ec.end_result())
            assertion.is_true(sleep_wait_until(Function() Not kv.stopped(), 1, 5000))
            assertion.equal(+backend.stop_calls, 0)
        Finally
            allow_op.mark()
            assertion.is_true(op_done.wait(5000))
            assertion.is_true(sleep_wait_until(Function() op_ec.end(), 1, 5000))
        End Try

        Dim stop_started As New signal_event()
        Dim allow_stop As New signal_event()
        Dim stop_done As New signal_event()
        backend.stop_started = stop_started
        backend.allow_stop = allow_stop
        backend.stop_done = stop_done
        backend.fail_stop = True

        Dim fail_stop_ec As event_comb = kv.stop()
        Try
            assert_begin(fail_stop_ec)
            assertion.is_true(stop_started.wait(5000))
            fail_stop_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() fail_stop_ec.end(), 1, 5000))
            assertion.is_false(fail_stop_ec.end_result())
        Finally
            allow_stop.mark()
            assertion.is_true(stop_done.wait(5000))
        End Try
        assertion.is_true(sleep_wait_until(Function() Not kv.stopped(), 1, 5000))

        backend.stop_started = Nothing
        backend.allow_stop = Nothing
        backend.stop_done = Nothing
        backend.fail_stop = False
        Using assertion.timelimited_operation(0, 5000)
            assertion.is_true(async_sync(kv.stop()))
        End Using
        assertion.is_true(kv.stopped())
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class ikeyvt_false_ikeyvt_true_test
    Private NotInheritable Class controllable_ikeyvt_false
        Implements ikeyvt(Of _false)

        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event
        Public fail_op As Boolean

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

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).append
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).capacity
            Return run_op(Sub() eva(result, 11L))
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).delete
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).empty
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).full
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvt(Of _false).heartbeat
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).keycount
            Return run_op(Sub() eva(result, 22L))
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _false).list
            Return run_op(Sub() eva(result, vector.of(Of Byte())(New Byte() {1})))
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).modify
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).read
            Return run_op(Sub()
                              eva(result, New Byte() {6, 7})
                              eva(ts, 33L)
                          End Sub)
        End Function

        Public Function retire() As event_comb Implements ikeyvt(Of _false).retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).seek
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).sizeof
            Return run_op(Sub() eva(result, 44L))
        End Function

        Public Function [stop]() As event_comb Implements ikeyvt(Of _false).stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).unique_write
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).valuesize
            Return run_op(Sub() eva(result, 55L))
        End Function
    End Class

    Private Shared Sub verify_op(ByVal backend As controllable_ikeyvt_false,
                                 ByVal invoke As Func(Of event_comb),
                                 ByVal reset_sentinel As Action,
                                 ByVal assert_sentinel As Action,
                                 ByVal assert_committed As Action)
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
        Using assertion.timelimited_operation(0, 5000)
            assertion.is_true(async_sync(invoke()))
        End Using
        assert_committed()
    End Sub

    <test>
    Private Shared Sub ikeyvt_false_ikeyvt_true_stages_refs_on_failure_and_cancel_without_deadlock()
        Dim backend As New controllable_ikeyvt_false()
        Dim wrapper_type As Type = GetType(adapter).Assembly.GetType("osi.service.storage.ikeyvt_false_ikeyvt_true", True)
        Dim kv As ikeyvt(Of _true) = DirectCast(Activator.CreateInstance(wrapper_type, New Object() {backend}),
                                                ikeyvt(Of _true))
        Dim k() As Byte = {1}
        Dim br As New ref(Of Boolean)()
        Dim ir As New ref(Of Int64)()
        Dim sentinel_vec As vector(Of Byte()) = vector.of(Of Byte())(New Byte() {9})
        Dim lr As New ref(Of vector(Of Byte()))()
        Dim sentinel_bytes() As Byte = {8}
        Dim vr As New ref(Of Byte())()
        Dim tr As New ref(Of Int64)()

        verify_op(backend, Function() kv.append(k, k, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.capacity(ir),
                  Sub() ir.set(-1L), Sub() assertion.equal(+ir, -1L), Sub() assertion.equal(+ir, 11L))
        verify_op(backend, Function() kv.delete(k, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.empty(br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.full(br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.keycount(ir),
                  Sub() ir.set(-2L), Sub() assertion.equal(+ir, -2L), Sub() assertion.equal(+ir, 22L))
        verify_op(backend, Function() kv.list(lr),
                  Sub() lr.set(sentinel_vec),
                  Sub() assertion.reference_equal(+lr, sentinel_vec),
                  Sub() assertion.equal((+lr).size(), uint32_1))
        verify_op(backend, Function() kv.modify(k, k, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.read(k, vr, tr),
                  Sub()
                      vr.set(sentinel_bytes)
                      tr.set(-3L)
                  End Sub,
                  Sub()
                      assertion.reference_equal(+vr, sentinel_bytes)
                      assertion.equal(+tr, -3L)
                  End Sub,
                  Sub()
                      assertion.array_equal(+vr, New Byte() {6, 7})
                      assertion.equal(+tr, 33L)
                  End Sub)
        verify_op(backend, Function() kv.seek(k, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.sizeof(k, ir),
                  Sub() ir.set(-4L), Sub() assertion.equal(+ir, -4L), Sub() assertion.equal(+ir, 44L))
        verify_op(backend, Function() kv.unique_write(k, k, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.valuesize(ir),
                  Sub() ir.set(-5L), Sub() assertion.equal(+ir, -5L), Sub() assertion.equal(+ir, 55L))
        assertion.is_true(async_sync(kv.stop()))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class auto_heartbeat_ikeyvt_false_test
    Private NotInheritable Class controllable_ikeyvt_false
        Implements ikeyvt(Of _false)

        Public reported_capacity As Int64 = npos
        Public reported_full As Boolean = False
        Public fail_remaining As Int32 = 0
        Public mutate_on_fail As Boolean = False
        Public skip_write_on_success As Boolean = False
        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public block_capacity_started As signal_event
        Public block_capacity_allow As signal_event
        Public ReadOnly capacity_inner_ec As New ref(Of event_comb)()
        Public block_full_started As signal_event
        Public block_full_allow As signal_event
        Public ReadOnly full_inner_ec As New ref(Of event_comb)()
        Public block_heartbeat_started As signal_event
        Public block_heartbeat_allow As signal_event
        Public ReadOnly heartbeat_inner_ec As New ref(Of event_comb)()
        Public ReadOnly capacity_calls As New atomic_int()
        Public ReadOnly full_calls As New atomic_int()
        Public ReadOnly heartbeat_calls As New atomic_int()
        Public ReadOnly op_calls As New atomic_int()
        Public fail_capacity_mode As Boolean = False
        Public fail_full_mode As Boolean = False

        Private Function make_gated_ec(ByVal s As signal_event,
                                       ByVal a As signal_event,
                                       ByVal tracker As ref(Of event_comb),
                                       ByVal on_done As Action) As event_comb
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not s Is Nothing Then
                                               s.mark()
                                           End If
                                           Return waitfor(a) AndAlso goto_next()
                                       End Function,
                                       Function() As Boolean
                                           If Not on_done Is Nothing Then
                                               on_done()
                                           End If
                                           Return goto_end()
                                       End Function)
            tracker.set(leaf)
            Return leaf
        End Function

        Private Function run_op(ByVal mutate As Action) As event_comb
            op_calls.increment()
            Dim should_fail As Boolean = False
            If fail_remaining > 0 Then
                fail_remaining -= 1
                should_fail = True
            End If
            Dim s As signal_event = started
            Dim a As signal_event = allow
            Dim d As signal_event = done
            Dim mut_fail As Boolean = mutate_on_fail
            Dim skip_ok As Boolean = skip_write_on_success
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not s Is Nothing Then
                                               s.mark()
                                           End If
                                           If Not a Is Nothing Then
                                               Return waitfor(a) AndAlso goto_next()
                                           End If
                                           Return goto_next()
                                       End Function,
                                       Function() As Boolean
                                           If should_fail Then
                                               If mut_fail AndAlso Not mutate Is Nothing Then
                                                   mutate()
                                               End If
                                           ElseIf Not skip_ok AndAlso Not mutate Is Nothing Then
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

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).append
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).capacity
            If fail_capacity_mode Then
                Return run_op(Sub() eva(result, 777L))
            End If
            capacity_calls.increment()
            Dim cap As Int64 = reported_capacity
            If Not block_capacity_allow Is Nothing Then
                Return make_gated_ec(block_capacity_started, block_capacity_allow, capacity_inner_ec,
                                     Sub() eva(result, cap))
            End If
            Return sync_async(Sub() eva(result, cap))
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).delete
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).empty
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).full
            If fail_full_mode Then
                Return run_op(Sub() eva(result, True))
            End If
            full_calls.increment()
            Dim f As Boolean = reported_full
            If Not block_full_allow Is Nothing Then
                Return make_gated_ec(block_full_started, block_full_allow, full_inner_ec,
                                     Sub() eva(result, f))
            End If
            Return sync_async(Sub() eva(result, f))
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvt(Of _false).heartbeat
            heartbeat_calls.increment()
            If Not block_heartbeat_allow Is Nothing Then
                Return make_gated_ec(block_heartbeat_started, block_heartbeat_allow, heartbeat_inner_ec, Nothing)
            End If
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).keycount
            Return run_op(Sub() eva(result, 22L))
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _false).list
            Return run_op(Sub() eva(result, vector.of(Of Byte())(New Byte() {1})))
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).modify
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).read
            Return run_op(Sub()
                              eva(result, New Byte() {4, 5})
                              eva(ts, 88L)
                          End Sub)
        End Function

        Public Function retire() As event_comb Implements ikeyvt(Of _false).retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).seek
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).sizeof
            Return run_op(Sub() eva(result, 99L))
        End Function

        Public Function [stop]() As event_comb Implements ikeyvt(Of _false).stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).unique_write
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).valuesize
            Return run_op(Sub() eva(result, 66L))
        End Function
    End Class

    <test>
    Private Shared Sub not_full_retry_treats_npos_capacity_as_unlimited_and_retries_after_heartbeat()
        Dim backend As New controllable_ikeyvt_false()
        Dim kv As ikeyvt(Of _false) = adapter.auto_heartbeat(backend)
        Dim k() As Byte = {1}
        Dim r As New ref(Of Boolean)()

        backend.reported_capacity = npos
        backend.reported_full = False
        For Each invoke As Func(Of event_comb) In {
            Function() kv.append(k, k, 1L, r),
            Function() kv.modify(k, k, 1L, r),
            Function() kv.unique_write(k, k, 1L, r)
        }
            backend.heartbeat_calls.exchange(0)
            backend.op_calls.exchange(0)
            backend.fail_remaining = 1
            r.set(False)
            assertion.is_true(async_sync(invoke()))
            assertion.is_true(+r)
            assertion.equal(+backend.heartbeat_calls, 1)
            assertion.equal(+backend.op_calls, 2)
        Next

        backend.reported_capacity = 0
        backend.heartbeat_calls.exchange(0)
        backend.op_calls.exchange(0)
        backend.fail_remaining = 2
        backend.mutate_on_fail = True
        r.set(False)
        assertion.is_false(async_sync(kv.append(k, k, 1L, r)))
        assertion.is_false(+r)
        assertion.equal(+backend.heartbeat_calls, 0)
        assertion.equal(+backend.op_calls, 1)
    End Sub

    Private Shared Sub verify_op(ByVal backend As controllable_ikeyvt_false,
                                 ByVal invoke As Func(Of event_comb),
                                 ByVal reset_sentinel As Action,
                                 ByVal assert_sentinel As Action,
                                 ByVal assert_default_after_retry As Action,
                                 ByVal assert_committed As Action)
        backend.started = Nothing
        backend.allow = Nothing
        backend.done = Nothing
        backend.skip_write_on_success = False
        backend.mutate_on_fail = True
        backend.fail_remaining = 2
        reset_sentinel()
        assertion.is_false(async_sync(invoke()))
        assert_sentinel()

        backend.fail_remaining = 1
        backend.mutate_on_fail = True
        backend.skip_write_on_success = True
        reset_sentinel()
        assertion.is_true(async_sync(invoke()))
        assert_default_after_retry()

        backend.fail_remaining = 0
        backend.mutate_on_fail = False
        backend.skip_write_on_success = False
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                Dim s As New signal_event()
                Dim a As New signal_event()
                Dim d As New signal_event()
                backend.started = s
                backend.allow = a
                backend.done = d
                backend.wrap_nested = nested
                backend.inner_ec.clear()
                Dim hb_before As Int32 = +backend.heartbeat_calls
                Dim ops_before As Int32 = +backend.op_calls
                reset_sentinel()
                Dim ec As event_comb = invoke()
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(5000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+backend.inner_ec).pending(), 1, 2000))
                    End If
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                    If Not nested Then
                        If assertion.is_true(sleep_wait_until(Function() (+backend.inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+backend.inner_ec).end_result())
                        End If
                        assertion.equal(+backend.heartbeat_calls, hb_before)
                        assertion.equal(+backend.op_calls, ops_before + 1)
                    End If
                Finally
                    a.mark()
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
        backend.allow = Nothing
        backend.done = Nothing
        backend.wrap_nested = False
        reset_sentinel()
        assertion.is_true(async_sync(invoke()))
        assert_committed()
    End Sub

    <test>
    Private Shared Sub retry_and_not_full_retry_stage_fresh_refs_on_failure_retry_and_cancel()
        Dim backend As New controllable_ikeyvt_false()
        backend.reported_capacity = npos
        Dim kv As ikeyvt(Of _false) = adapter.auto_heartbeat(backend)
        Dim k() As Byte = {1}
        Dim br As New ref(Of Boolean)()
        Dim ir As New ref(Of Int64)()
        Dim sentinel_vec As vector(Of Byte()) = vector.of(Of Byte())(New Byte() {9})
        Dim lr As New ref(Of vector(Of Byte()))()
        Dim sentinel_bytes() As Byte = {8}
        Dim vr As New ref(Of Byte())()
        Dim tr As New ref(Of Int64)()

        verify_op(backend, Function() kv.append(k, k, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        backend.fail_capacity_mode = True
        verify_op(backend, Function() kv.capacity(ir),
                  Sub() ir.set(-1L), Sub() assertion.equal(+ir, -1L),
                  Sub() assertion.equal(+ir, 0L), Sub() assertion.equal(+ir, 777L))
        backend.fail_capacity_mode = False
        verify_op(backend, Function() kv.delete(k, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.empty(br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        backend.fail_full_mode = True
        verify_op(backend, Function() kv.full(br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        backend.fail_full_mode = False
        verify_op(backend, Function() kv.keycount(ir),
                  Sub() ir.set(-2L), Sub() assertion.equal(+ir, -2L),
                  Sub() assertion.equal(+ir, 0L), Sub() assertion.equal(+ir, 22L))
        verify_op(backend, Function() kv.list(lr),
                  Sub() lr.set(sentinel_vec), Sub() assertion.reference_equal(+lr, sentinel_vec),
                  Sub() assertion.is_null(+lr), Sub() assertion.equal((+lr).size(), uint32_1))
        verify_op(backend, Function() kv.modify(k, k, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.read(k, vr, tr),
                  Sub()
                      vr.set(sentinel_bytes)
                      tr.set(-3L)
                  End Sub,
                  Sub()
                      assertion.reference_equal(+vr, sentinel_bytes)
                      assertion.equal(+tr, -3L)
                  End Sub,
                  Sub()
                      assertion.is_null(+vr)
                      assertion.equal(+tr, 0L)
                  End Sub,
                  Sub()
                      assertion.array_equal(+vr, New Byte() {4, 5})
                      assertion.equal(+tr, 88L)
                  End Sub)
        verify_op(backend, Function() kv.seek(k, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.sizeof(k, ir),
                  Sub() ir.set(-4L), Sub() assertion.equal(+ir, -4L),
                  Sub() assertion.equal(+ir, 0L), Sub() assertion.equal(+ir, 99L))
        verify_op(backend, Function() kv.unique_write(k, k, 1L, br),
                  Sub() br.set(False), Sub() assertion.is_false(+br),
                  Sub() assertion.is_false(+br), Sub() assertion.is_true(+br))
        verify_op(backend, Function() kv.valuesize(ir),
                  Sub() ir.set(-5L), Sub() assertion.equal(+ir, -5L),
                  Sub() assertion.equal(+ir, 0L), Sub() assertion.equal(+ir, 66L))
        assertion.is_true(async_sync(kv.stop()))
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub cancel_and_timeout_during_retry_steps_abort_promptly()
        Dim k() As Byte = {1}
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' retry(): cancel/timeout while awaiting impl.heartbeat().
            Dim hb_backend As New controllable_ikeyvt_false()
            Dim hb_kv As ikeyvt(Of _false) = adapter.auto_heartbeat(hb_backend)
            Dim hb_s As New signal_event()
            Dim hb_a As New signal_event()
            hb_backend.fail_remaining = 1
            hb_backend.block_heartbeat_started = hb_s
            hb_backend.block_heartbeat_allow = hb_a
            Dim sentinel_bytes() As Byte = {6}
            Dim vr As New ref(Of Byte())(sentinel_bytes)
            Dim tr As New ref(Of Int64)(-11L)
            Dim hb_ec As event_comb = hb_kv.read(k, vr, tr)
            Try
                assert_begin(hb_ec)
                assertion.is_true(hb_s.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+hb_backend.heartbeat_inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    hb_ec.cancellation_control.timeout(30)
                Else
                    hb_ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() hb_ec.end(), 1, 2000)) Then
                    assertion.is_false(hb_ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+hb_backend.heartbeat_inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+hb_backend.heartbeat_inner_ec).end_result())
                End If
                assertion.equal(+hb_backend.op_calls, 1)
                assertion.equal(+hb_backend.heartbeat_calls, 1)
                assertion.reference_equal(+vr, sentinel_bytes)
                assertion.equal(+tr, -11L)
            Finally
                hb_a.mark()
                If Not (+hb_backend.heartbeat_inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+hb_backend.heartbeat_inner_ec).end(), 1, 2000)
                End If
            End Try

            ' not_full_retry(): cancel/timeout during capacity, full, and heartbeat steps.
            For stage As Int32 = 0 To 2
                Dim b As New controllable_ikeyvt_false()
                b.reported_capacity = npos
                b.reported_full = False
                b.fail_remaining = 1
                Dim nkv As ikeyvt(Of _false) = adapter.auto_heartbeat(b)
                Dim st As New signal_event()
                Dim al As New signal_event()
                Dim tracker As ref(Of event_comb) = Nothing
                If stage = 0 Then
                    b.block_capacity_started = st
                    b.block_capacity_allow = al
                    tracker = b.capacity_inner_ec
                ElseIf stage = 1 Then
                    b.block_full_started = st
                    b.block_full_allow = al
                    tracker = b.full_inner_ec
                Else
                    b.block_heartbeat_started = st
                    b.block_heartbeat_allow = al
                    tracker = b.heartbeat_inner_ec
                End If
                Dim br As New ref(Of Boolean)(False)
                Dim ec As event_comb = nkv.append(k, k, 1L, br)
                Try
                    assert_begin(ec)
                    assertion.is_true(st.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+tracker).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                    If assertion.is_true(sleep_wait_until(Function() (+tracker).end(), 1, 2000)) Then
                        assertion.is_false((+tracker).end_result())
                    End If
                    assertion.equal(+b.op_calls, 1)
                    assertion.equal(+b.capacity_calls, 1)
                    assertion.equal(+b.full_calls, If(stage >= 1, 1, 0))
                    assertion.equal(+b.heartbeat_calls, If(stage >= 2, 1, 0))
                    assertion.is_false(+br)
                Finally
                    al.mark()
                    If Not (+tracker) Is Nothing Then
                        sleep_wait_until(Function() (+tracker).end(), 1, 2000)
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class synchronize_cancel_test
    Private NotInheritable Class delayed_unique_write_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly inner As istrkeyvt = adapt(New memory())
        Public uw_started As signal_event
        Public allow_uw As signal_event
        Public uw_done As signal_event

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return inner.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return inner.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return inner.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return inner.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return inner.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return inner.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return inner.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return inner.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return inner.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return inner.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return inner.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return inner.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return inner.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return inner.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Dim a As signal_event = allow_uw
            If a Is Nothing Then
                Return inner.unique_write(key, value, ts, result)
            End If
            Dim s As signal_event = uw_started
            Dim d As signal_event = uw_done
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      If Not s Is Nothing Then
                                          s.mark()
                                      End If
                                      Return waitfor(a) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      ec = inner.unique_write(key, value, ts, result)
                                      Return waitfor(ec) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      If Not d Is Nothing Then
                                          d.mark()
                                      End If
                                      Return ec.end_result() AndAlso goto_end()
                                  End Function)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return inner.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub locked_and_lock_handle_queued_cancel_inflight_cancel_and_throwing_delegate()
        Dim backend As New delayed_unique_write_istrkeyvt()
        Dim kv As istrkeyvt = backend
        Try
            Dim r As New ref(Of Boolean)()
            Dim exists As New ref(Of Boolean)()

            ' Cancel while sleeping/retrying in lock (already held).
            assertion.is_true(async_sync(kv.lock("k", r, 0)))
            assertion.is_true(+r)
            Dim skipped As Boolean = False
            Dim queued_r As New ref(Of Boolean)(True)
            Dim queued_ec As event_comb = kv.locked("k",
                                                    Function() As event_comb
                                                        skipped = True
                                                        Return event_comb.succeeded()
                                                    End Function,
                                                    queued_r)
            assert_begin(queued_ec)
            assertion.is_true(sleep_wait_until(Function() queued_ec.pending(), 1, 5000))
            queued_ec.cancel()
            assertion.is_true(sleep_wait_until(Function() queued_ec.end(), 1, 5000))
            assertion.is_false(queued_ec.end_result())
            assertion.is_false(skipped)
            assertion.is_true(+queued_r)
            assertion.is_true(async_sync(kv.seek("k", exists)))
            assertion.is_true(+exists)
            assertion.is_true(async_sync(kv.release("k")))
            sleep(30)

            ' Cancel locked while unique_write is in flight and subsequently acquires the key.
            Dim s1 As New signal_event()
            Dim a1 As New signal_event()
            Dim d1 As New signal_event()
            backend.uw_started = s1
            backend.allow_uw = a1
            backend.uw_done = d1
            Dim acq_r As New ref(Of Boolean)(False)
            Dim acq_ec As event_comb = kv.locked("k",
                                                 Function() As event_comb
                                                     skipped = True
                                                     Return event_comb.succeeded()
                                                 End Function,
                                                 acq_r)
            Try
                assert_begin(acq_ec)
                assertion.is_true(s1.wait(5000))
                acq_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() acq_ec.end(), 1, 5000))
                assertion.is_false(acq_ec.end_result())
            Finally
                a1.mark()
                assertion.is_true(d1.wait(5000))
            End Try
            assertion.is_true(sleep_wait_until(Function()
                                                   Dim ex As New ref(Of Boolean)()
                                                   Return async_sync(kv.seek("k", ex)) AndAlso Not (+ex)
                                               End Function,
                                               1,
                                               5000))
            assertion.is_false(skipped)
            assertion.is_false(+acq_r)
            backend.allow_uw = Nothing

            ' Cancel locked while d() is in flight: preserves mutual exclusion until d() ends, then releases key.
            Dim d_started As New signal_event()
            Dim allow_d As New signal_event()
            Dim d_done As New signal_event()
            Dim inf_r As New ref(Of Boolean)(False)
            Dim inf_ec As event_comb = kv.locked("k",
                                                 Function() As event_comb
                                                     Return New event_comb(Function() As Boolean
                                                                               d_started.mark()
                                                                               Return waitfor(allow_d) AndAlso goto_next()
                                                                           End Function,
                                                                           Function() As Boolean
                                                                               d_done.mark()
                                                                               Return goto_end()
                                                                           End Function)
                                                 End Function,
                                                 inf_r)
            Try
                assert_begin(inf_ec)
                assertion.is_true(d_started.wait(5000))
                inf_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() inf_ec.end(), 1, 5000))
                assertion.is_false(inf_ec.end_result())
                assertion.is_true(async_sync(kv.seek("k", exists)))
                assertion.is_true(+exists)
            Finally
                allow_d.mark()
                assertion.is_true(d_done.wait(5000))
            End Try
            assertion.is_true(sleep_wait_until(Function()
                                                   Dim ex As New ref(Of Boolean)()
                                                   Return async_sync(kv.seek("k", ex)) AndAlso Not (+ex)
                                               End Function,
                                               1,
                                               5000))
            assertion.is_false(+inf_r)

            ' Throwing in d() still releases the key and reports lock acquisition result=True.
            Dim throw_r As New ref(Of Boolean)(False)
            assertion.is_false(async_sync(kv.locked("k",
                                                    Function() As event_comb
                                                        Throw New InvalidOperationException("injected_sync_locked_error")
                                                    End Function,
                                                    throw_r,
                                                    0)))
            assertion.is_true(+throw_r)
            assertion.is_true(async_sync(kv.seek("k", exists)))
            assertion.is_false(+exists)

            ' Cancelling direct lock() preserves caller sentinel even when unique_write completes late.
            Dim s2 As New signal_event()
            Dim a2 As New signal_event()
            Dim d2 As New signal_event()
            backend.uw_started = s2
            backend.allow_uw = a2
            backend.uw_done = d2
            Dim lock_sentinel As New ref(Of Boolean)(False)
            Dim lock_ec As event_comb = kv.lock("k", lock_sentinel)
            Try
                assert_begin(lock_ec)
                assertion.is_true(s2.wait(5000))
                lock_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() lock_ec.end(), 1, 5000))
                assertion.is_false(lock_ec.end_result())
            Finally
                a2.mark()
                assertion.is_true(d2.wait(5000))
                sleep(20)
            End Try
            assertion.is_false(+lock_sentinel)
            backend.allow_uw = Nothing
            assertion.is_true(async_sync(kv.release("k")))
        Finally
            assertion.is_true(async_sync(kv.stop()))
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class input_validation_sentinel_test
    <test>
    Private Shared Sub rejects_invalid_ts_before_mutating_caller_refs()
        Dim kv As istrkeyvt = adapt(New memory())
        Try
            Dim r As New ref(Of Boolean)(True)
            assertion.is_false(async_sync(kv.append("k", New Byte() {1, 2}, -1L, r)))
            assertion.is_true(+r)

            r.set(True)
            assertion.is_false(async_sync(kv.modify("k", New Byte() {1, 2}, -1L, r)))
            assertion.is_true(+r)

            r.set(True)
            assertion.is_false(async_sync(kv.unique_write("k", New Byte() {1, 2}, -1L, r)))
            assertion.is_true(+r)

            Dim sentinel() As Byte = {9, 8, 7}
            Dim v As New ref(Of Byte())(sentinel)
            assertion.is_false(async_sync(kv.read("k", v, Nothing)))
            assertion.reference_equal(+v, sentinel)

            Dim ts As New ref(Of Int64)(42L)
            assertion.is_false(async_sync(kv.read("k", Nothing, ts)))
            assertion.equal(+ts, 42L)
        Finally
            assertion.is_true(async_sync(kv.stop()))
        End Try

        Dim iv_type As Type = GetType(adapter).Assembly.GetType("osi.service.storage.input_validation", True)
        Dim write_sig() As Type = {GetType(Byte()), GetType(Byte()), GetType(Int64), GetType(ref(Of Boolean))}
        For Each name As String In New String() {"append", "modify", "unique_write"}
            Dim m As Reflection.MethodInfo = iv_type.GetMethod(name,
                                                               Reflection.BindingFlags.Public Or
                                                               Reflection.BindingFlags.Static,
                                                               Nothing,
                                                               write_sig,
                                                               Nothing)
            assertion.is_not_null(m)
            Dim r As New ref(Of Boolean)(True)
            assertion.is_false(CBool(m.Invoke(Nothing, New Object() {New Byte() {1}, New Byte() {2}, -1L, r})))
            assertion.is_true(+r)
            assertion.is_true(CBool(m.Invoke(Nothing, New Object() {New Byte() {1}, New Byte() {2}, 0L, r})))
            assertion.is_false(+r)
        Next

        Dim read_m As Reflection.MethodInfo = iv_type.GetMethod("read",
                                                                Reflection.BindingFlags.Public Or
                                                                Reflection.BindingFlags.Static,
                                                                Nothing,
                                                                New Type() {GetType(Byte()),
                                                                            GetType(ref(Of Byte())),
                                                                            GetType(ref(Of Int64))},
                                                                Nothing)
        assertion.is_not_null(read_m)
        Dim raw_sentinel() As Byte = {3, 4, 5}
        Dim raw_v As New ref(Of Byte())(raw_sentinel)
        assertion.is_false(CBool(read_m.Invoke(Nothing, New Object() {New Byte() {1}, raw_v, Nothing})))
        assertion.reference_equal(+raw_v, raw_sentinel)

        Dim raw_ts As New ref(Of Int64)(77L)
        assertion.is_false(CBool(read_m.Invoke(Nothing, New Object() {New Byte() {1}, Nothing, raw_ts})))
        assertion.equal(+raw_ts, 77L)

        assertion.is_true(CBool(read_m.Invoke(Nothing, New Object() {New Byte() {1}, raw_v, raw_ts})))
        assertion.is_null(+raw_v)
        assertion.equal(+raw_ts, npos)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class istrkeyvt_dispatcher_cancel_test
    Private NotInheritable Class blocking_istrkeyvt
        Implements istrkeyvt

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Private Function make_block() As event_comb
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return make_block()
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return make_block()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return make_block()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return event_comb.failed()
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return event_comb.failed()
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return event_comb.failed()
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return event_comb.failed()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub handle_overloads_forward_cancel_and_timeout_to_backing_istrkeyvt()
        Dim sig() As Type = {GetType(istrkeyvt),
                             GetType(osi.service.commander.command),
                             GetType(osi.service.commander.command)}
        For Each method_name As String In New String() {"heartbeat", "capacity", "empty"}
            Dim m As Reflection.MethodInfo =
                GetType(istrkeyvt_dispatcher).GetMethod(method_name,
                                                        Reflection.BindingFlags.Static Or Reflection.BindingFlags.NonPublic,
                                                        Nothing,
                                                        sig,
                                                        Nothing)
            assert(Not m Is Nothing)
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim kv As New blocking_istrkeyvt()
                Dim req As osi.service.commander.command = osi.service.commander.command.[New]()
                Dim resp As osi.service.commander.command = osi.service.commander.command.[New]()
                Dim ec As event_comb = DirectCast(m.Invoke(Nothing, New Object() {kv, req, resp}), event_comb)
                Try
                    assert_begin(ec)
                    assertion.is_true(kv.started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+kv.inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(sleep_wait_until(Function() (+kv.inner_ec).end(), 1, 2000))
                    assertion.is_false((+kv.inner_ec).end_result())
                    assertion.is_true(isemptyarray(resp.action()))
                Finally
                    kv.gate.mark()
                    If Not (+kv.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+kv.inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
        Next

        ' Also exercise end-to-end dispatcher.execute cancellation (target_dispatcher releases pool device on drain).
        Dim pool_name As String = guid_str()
        Dim pooled_kv As New blocking_istrkeyvt()
        Dim pool As osi.service.device.delay_generate_device_pool(Of istrkeyvt) =
            osi.service.device.delay_generate_device_pool.[New](
                osi.service.device.delegate_device_creator.[New](Function() As istrkeyvt
                                                                     Return pooled_kv
                                                                 End Function),
                uint32_1,
                pool_name)
        assertion.is_true(osi.service.device.device_pool_manager(Of istrkeyvt).register(pool_name, pool))
        Dim d As New osi.service.commander.dispatcher()
        Dim kd As New istrkeyvt_dispatcher(d)
        Try
            Dim req As osi.service.commander.command =
                osi.service.commander._command_extensions.attach(
                    osi.service.commander._command_extensions.attach(
                        osi.service.commander.command.[New](),
                        osi.service.storage.constants.remote.action.istrkeyvt_capacity),
                    osi.service.commander.constants.parameter.name,
                    pool_name)
            Dim ec As event_comb = d.execute(req, osi.service.commander.command.[New]())
            assert_begin(ec)
            assertion.is_true(pooled_kv.started.wait(2000))
            ec.cancel()
            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
            assertion.is_false(ec.end_result())
        Finally
            pooled_kv.gate.mark()
            If Not (+pooled_kv.inner_ec) Is Nothing Then
                sleep_wait_until(Function() (+pooled_kv.inner_ec).end(), 1, 2000)
            End If
            sleep_wait_until(Function() pool.free_count() = uint32_1, 1, 2000)
            kd.ignore()
            osi.service.device.device_pool_manager(Of istrkeyvt).retire(pool_name)
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class list_extension_cancel_test
    Private NotInheritable Class scripted_istrkeyvt
        Implements istrkeyvt

        Public read_handler As Func(Of String, ref(Of Byte()), ref(Of Int64), event_comb)
        Public append_handler As Func(Of String, Byte(), Int64, ref(Of Boolean), event_comb)

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            If Not append_handler Is Nothing Then
                Return append_handler(key, value, ts, result)
            End If
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return event_comb.failed()
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return event_comb.failed()
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return event_comb.failed()
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            If Not read_handler Is Nothing Then
                Return read_handler(key, result, ts)
            End If
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return event_comb.failed()
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return event_comb.failed()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub read_contains_and_unique_push_back_forward_cancel_and_stage_ts()
        ' Preserve null-this returning Nothing.
        Dim null_kv As istrkeyvt = Nothing
        assertion.is_null(osi.service.storage._list.read(null_kv, "k", New ref(Of vector(Of Byte()))(), New ref(Of Int64)()))
        assertion.is_null(osi.service.storage._list.read(null_kv, "k", New ref(Of vector(Of Byte()))()))

        ' Mutating-on-failure backing store must not clobber caller ts or result sentinels.
        Dim fail_kv As New scripted_istrkeyvt()
        fail_kv.read_handler = Function(ByVal k As String, ByVal r As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb
                                   Return sync_async(Function() As Boolean
                                                         eva(r, chunk.from_bytes(str_bytes("bad")))
                                                         eva(ts, 999L)
                                                         Return False
                                                     End Function)
                               End Function
        Dim b_sentinel As New vector(Of Byte())()
        Dim b_out As New ref(Of vector(Of Byte()))(b_sentinel)
        Dim ts_out As New ref(Of Int64)(-55L)
        assertion.is_false(async_sync(osi.service.storage._list.read(fail_kv, "k", b_out, ts_out)))
        assertion.reference_equal(+b_out, b_sentinel)
        assertion.equal(+ts_out, -55L)

        Dim s_sentinel As New vector(Of String)()
        Dim s_out As New ref(Of vector(Of String))(s_sentinel)
        assertion.is_false(async_sync(osi.service.storage._list.read(fail_kv, "k", s_out, ts_out)))
        assertion.reference_equal(+s_out, s_sentinel)
        assertion.equal(+ts_out, -55L)

        ' Success commits ts for both null-chunk and populated lists.
        Dim ok_kv As New scripted_istrkeyvt()
        ok_kv.read_handler = Function(ByVal k As String, ByVal r As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb
                                 Return sync_async(Sub()
                                                       eva(r, DirectCast(Nothing, Byte()))
                                                       eva(ts, 123L)
                                                   End Sub)
                             End Function
        ts_out.set(-55L)
        assertion.is_true(async_sync(osi.service.storage._list.read(ok_kv, "k", s_out, ts_out)))
        assertion.is_null(+s_out)
        assertion.equal(+ts_out, 123L)

        ok_kv.read_handler = Function(ByVal k As String, ByVal r As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb
                                 Return sync_async(Sub()
                                                       eva(r, chunk.from_bytes(str_bytes("ok")))
                                                       eva(ts, 456L)
                                                   End Sub)
                             End Function
        ts_out.set(-55L)
        assertion.is_true(async_sync(osi.service.storage._list.read(ok_kv, "k", s_out, ts_out)))
        assertion.equal((+s_out).size(), uint32_1)
        assertion.equal((+s_out)(0), "ok")
        assertion.equal(+ts_out, 456L)

        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim verify_read_cancel As Action(Of Func(Of istrkeyvt, event_comb), Action) =
                Sub(ByVal invoke As Func(Of istrkeyvt, event_comb), ByVal assert_sentinels As Action)
                    Dim started As New signal_event()
                    Dim gate As New signal_event()
                    Dim inner_ec As New ref(Of event_comb)()
                    Dim kv As New scripted_istrkeyvt()
                    kv.read_handler = Function(ByVal k As String, ByVal r As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb
                                          Dim ie As New event_comb(Function() As Boolean
                                                                       started.mark()
                                                                       Return waitfor(gate) AndAlso goto_next()
                                                                   End Function,
                                                                   Function() As Boolean
                                                                       eva(r, chunk.from_bytes(str_bytes("late")))
                                                                       eva(ts, 999L)
                                                                       Return goto_end()
                                                                   End Function)
                                          inner_ec.set(ie)
                                          Return ie
                                      End Function
                    Dim ec As event_comb = invoke(kv)
                    Try
                        assert_begin(ec)
                        assertion.is_true(started.wait(2000))
                        assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                            assertion.is_false(ec.end_result())
                        End If
                        If assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+inner_ec).end_result())
                        End If
                        assert_sentinels()
                    Finally
                        gate.mark()
                        If Not (+inner_ec) Is Nothing Then
                            sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                        End If
                    End Try
                End Sub

            b_out.set(b_sentinel)
            ts_out.set(-55L)
            verify_read_cancel(Function(ByVal kv As istrkeyvt) osi.service.storage._list.read(kv, "k", b_out, ts_out),
                               Sub()
                                   assertion.reference_equal(+b_out, b_sentinel)
                                   assertion.equal(+ts_out, -55L)
                               End Sub)

            s_out.set(s_sentinel)
            ts_out.set(-55L)
            verify_read_cancel(Function(ByVal kv As istrkeyvt) osi.service.storage._list.read(kv, "k", s_out, ts_out),
                               Sub()
                                   assertion.reference_equal(+s_out, s_sentinel)
                                   assertion.equal(+ts_out, -55L)
                               End Sub)

            Dim flag_out As New ref(Of Boolean)(True)
            verify_read_cancel(Function(ByVal kv As istrkeyvt) osi.service.storage._list.contains(kv, "k", New Byte() {1}, flag_out),
                               Sub() assertion.is_true(+flag_out))

            flag_out.set(True)
            verify_read_cancel(Function(ByVal kv As istrkeyvt) osi.service.storage._list.unique_push_back(kv, "k", New Byte() {1}, flag_out),
                               Sub() assertion.is_true(+flag_out))

            ' unique_push_back cancelled during push_back (append) step.
            Dim a_started As New signal_event()
            Dim a_gate As New signal_event()
            Dim a_inner As New ref(Of event_comb)()
            Dim app_kv As New scripted_istrkeyvt()
            app_kv.read_handler = Function(ByVal k As String, ByVal r As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb
                                      Return sync_async(Sub() eva(r, DirectCast(Nothing, Byte())))
                                  End Function
            app_kv.append_handler = Function(ByVal k As String, ByVal v() As Byte, ByVal ts As Int64, ByVal r As ref(Of Boolean)) As event_comb
                                        Dim ie As New event_comb(Function() As Boolean
                                                                     a_started.mark()
                                                                     Return waitfor(a_gate) AndAlso goto_next()
                                                                 End Function,
                                                                 Function() As Boolean
                                                                     eva(r, True)
                                                                     Return goto_end()
                                                                 End Function)
                                        a_inner.set(ie)
                                        Return ie
                                    End Function
            flag_out.set(True)
            Dim ec_app As event_comb = osi.service.storage._list.unique_push_back(app_kv, "k", New Byte() {1}, flag_out)
            Try
                assert_begin(ec_app)
                assertion.is_true(a_started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+a_inner).pending(), 1, 2000))
                If use_timeout Then
                    ec_app.cancellation_control.timeout(30)
                Else
                    ec_app.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_app.end(), 1, 2000)) Then
                    assertion.is_false(ec_app.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+a_inner).end(), 1, 2000)) Then
                    assertion.is_false((+a_inner).end_result())
                End If
                assertion.is_true(+flag_out)
            Finally
                a_gate.mark()
                If Not (+a_inner) Is Nothing Then
                    sleep_wait_until(Function() (+a_inner).end(), 1, 2000)
                End If
            End Try

            ' Late-completing cancel-ignoring nested read does not clobber ts sentinel on either overload.
            For Each string_mode As Boolean In New Boolean() {False, True}
                Dim n_started As New signal_event()
                Dim n_gate As New signal_event()
                Dim n_done As New signal_event()
                Dim nested_ec As event_comb = Nothing
                Dim late_kv As New scripted_istrkeyvt()
                late_kv.read_handler = Function(ByVal k As String, ByVal r As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb
                                           Return New event_comb(Function() As Boolean
                                                                     nested_ec = New event_comb(Function() As Boolean
                                                                                                    n_started.mark()
                                                                                                    Return waitfor(n_gate) AndAlso goto_next()
                                                                                                End Function,
                                                                                                Function() As Boolean
                                                                                                    eva(r, chunk.from_bytes(str_bytes("late")))
                                                                                                    eva(ts, 888L)
                                                                                                    n_done.mark()
                                                                                                    Return goto_end()
                                                                                                End Function)
                                                                     Return waitfor(nested_ec) AndAlso goto_next()
                                                                 End Function,
                                                                 Function() As Boolean
                                                                     Return nested_ec.end_result() AndAlso goto_end()
                                                                 End Function)
                                       End Function
                b_out.set(b_sentinel)
                s_out.set(s_sentinel)
                ts_out.set(-55L)
                Dim ec_late As event_comb = If(string_mode,
                                               osi.service.storage._list.read(late_kv, "k", s_out, ts_out),
                                               osi.service.storage._list.read(late_kv, "k", b_out, ts_out))
                Try
                    assert_begin(ec_late)
                    assertion.is_true(n_started.wait(2000))
                    If use_timeout Then
                        ec_late.cancellation_control.timeout(30)
                    Else
                        ec_late.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec_late.end(), 1, 2000)) Then
                        assertion.is_false(ec_late.end_result())
                    End If
                    n_gate.mark()
                    assertion.is_true(n_done.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() nested_ec.end(), 1, 2000))
                    assertion.equal(+ts_out, -55L)
                    If string_mode Then
                        assertion.reference_equal(+s_out, s_sentinel)
                    Else
                        assertion.reference_equal(+b_out, b_sentinel)
                    End If
                Finally
                    n_gate.mark()
                    If Not nested_ec Is Nothing Then
                        sleep_wait_until(Function() nested_ec.end(), 1, 2000)
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class disable_istrkeyvt_cancel_test
    Private NotInheritable Class blocking_istrkeyvt
        Implements istrkeyvt

        Public calls As Int32
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Private Function make_block() As event_comb
            calls += 1
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return make_block()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return make_block()
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return make_block()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return make_block()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return make_block()
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return make_block()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return make_block()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return make_block()
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return make_block()
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return make_block()
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return make_block()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return make_block()
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return make_block()
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return make_block()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return make_block()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return make_block()
        End Function
    End Class

    <test>
    Private Shared Sub disabled_ops_skip_impl_and_enabled_ops_delegate_cancel_directly()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim impl As New blocking_istrkeyvt()
            Dim wrapped As New disable_istrkeyvt(True, False, False, False, False, False, False, False,
                                                 False, False, False, False, False, False, False, False,
                                                 impl)
            Dim app_res As New ref(Of Boolean)(True)
            assertion.is_false(async_sync(wrapped.append("k", New Byte() {1}, 10L, app_res)))
            assertion.equal(impl.calls, 0)
            assertion.is_true(+app_res)

            Dim cap_res As New ref(Of Int64)(-99L)
            Dim ec As event_comb = wrapped.capacity(cap_res)
            assertion.reference_equal(ec, +impl.inner_ec)
            Try
                assert_begin(ec)
                assertion.is_true(impl.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() ec.pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                assertion.equal(+cap_res, -99L)
            Finally
                impl.gate.mark()
                sleep_wait_until(Function() ec.end(), 1, 2000)
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class double_keys_cancel_test
    <test>
    Private Shared Sub half_keycount_and_select_list_forward_cancel_and_timeout_and_preserve_sentinels()
        Dim merged() As Byte = _double_keys.merge_key(New Byte() {10, 20}, CByte(7))
        assertion.array_equal(merged, New Byte() {7, 10, 20})
        Dim orig() As Byte = Nothing
        assertion.is_true(_double_keys.is_merged_key(merged, CByte(7), orig))
        assertion.array_equal(orig, New Byte() {10, 20})
        assertion.is_false(_double_keys.is_merged_key(New Byte() {7}, CByte(7), orig))

        Dim empty_out As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync(_double_keys.select_list(
                                         Function(ByVal r As ref(Of vector(Of Byte()))) As event_comb
                                             Return sync_async(Sub() eva(r, New vector(Of Byte())()))
                                         End Function,
                                         Function(ByVal i() As Byte, ByRef o() As Byte) As Boolean
                                             o = i
                                             Return True
                                         End Function,
                                         empty_out)))
        assertion.is_true((+empty_out).empty())

        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim s1 As New signal_event()
            Dim g1 As New signal_event()
            Dim ie1 As New ref(Of event_comb)()
            Dim kc_out As New ref(Of Int64)(-77L)
            Dim ec_kc As event_comb = _double_keys.half_keycount(
                Function(ByVal r As ref(Of Int64)) As event_comb
                    Dim ie As New event_comb(Function() As Boolean
                                                 s1.mark()
                                                 Return waitfor(g1) AndAlso goto_next()
                                             End Function,
                                             Function() As Boolean
                                                 eva(r, 10L)
                                                 Return goto_end()
                                             End Function)
                    ie1.set(ie)
                    Return ie
                End Function,
                kc_out)
            Try
                assert_begin(ec_kc)
                assertion.is_true(s1.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie1).pending(), 1, 2000))
                If use_timeout Then
                    ec_kc.cancellation_control.timeout(30)
                Else
                    ec_kc.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_kc.end(), 1, 2000)) Then
                    assertion.is_false(ec_kc.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie1).end(), 1, 2000)) Then
                    assertion.is_false((+ie1).end_result())
                End If
                assertion.equal(+kc_out, -77L)
            Finally
                g1.mark()
                If Not (+ie1) Is Nothing Then
                    sleep_wait_until(Function() (+ie1).end(), 1, 2000)
                End If
            End Try

            Dim s2 As New signal_event()
            Dim g2 As New signal_event()
            Dim ie2 As New ref(Of event_comb)()
            Dim list_sentinel As New vector(Of Byte())()
            Dim list_out As New ref(Of vector(Of Byte()))(list_sentinel)
            Dim ec_list As event_comb = _double_keys.select_list(
                Function(ByVal r As ref(Of vector(Of Byte()))) As event_comb
                    Dim ie As New event_comb(Function() As Boolean
                                                 s2.mark()
                                                 Return waitfor(g2) AndAlso goto_next()
                                             End Function,
                                             Function() As Boolean
                                                 eva(r, vector.of(Of Byte())(New Byte() {7, 1}))
                                                 Return goto_end()
                                             End Function)
                    ie2.set(ie)
                    Return ie
                End Function,
                Function(ByVal i() As Byte, ByRef o() As Byte) As Boolean
                    Return _double_keys.is_merged_key(i, CByte(7), o)
                End Function,
                list_out)
            Try
                assert_begin(ec_list)
                assertion.is_true(s2.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie2).pending(), 1, 2000))
                If use_timeout Then
                    ec_list.cancellation_control.timeout(30)
                Else
                    ec_list.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_list.end(), 1, 2000)) Then
                    assertion.is_false(ec_list.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie2).end(), 1, 2000)) Then
                    assertion.is_false((+ie2).end_result())
                End If
                assertion.reference_equal(+list_out, list_sentinel)
            Finally
                g2.mark()
                If Not (+ie2) Is Nothing Then
                    sleep_wait_until(Function() (+ie2).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class parallel_cancel_test
    Private Shared Function make_gated_ec(ByVal s As signal_event,
                                          ByVal g As signal_event,
                                          ByVal d As signal_event,
                                          ByVal tracker As ref(Of event_comb),
                                          ByVal wrap_nested As Boolean,
                                          ByVal mutate As Action) As event_comb
        Dim leaf As New event_comb(Function() As Boolean
                                       s.mark()
                                       Return waitfor(g) AndAlso goto_next()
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
        tracker.set(leaf)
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

    <test>
    Private Shared Sub parallel_and_or_forward_cancel_and_timeout_to_both_branches()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' Plain parallel overload.
            Dim s1 As New signal_event()
            Dim s2 As New signal_event()
            Dim g As New signal_event()
            Dim ie1 As New ref(Of event_comb)()
            Dim ie2 As New ref(Of event_comb)()
            Dim invoked_merge As New atomic_int()
            Dim ec_plain As event_comb = _parallel.parallel(
                Function() make_gated_ec(s1, g, Nothing, ie1, False, Nothing),
                Function() make_gated_ec(s2, g, Nothing, ie2, False, Nothing),
                Function() As Boolean
                    invoked_merge.increment()
                    Return True
                End Function)
            Try
                assert_begin(ec_plain)
                assertion.is_true(s1.wait(2000))
                assertion.is_true(s2.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie1).pending() AndAlso (+ie2).pending(), 1, 2000))
                If use_timeout Then
                    ec_plain.cancellation_control.timeout(30)
                Else
                    ec_plain.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_plain.end(), 1, 2000)) Then
                    assertion.is_false(ec_plain.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie1).end() AndAlso (+ie2).end(), 1, 2000)) Then
                    assertion.is_false((+ie1).end_result())
                    assertion.is_false((+ie2).end_result())
                End If
                assertion.equal(+invoked_merge, 0)
            Finally
                g.mark()
                If Not (+ie1) Is Nothing Then
                    sleep_wait_until(Function() (+ie1).end(), 1, 2000)
                End If
                If Not (+ie2) Is Nothing Then
                    sleep_wait_until(Function() (+ie2).end(), 1, 2000)
                End If
            End Try

            ' Generic Of String, Boolean, Int64, and [or] overloads (direct + uncancellable nested).
            For Each nested As Boolean In New Boolean() {False, True}
                Dim bs1 As New signal_event()
                Dim bs2 As New signal_event()
                Dim bg As New signal_event()
                Dim bd1 As New signal_event()
                Dim bd2 As New signal_event()
                Dim bie1 As New ref(Of event_comb)()
                Dim bie2 As New ref(Of event_comb)()
                Dim out_str As New ref(Of String)("sentinel")
                Dim ec_str As event_comb = _parallel.parallel(Of String)(
                    Function(ByVal r As ref(Of String)) make_gated_ec(bs1, bg, bd1, bie1, nested, Sub() eva(r, "a")),
                    Function(ByVal r As ref(Of String)) make_gated_ec(bs2, bg, bd2, bie2, nested, Sub() eva(r, "a")),
                    Function(ByVal x As String, ByVal y As String) String.Equals(x, y),
                    out_str)
                Try
                    assert_begin(ec_str)
                    assertion.is_true(bs1.wait(2000))
                    assertion.is_true(bs2.wait(2000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+bie1).pending() AndAlso (+bie2).pending(), 1, 2000))
                    End If
                    If use_timeout Then
                        ec_str.cancellation_control.timeout(30)
                    Else
                        ec_str.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec_str.end(), 1, 2000)) Then
                        assertion.is_false(ec_str.end_result())
                    End If
                    If Not nested Then
                        If assertion.is_true(sleep_wait_until(Function() (+bie1).end() AndAlso (+bie2).end(), 1, 2000)) Then
                            assertion.is_false((+bie1).end_result())
                            assertion.is_false((+bie2).end_result())
                        End If
                    End If
                Finally
                    bg.mark()
                    If nested Then
                        assertion.is_true(bd1.wait(5000))
                        assertion.is_true(bd2.wait(5000))
                        sleep(20)
                    Else
                        If Not (+bie1) Is Nothing Then
                            sleep_wait_until(Function() (+bie1).end(), 1, 2000)
                        End If
                        If Not (+bie2) Is Nothing Then
                            sleep_wait_until(Function() (+bie2).end(), 1, 2000)
                        End If
                    End If
                End Try
                assertion.equal(+out_str, "sentinel")
            Next

            Dim b_out As New ref(Of Boolean)(False)
            Dim i_out As New ref(Of Int64)(-42L)
            For kind As Int32 = 0 To 2
                Dim ks1 As New signal_event()
                Dim ks2 As New signal_event()
                Dim kg As New signal_event()
                Dim kie1 As New ref(Of event_comb)()
                Dim kie2 As New ref(Of event_comb)()
                b_out.set(False)
                i_out.set(-42L)
                Dim ec_k As event_comb = Nothing
                If kind = 0 Then
                    ec_k = _parallel.parallel(
                        Function(ByVal r As ref(Of Boolean)) make_gated_ec(ks1, kg, Nothing, kie1, False, Sub() eva(r, True)),
                        Function(ByVal r As ref(Of Boolean)) make_gated_ec(ks2, kg, Nothing, kie2, False, Sub() eva(r, True)),
                        b_out)
                ElseIf kind = 1 Then
                    ec_k = _parallel.parallel(
                        Function(ByVal r As ref(Of Int64)) make_gated_ec(ks1, kg, Nothing, kie1, False, Sub() eva(r, 99L)),
                        Function(ByVal r As ref(Of Int64)) make_gated_ec(ks2, kg, Nothing, kie2, False, Sub() eva(r, 99L)),
                        i_out)
                Else
                    ec_k = _parallel.[or](
                        Function(ByVal r As ref(Of Boolean)) make_gated_ec(ks1, kg, Nothing, kie1, False, Sub() eva(r, True)),
                        Function(ByVal r As ref(Of Boolean)) make_gated_ec(ks2, kg, Nothing, kie2, False, Sub() eva(r, False)),
                        b_out)
                End If
                Try
                    assert_begin(ec_k)
                    assertion.is_true(ks1.wait(2000))
                    assertion.is_true(ks2.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+kie1).pending() AndAlso (+kie2).pending(), 1, 2000))
                    If use_timeout Then
                        ec_k.cancellation_control.timeout(30)
                    Else
                        ec_k.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec_k.end(), 1, 2000)) Then
                        assertion.is_false(ec_k.end_result())
                    End If
                    If assertion.is_true(sleep_wait_until(Function() (+kie1).end() AndAlso (+kie2).end(), 1, 2000)) Then
                        assertion.is_false((+kie1).end_result())
                        assertion.is_false((+kie2).end_result())
                    End If
                    assertion.is_false(+b_out)
                    assertion.equal(+i_out, -42L)
                Finally
                    kg.mark()
                    If Not (+kie1) Is Nothing Then
                        sleep_wait_until(Function() (+kie1).end(), 1, 2000)
                    End If
                    If Not (+kie2) Is Nothing Then
                        sleep_wait_until(Function() (+kie2).end(), 1, 2000)
                    End If
                End Try
            Next
        Next

        Dim ok_b As New ref(Of Boolean)(False)
        assertion.is_true(async_sync(_parallel.[or](
            Function(ByVal r As ref(Of Boolean)) sync_async(Sub() eva(r, False)),
            Function(ByVal r As ref(Of Boolean)) sync_async(Sub() eva(r, True)),
            ok_b)))
        assertion.is_true(+ok_b)
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class distributor_cancel_test
    <test>
    Private Shared Sub distribute_forwards_cancel_and_timeout_to_all_nodes_and_preserves_sentinel()
        Dim n0 As istrkeyvt = memory.ctor()
        Dim n1 As istrkeyvt = memory.ctor()
        Dim container As New istrkeyvt_container(
            vector.emplace_of(pair.emplace_of(n0, "n0"), pair.emplace_of(n1, "n1")))

        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                Dim started() As signal_event = {New signal_event(), New signal_event()}
                Dim done() As signal_event = {New signal_event(), New signal_event()}
                Dim gate As New signal_event()
                Dim inner_ecs() As ref(Of event_comb) = {New ref(Of event_comb)(), New ref(Of event_comb)()}
                Dim out_sum As New ref(Of Int64)(-88L)
                Dim ec As event_comb = _distributor.sum(
                    container,
                    Function(ByVal node As istrkeyvt, ByVal r As ref(Of Int64)) As event_comb
                        Dim idx As Int32 = If(Object.ReferenceEquals(node, n0), 0, 1)
                        Dim leaf As New event_comb(Function() As Boolean
                                                       started(idx).mark()
                                                       Return waitfor(gate) AndAlso goto_next()
                                                   End Function,
                                                   Function() As Boolean
                                                       eva(r, CLng(idx + 10))
                                                       done(idx).mark()
                                                       Return goto_end()
                                                   End Function)
                        inner_ecs(idx).set(leaf)
                        If nested Then
                            Return New event_comb(Function() As Boolean
                                                      Return waitfor(leaf) AndAlso goto_next()
                                                  End Function,
                                                  Function() As Boolean
                                                      Return leaf.end_result() AndAlso goto_end()
                                                  End Function)
                        End If
                        Return leaf
                    End Function,
                    out_sum)
                Try
                    assert_begin(ec)
                    assertion.is_true(started(0).wait(2000))
                    assertion.is_true(started(1).wait(2000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+inner_ecs(0)).pending() AndAlso
                                                                      (+inner_ecs(1)).pending(), 1, 2000))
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
                        If assertion.is_true(sleep_wait_until(Function() (+inner_ecs(0)).end() AndAlso
                                                                         (+inner_ecs(1)).end(), 1, 2000)) Then
                            assertion.is_false((+inner_ecs(0)).end_result())
                            assertion.is_false((+inner_ecs(1)).end_result())
                        End If
                    End If
                Finally
                    gate.mark()
                    If nested Then
                        assertion.is_true(done(0).wait(5000))
                        assertion.is_true(done(1).wait(5000))
                        sleep(20)
                    Else
                        For Each r_ec As ref(Of event_comb) In inner_ecs
                            Dim cur As event_comb = +r_ec
                            If Not cur Is Nothing Then
                                sleep_wait_until(Function() cur.end(), 1, 2000)
                            End If
                        Next
                    End If
                End Try
                assertion.equal(+out_sum, -88L)
            Next
        Next

        Dim ok_sum As New ref(Of Int64)(0L)
        assertion.is_true(async_sync(_distributor.sum(
            container,
            Function(ByVal node As istrkeyvt, ByVal r As ref(Of Int64)) sync_async(Sub() eva(r, 7L)),
            ok_sum)))
        assertion.equal(+ok_sum, 14L)
        assertion.is_true(async_sync(n0.stop()))
        assertion.is_true(async_sync(n1.stop()))
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class ikeyvalue2_ikeyvt2_cancel_test
    Private NotInheritable Class stub_ikeyvalue2
        Implements ikeyvalue2(Of Int32)

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public fail_read As Boolean
        Public payload() As Byte
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function append_existing(ByVal r As Int32, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).append_existing
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).capacity
            Return event_comb.failed()
        End Function

        Public Function delete_existing(ByVal r As Int32, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).delete_existing
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue2(Of Int32).heartbeat
            Return event_comb.failed()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue2(Of Int32).list
            Return event_comb.failed()
        End Function

        Public Function read_existing(ByVal r As Int32, ByVal value As ref(Of Byte())) As event_comb Implements ikeyvalue2(Of Int32).read_existing
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim f As Boolean = fail_read
            Dim b() As Byte = payload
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
                                           eva(value, b)
                                           If Not d Is Nothing Then
                                               d.mark()
                                           End If
                                           Return Not f AndAlso goto_end()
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

        Public Function retire() As event_comb Implements ikeyvalue2(Of Int32).retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal r As ref(Of Int32), ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).seek
            Return event_comb.failed()
        End Function

        Public Function sizeof_existing(ByVal r As Int32, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).sizeof_existing
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue2(Of Int32).stop
            Return event_comb.succeeded()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue2(Of Int32).valuesize
            Return event_comb.failed()
        End Function

        Public Function write_new(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue2(Of Int32).write_new
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub read_existing_timestamp_forwards_cancel_and_timeout_and_preserves_sentinel()
        Dim d_store As New stub_ikeyvalue2()
        Dim t_store As New stub_ikeyvalue2()
        Dim kv As New ikeyvalue2_ikeyvt2(Of Int32)(d_store, t_store)
        Dim key As pair(Of Int32, Int32) = pair.of(1, 2)
        t_store.payload = 123456L.to_bytes()

        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                Dim s As New signal_event()
                Dim g As New signal_event()
                Dim dn As New signal_event()
                t_store.started = s
                t_store.gate = g
                t_store.done = dn
                t_store.wrap_nested = nested
                t_store.fail_read = False
                t_store.inner_ec.clear()
                Dim ts_ref As New ref(Of Int64)(-91L)
                Dim ec As event_comb = kv.read_existing_timestamp(key, ts_ref)
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(2000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+t_store.inner_ec).pending(), 1, 2000))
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
                        If assertion.is_true(sleep_wait_until(Function() (+t_store.inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+t_store.inner_ec).end_result())
                        End If
                    End If
                Finally
                    g.mark()
                    If nested Then
                        assertion.is_true(dn.wait(5000))
                        sleep(20)
                    ElseIf Not (+t_store.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+t_store.inner_ec).end(), 1, 2000)
                    End If
                End Try
                assertion.equal(+ts_ref, -91L)
            Next
        Next

        t_store.started = Nothing
        t_store.gate = Nothing
        t_store.done = Nothing
        t_store.wrap_nested = False
        t_store.fail_read = True
        Dim fail_ts As New ref(Of Int64)(-92L)
        assertion.is_false(async_sync(kv.read_existing_timestamp(key, fail_ts)))
        assertion.equal(+fail_ts, -92L)

        t_store.fail_read = False
        Dim ok_ts As New ref(Of Int64)(-93L)
        assertion.is_true(async_sync(kv.read_existing_timestamp(key, ok_ts)))
        assertion.equal(+ok_ts, 123456L)
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class ikeyvt_true_istrkeyvt_cancel_test
    Private NotInheritable Class blocking_list_ikeyvt_true
        Implements ikeyvt(Of _true)

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).append
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).capacity
            Return event_comb.failed()
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvt(Of _true).heartbeat
            Return event_comb.failed()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _true).list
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
                                           eva(result, vector.of(Of Byte())(str_bytes("alpha")))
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

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).modify
            Return event_comb.failed()
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).read
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements ikeyvt(Of _true).retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).seek
            Return event_comb.failed()
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvt(Of _true).stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key() As Byte, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).unique_write
            Return event_comb.failed()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub list_forwards_cancel_and_timeout_and_preserves_sentinel()
        Dim mock As New blocking_list_ikeyvt_true()
        Dim kv As istrkeyvt = DirectCast(
            Activator.CreateInstance(GetType(istrkeyvt).Assembly.GetType("osi.service.storage.ikeyvt_true_istrkeyvt", True),
                                     New Object() {DirectCast(mock, ikeyvt(Of _true))}),
            istrkeyvt)
        Dim sentinel As vector(Of String) = vector.of("keep")

        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                Dim s As New signal_event()
                Dim g As New signal_event()
                Dim d As New signal_event()
                mock.started = s
                mock.gate = g
                mock.done = d
                mock.wrap_nested = nested
                mock.inner_ec.clear()
                Dim out_ref As New ref(Of vector(Of String))(sentinel)
                Dim ec As event_comb = kv.list(out_ref)
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(2000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+mock.inner_ec).pending(), 1, 2000))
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
                        If assertion.is_true(sleep_wait_until(Function() (+mock.inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+mock.inner_ec).end_result())
                        End If
                    End If
                Finally
                    g.mark()
                    If nested Then
                        assertion.is_true(d.wait(5000))
                        sleep(20)
                    ElseIf Not (+mock.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+mock.inner_ec).end(), 1, 2000)
                    End If
                End Try
                assertion.reference_equal(+out_ref, sentinel)
            Next
        Next

        mock.started = Nothing
        mock.gate = Nothing
        mock.done = Nothing
        mock.wrap_nested = False
        Dim ok_ref As New ref(Of vector(Of String))(sentinel)
        assertion.is_true(async_sync(kv.list(ok_ref)))
        assertion.equal((+ok_ref).size(), uint32_1)
        assertion.equal((+ok_ref)(uint32_0), "alpha")
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class ikeyvalue_ikeyvt_false_cancel_test
    Private NotInheritable Class stepped_ikeyvalue
        Implements ikeyvalue

        Public block_step As Int32 = -1
        Public wrap_nested As Boolean
        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public ReadOnly call_count As New atomic_int()

        Private Function maybe_delay(ByVal mutate As Action) As event_comb
            Dim step_idx As Int32 = call_count.increment() - 1
            If step_idx <> block_step Then
                Return sync_async(mutate)
            End If
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim leaf As New event_comb(Function() As Boolean
                                           s.mark()
                                           Return waitfor(g) AndAlso goto_next()
                                       End Function,
                                       Function() As Boolean
                                           mutate()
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
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.capacity
            Return event_comb.failed()
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.delete
            Return event_comb.failed()
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.empty
            Return event_comb.failed()
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.full
            Return event_comb.failed()
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue.heartbeat
            Return event_comb.failed()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.keycount
            Return event_comb.failed()
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue.list
            Return event_comb.failed()
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.modify
            Return event_comb.failed()
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte())) As event_comb Implements ikeyvalue.read
            Dim cur As Int32 = +call_count
            Return maybe_delay(Sub()
                                   If cur = 0 Then
                                       eva(result, 456L.to_bytes())
                                   Else
                                       eva(result, New Byte() {1, 2, 3})
                                   End If
                               End Sub)
        End Function

        Public Function retire() As event_comb Implements ikeyvalue.retire
            Return event_comb.failed()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.seek
            Return maybe_delay(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.sizeof
            Return event_comb.failed()
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue.stop
            Return event_comb.succeeded()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.valuesize
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub read_and_seek_forward_cancel_and_timeout_in_both_steps()
        Dim mock As New stepped_ikeyvalue()
        Dim kv As ikeyvt(Of _false) = DirectCast(
            Activator.CreateInstance(GetType(ikeyvalue).Assembly.GetType("osi.service.storage.ikeyvalue_ikeyvt_false", True),
                                     New Object() {DirectCast(mock, ikeyvalue)}),
            ikeyvt(Of _false))
        Dim k() As Byte = {7}
        Dim sentinel_bytes() As Byte = {9}

        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                For step_idx As Int32 = 0 To 1
                    Dim s As New signal_event()
                    Dim g As New signal_event()
                    Dim d As New signal_event()
                    mock.block_step = step_idx
                    mock.wrap_nested = nested
                    mock.started = s
                    mock.gate = g
                    mock.done = d
                    mock.inner_ec.clear()
                    mock.call_count.exchange(0)
                    Dim vr As New ref(Of Byte())(sentinel_bytes)
                    Dim tr As New ref(Of Int64)(-64L)
                    Dim rec As event_comb = kv.read(k, vr, tr)
                    Try
                        assert_begin(rec)
                        assertion.is_true(s.wait(2000))
                        If Not nested Then
                            assertion.is_true(sleep_wait_until(Function() (+mock.inner_ec).pending(), 1, 2000))
                        End If
                        If use_timeout Then
                            rec.cancellation_control.timeout(30)
                        Else
                            rec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() rec.end(), 1, 2000)) Then
                            assertion.is_false(rec.end_result())
                        End If
                        If Not nested Then
                            If assertion.is_true(sleep_wait_until(Function() (+mock.inner_ec).end(), 1, 2000)) Then
                                assertion.is_false((+mock.inner_ec).end_result())
                            End If
                            assertion.equal(+mock.call_count, step_idx + 1)
                        End If
                    Finally
                        g.mark()
                        If nested Then
                            assertion.is_true(d.wait(5000))
                            sleep(20)
                        ElseIf Not (+mock.inner_ec) Is Nothing Then
                            sleep_wait_until(Function() (+mock.inner_ec).end(), 1, 2000)
                        End If
                    End Try
                    assertion.reference_equal(+vr, sentinel_bytes)
                    assertion.equal(+tr, -64L)

                    Dim ss As New signal_event()
                    Dim sg As New signal_event()
                    Dim sd As New signal_event()
                    mock.block_step = step_idx
                    mock.wrap_nested = nested
                    mock.started = ss
                    mock.gate = sg
                    mock.done = sd
                    mock.inner_ec.clear()
                    mock.call_count.exchange(0)
                    Dim br As New ref(Of Boolean)(False)
                    Dim sec As event_comb = kv.seek(k, br)
                    Try
                        assert_begin(sec)
                        assertion.is_true(ss.wait(2000))
                        If Not nested Then
                            assertion.is_true(sleep_wait_until(Function() (+mock.inner_ec).pending(), 1, 2000))
                        End If
                        If use_timeout Then
                            sec.cancellation_control.timeout(30)
                        Else
                            sec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() sec.end(), 1, 2000)) Then
                            assertion.is_false(sec.end_result())
                        End If
                        If Not nested Then
                            If assertion.is_true(sleep_wait_until(Function() (+mock.inner_ec).end(), 1, 2000)) Then
                                assertion.is_false((+mock.inner_ec).end_result())
                            End If
                            assertion.equal(+mock.call_count, step_idx + 1)
                        End If
                    Finally
                        sg.mark()
                        If nested Then
                            assertion.is_true(sd.wait(5000))
                            sleep(20)
                        ElseIf Not (+mock.inner_ec) Is Nothing Then
                            sleep_wait_until(Function() (+mock.inner_ec).end(), 1, 2000)
                        End If
                    End Try
                    assertion.is_false(+br)
                Next
            Next
        Next

        mock.block_step = -1
        mock.wrap_nested = False
        mock.call_count.exchange(0)
        Dim ok_v As New ref(Of Byte())(sentinel_bytes)
        Dim ok_t As New ref(Of Int64)(-64L)
        assertion.is_true(async_sync(kv.read(k, ok_v, ok_t)))
        assertion.array_equal(+ok_v, New Byte() {1, 2, 3})
        assertion.equal(+ok_t, 456L)

        mock.call_count.exchange(0)
        Dim ok_b As New ref(Of Boolean)(False)
        assertion.is_true(async_sync(kv.seek(k, ok_b)))
        assertion.is_true(+ok_b)
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
