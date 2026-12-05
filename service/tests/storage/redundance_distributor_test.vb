
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.device
Imports osi.service.storage

Public Class redundance_distributor_case3_test
    Inherits redundance_distributor_test

    Public Sub New()
        MyBase.New(New fast_istrkeyvt_case3())
    End Sub
End Class

Public Class redundance_distributor_test
    Inherits istrkeyvt_case

    Private ReadOnly istrkeyvt1_name As String
    Private ReadOnly istrkeyvt2_name As String

    ' TODO: Reduce memory usage of redundance_distributor_test.
    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
        istrkeyvt1_name = guid_str()
        istrkeyvt2_name = guid_str()
    End Sub

    Public Sub New()
        Me.New(New fast_istrkeyvt_case2())
    End Sub

    Private Function register_istrkeyvt(ByVal n As String, ByVal broken As Boolean) As Boolean
        Dim i As istrkeyvt = memory.ctor()
        Return assertion.is_not_null(i) AndAlso
               assertion.is_true(manager.register(n, If(broken, New broken_istrkeyvt(i), i)))
    End Function

    Protected Overrides Function clean_up(ByVal i As istrkeyvt) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  assertion.is_true(manager.erase(istrkeyvt1_name, [default](Of istrkeyvt).null))
                                  assertion.is_true(manager.erase(istrkeyvt2_name, [default](Of istrkeyvt).null))
                                  ec = MyBase.clean_up(i)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        If register_istrkeyvt(istrkeyvt1_name, False) AndAlso
           register_istrkeyvt(istrkeyvt2_name, True) Then
            Return redundance_distributor.ctor(istrkeyvt1_name, istrkeyvt2_name)
        Else
            Return Nothing
        End If
    End Function
End Class

<test>
Public NotInheritable Class redundance_distributor_list_test
    Private NotInheritable Class failing_list_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt

        Public Sub New(ByVal impl As istrkeyvt)
            Me.impl = impl
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return New event_comb(Function() As Boolean
                                      Return False
                                  End Function)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return impl.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return impl.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    Private NotInheritable Class fixed_sizeof_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Private ReadOnly size_value As Int64

        Public Sub New(ByVal impl As istrkeyvt, ByVal size_value As Int64)
            Me.impl = impl
            Me.size_value = size_value
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return impl.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return impl.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return sync_async(Sub()
                                  result.set(size_value)
                              End Sub)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    Private NotInheritable Class blocking_modify_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Private ReadOnly modify_started As signal_event
        Private ReadOnly allow_modify As signal_event

        Public Sub New(ByVal impl As istrkeyvt,
                       ByVal modify_started As signal_event,
                       ByVal allow_modify As signal_event)
            Me.impl = impl
            Me.modify_started = modify_started
            Me.allow_modify = allow_modify
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return impl.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      modify_started.mark()
                                      Return waitfor(allow_modify) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      ec = impl.modify(key, value, ts, result)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return ec.end_result() AndAlso
                                             goto_end()
                                  End Function)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return impl.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub list_succeeds_when_node_zero_fails()
        Dim s0 As istrkeyvt = New failing_list_istrkeyvt(memory.ctor())
        Dim s1 As istrkeyvt = memory.ctor()
        Dim s2 As istrkeyvt = memory.ctor()
        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync(s1.modify("k1", {1}, 1, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(s1.modify("k2", {2}, 1, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(s2.modify("k2", {2}, 1, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(s2.modify("k3", {3}, 1, ok)))
        assertion.is_true(+ok)

        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s0, "n0"),
                                  pair.emplace_of(s1, "n1"),
                                  pair.emplace_of(s2, "n2"))))
        Dim keys As New ref(Of vector(Of String))()
        assertion.is_true(async_sync(d.list(keys)))
        assertion.is_not_null(+keys)
        assertion.equal((+keys).size(), CUInt(3))
        Dim s As New unordered_set(Of String)()
        For i As UInt32 = 0 To (+keys).size() - uint32_1
            s.emplace((+keys)(i))
        Next
        assertion.is_true(s.find("k1") <> s.end())
        assertion.is_true(s.find("k2") <> s.end())
        assertion.is_true(s.find("k3") <> s.end())
        assertion.is_true(async_sync(d.stop()))
    End Sub

    <test>
    Private Shared Sub create_resolves_via_constructor()
        Dim n1 As String = guid_str()
        Dim n2 As String = guid_str()
        assertion.is_true(manager.register(n1, memory.ctor()))
        assertion.is_true(manager.register(n2, memory.ctor()))
        Try
            For Each args As String In {strcat("--type=redundance-distributor ", n1, " ", n2),
                                        strcat("--type=redundance-distributor --verify-rate=500 ", n1, " ", n2)}
                Dim d As istrkeyvt = Nothing
                assertion.is_true(constructor.resolve(New var(args), d))
                assertion.is_not_null(d)
                Dim ok As New ref(Of Boolean)()
                assertion.is_true(async_sync(d.modify("k", {1, 2, 3}, 10, ok)))
                assertion.is_true(+ok)
                Dim val As New ref(Of Byte())()
                Dim ts As New ref(Of Int64)()
                assertion.is_true(async_sync(d.read("k", val, ts)))
                assertion.array_equal(+val, New Byte() {1, 2, 3})
                assertion.equal(+ts, 10L)
                assertion.is_true(async_sync(d.stop()))
            Next
        Finally
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n2, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub sizeof_returns_false_when_all_nodes_return_invalid_size()
        Dim s0 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -2L)
        Dim s1 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -5L)
        Dim d_invalid As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s0, "n0"),
                                  pair.emplace_of(s1, "n1"))))
        Try
            Dim sz As New ref(Of Int64)(99L)
            assertion.is_false(async_sync(d_invalid.sizeof("k", sz)))
            assertion.equal(+sz, 99L)
        Finally
            assertion.is_true(async_sync(d_invalid.stop()))
        End Try

        Dim s2 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -2L)
        Dim s3 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), CLng(npos))
        Dim d_missing As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s2, "n2"),
                                  pair.emplace_of(s3, "n3"))))
        Try
            Dim sz As New ref(Of Int64)(99L)
            assertion.is_true(async_sync(d_missing.sizeof("k", sz)))
            assertion.equal(+sz, CLng(npos))
        Finally
            assertion.is_true(async_sync(d_missing.stop()))
        End Try

        Dim s4 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -2L)
        Dim s5 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), 5L)
        Dim d_valid As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s4, "n4"),
                                  pair.emplace_of(s5, "n5"))))
        Try
            Dim sz As New ref(Of Int64)(99L)
            assertion.is_true(async_sync(d_valid.sizeof("k", sz)))
            assertion.equal(+sz, 5L)
        Finally
            assertion.is_true(async_sync(d_valid.stop()))
        End Try
    End Sub

    <test>
    Private Shared Sub stop_wakes_idle_syncqueue_and_awaits_in_flight_sync()
        Dim idle As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(memory.ctor(), "i0"),
                                  pair.emplace_of(memory.ctor(), "i1"))))
        Dim start_ms As Int64 = nowadays.milliseconds()
        assertion.is_true(async_sync(idle.stop(), seconds_to_milliseconds(5)))
        assertion.less(nowadays.milliseconds() - start_ms, 500L)
        assertion.is_false(async_sync(idle.stop(), seconds_to_milliseconds(5)))

        Dim s0 As istrkeyvt = memory.ctor()
        Dim s1_inner As istrkeyvt = memory.ctor()
        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync(s0.modify("k", {1, 2, 3}, 10L, ok)))
        assertion.is_true(+ok)

        Dim modify_started As New signal_event()
        Dim allow_modify As New signal_event()
        Dim s1 As istrkeyvt = New blocking_modify_istrkeyvt(s1_inner, modify_started, allow_modify)
        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s0, "n0"),
                                  pair.emplace_of(s1, "n1"))))
        Dim val As New ref(Of Byte())()
        Dim ts As New ref(Of Int64)()
        assertion.is_true(async_sync(d.read("k", val, ts)))
        assertion.array_equal(+val, New Byte() {1, 2, 3})
        assertion.equal(+ts, 10L)

        assertion.is_true(timeslice_sleep_wait_until(Function() modify_started.marked(), seconds_to_milliseconds(10)))
        Dim stop_ec As event_comb = d.stop()
        assert_begin(stop_ec)
        sleep(50)
        assertion.is_false(stop_ec.end())

        allow_modify.mark()
        If assertion.is_true(timeslice_sleep_wait_until(Function() stop_ec.end(), seconds_to_milliseconds(10))) Then
            assertion.is_true(stop_ec.end_result())
        End If
        assertion.is_false(async_sync(d.stop(), seconds_to_milliseconds(5)))

        Dim synced_val As New ref(Of Byte())()
        Dim synced_ts As New ref(Of Int64)()
        assertion.is_true(async_sync(s1_inner.read("k", synced_val, synced_ts)))
        assertion.array_equal(+synced_val, New Byte() {1, 2, 3})
        assertion.equal(+synced_ts, 10L)
    End Sub

    Private NotInheritable Class stub_stats_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Private ReadOnly succeed As Boolean
        Private ReadOnly value As Int64

        Public Sub New(ByVal impl As istrkeyvt, ByVal succeed As Boolean, ByVal value As Int64)
            Me.impl = impl
            Me.succeed = succeed
            Me.value = value
        End Sub

        Private Function respond(ByVal result As ref(Of Int64)) As event_comb
            Return sync_async(Function() As Boolean
                                  If Not succeed Then
                                      Return False
                                  End If
                                  result.set(value)
                                  Return True
                              End Function)
        End Function

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return respond(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return respond(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return impl.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return impl.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return impl.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return respond(result)
        End Function
    End Class

    Private Shared Sub verify_stat(ByVal s0_ok As Boolean,
                                   ByVal s0_val As Int64,
                                   ByVal s1_ok As Boolean,
                                   ByVal s1_val As Int64,
                                   ByVal op As Func(Of istrkeyvt, ref(Of Int64), event_comb),
                                   ByVal expect_ok As Boolean,
                                   ByVal expected As Int64)
        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(DirectCast(New stub_stats_istrkeyvt(memory.ctor(), s0_ok, s0_val), istrkeyvt), "n0"),
                                  pair.emplace_of(DirectCast(New stub_stats_istrkeyvt(memory.ctor(), s1_ok, s1_val), istrkeyvt), "n1"))))
        Try
            Dim r As New ref(Of Int64)(77L)
            If expect_ok Then
                assertion.is_true(async_sync(op(d, r)))
                assertion.equal(+r, expected)
            Else
                assertion.is_false(async_sync(op(d, r)))
                assertion.equal(+r, 77L)
            End If
        Finally
            assertion.is_true(async_sync(d.stop()))
        End Try
    End Sub

    <test>
    Private Shared Sub capacity_keycount_and_valuesize_handle_npos_and_invalid_values()
        Dim cap_op As Func(Of istrkeyvt, ref(Of Int64), event_comb) = Function(x, y) x.capacity(y)
        verify_stat(True, 100L, True, CLng(npos), cap_op, True, 100L)
        verify_stat(True, CLng(npos), True, 100L, cap_op, True, 100L)
        verify_stat(True, 100L, True, 50L, cap_op, True, 50L)
        verify_stat(True, 0L, True, CLng(npos), cap_op, True, 0L)
        verify_stat(True, CLng(npos), True, CLng(npos), cap_op, True, CLng(npos))
        verify_stat(True, -2L, True, CLng(npos), cap_op, True, CLng(npos))
        verify_stat(False, 0L, True, CLng(npos), cap_op, True, CLng(npos))
        verify_stat(True, -2L, True, -5L, cap_op, False, 0L)
        verify_stat(False, 0L, False, 0L, cap_op, False, 0L)

        For Each max_op As Func(Of istrkeyvt, ref(Of Int64), event_comb) In
                New Func(Of istrkeyvt, ref(Of Int64), event_comb)() {Function(x, y) x.keycount(y),
                                                                     Function(x, y) x.valuesize(y)}
            verify_stat(True, CLng(npos), True, CLng(npos), max_op, True, CLng(npos))
            verify_stat(True, CLng(npos), True, 0L, max_op, True, 0L)
            verify_stat(False, 0L, True, 42L, max_op, True, 42L)
            verify_stat(True, -2L, False, 0L, max_op, False, 0L)
        Next
    End Sub

    Private NotInheritable Class toggleable_list_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Public ReadOnly fail_list As New atomic_int(1)

        Public Sub New(ByVal impl As istrkeyvt)
            Me.impl = impl
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            If (+fail_list) <> 0 Then
                Return New event_comb(Function() As Boolean
                                          Return False
                                      End Function)
            End If
            Return impl.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return impl.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return impl.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub list_queues_sync_when_node_fails_list()
        Dim m0 As istrkeyvt = memory.ctor()
        Dim m1 As istrkeyvt = memory.ctor()
        Dim m2 As istrkeyvt = memory.ctor()
        Dim wrapped2 As New toggleable_list_istrkeyvt(m2)
        Dim ok As New ref(Of Boolean)()
        Dim v1() As Byte = {1, 2, 3}
        Dim v2() As Byte = {4, 5}
        For Each node As istrkeyvt In {m0, m1}
            assertion.is_true(async_sync(node.modify("k1", v1, 100L, ok)))
            assertion.is_true(+ok)
            assertion.is_true(async_sync(node.modify("k2", v2, 100L, ok)))
            assertion.is_true(+ok)
        Next

        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(m0, "n0"),
                                  pair.emplace_of(m1, "n1"),
                                  pair.emplace_of(DirectCast(wrapped2, istrkeyvt), "n2"))))
        Try
            Dim listed As New ref(Of vector(Of String))()
            assertion.is_true(async_sync(d.list(listed)))
            assertion.is_not_null(+listed)
            assertion.equal((+listed).size(), CUInt(2))

            wrapped2.fail_list.exchange(0)
            Dim synced As Boolean = sleep_wait_until(
                Function() As Boolean
                    Dim s1 As New ref(Of Boolean)()
                    Dim s2 As New ref(Of Boolean)()
                    Return async_sync(m2.seek("k1", s1)) AndAlso (+s1) AndAlso
                           async_sync(m2.seek("k2", s2)) AndAlso (+s2)
                End Function,
                1,
                seconds_to_milliseconds(10))
            assertion.is_true(synced)

            Dim r1 As New ref(Of Byte())()
            Dim r2 As New ref(Of Byte())()
            Dim ts As New ref(Of Int64)()
            assertion.is_true(async_sync(m2.read("k1", r1, ts)))
            assertion.array_equal(+r1, v1)
            assertion.is_true(async_sync(m2.read("k2", r2, ts)))
            assertion.array_equal(+r2, v2)
        Finally
            assertion.is_true(async_sync(d.stop()))
        End Try
    End Sub

    <test>
    Private Shared Sub single_backend_supports_crud_and_metadata()
        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(memory.ctor(100), "n0"))))
        Try
            Dim cap As New ref(Of Int64)()
            assertion.is_true(async_sync(d.capacity(cap)))
            assertion.equal(+cap, 100L)

            Dim flag As New ref(Of Boolean)()
            assertion.is_true(async_sync(d.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.full(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(d.heartbeat()))

            Dim n As New ref(Of Int64)()
            assertion.is_true(async_sync(d.keycount(n)))
            assertion.equal(+n, 0L)
            assertion.is_true(async_sync(d.valuesize(n)))
            assertion.equal(+n, 0L)

            assertion.is_true(async_sync(d.modify("k1", {1, 2, 3}, 100L, flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.empty(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(d.seek("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.keycount(n)))
            assertion.equal(+n, 1L)
            assertion.is_true(async_sync(d.valuesize(n)))
            assertion.more(+n, 0L)
            assertion.is_true(async_sync(d.sizeof("k1", n)))
            assertion.equal(+n, 3L)

            Dim keys As New ref(Of vector(Of String))()
            assertion.is_true(async_sync(d.list(keys)))
            assertion.equal((+keys).size(), uint32_1)
            assertion.equal((+keys)(0), "k1")

            Dim val As New ref(Of Byte())()
            Dim ts As New ref(Of Int64)()
            assertion.is_true(async_sync(d.read("k1", val, ts)))
            assertion.array_equal(+val, New Byte() {1, 2, 3})
            assertion.equal(+ts, 100L)

            assertion.is_true(async_sync(d.delete("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.seek("k1", flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(d.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.retire()))
        Finally
            assertion.is_true(async_sync(d.stop()))
        End Try
    End Sub

    Private NotInheritable Class stub_syncqueue_distributor
        Implements iredundance_distributor

        Private ReadOnly w As key_locked_istrkeyvt = New key_locked_istrkeyvt(memory.ctor())
        Public ReadOnly exp As New ref(Of singleentry)()

        Public Function wrappered() As key_locked_istrkeyvt Implements iredundance_distributor.wrappered
            Return w
        End Function

        Public Function expired() As ref(Of singleentry) Implements iredundance_distributor.expired
            Return exp
        End Function

        Public Function read(ByVal key As String,
                             ByVal result As ref(Of Byte()),
                             ByVal ts As ref(Of Int64),
                             ByVal nodes_result As ref(Of Boolean())) As event_comb _
                            Implements iredundance_distributor.read
            Return sync_async(Sub()
                                  If Not result Is Nothing Then
                                      result.set(Nothing)
                                  End If
                                  If Not ts Is Nothing Then
                                      ts.set(npos)
                                  End If
                              End Sub)
        End Function

        Public Function modify(ByVal key As String,
                               ByVal value() As Byte,
                               ByVal ts As Int64,
                               ByVal excluded_nodes() As Boolean) As event_comb _
                              Implements iredundance_distributor.modify
            Return event_comb.succeeded()
        End Function
    End Class

    <test>
    Private Shared Sub syncqueue_clear_and_retire_cancel_do_not_deadlock()
        Dim stub As New stub_syncqueue_distributor()
        Dim sq As New syncqueue(stub)
        Try
            Dim sq_lock As ref(Of event_comb_lock) =
                DirectCast(GetType(syncqueue).GetField("sync_queue_lock",
                                                       BindingFlags.Instance Or BindingFlags.NonPublic).GetValue(sq),
                           ref(Of event_comb_lock))
            Dim entered As New signal_event()
            Dim release_hold As New signal_event()
            Dim hold_ec As event_comb = sq_lock.locked(Function() As event_comb
                                                           entered.mark()
                                                           Return New event_comb(Function() As Boolean
                                                                                     Return waitfor(release_hold) AndAlso
                                                                                            goto_end()
                                                                                 End Function)
                                                       End Function)
            Try
                assert_begin(hold_ec)
                assertion.is_true(entered.wait(5000))

                sq.push_to_prepare_sync_queue("k1")
                Dim clear_ec As event_comb = sq.clear()
                assert_begin(clear_ec)
                assertion.is_true(sleep_wait_until(Function() clear_ec.pending(), 1, 5000))
                clear_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() clear_ec.end(), 1, 5000))
                assertion.is_false(clear_ec.end_result())
            Finally
                release_hold.mark()
                assertion.is_true(sleep_wait_until(Function() hold_ec.end(), 1, 5000))
            End Try

            For i As Int32 = 0 To 15
                sq.push_to_prepare_sync_queue(strcat("k", i))
                Dim ec As event_comb = sq.clear()
                assert_begin(ec)
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
            Next

            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(sq.clear()))
            End Using
        Finally
            stub.exp.p.mark_in_use()
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(sq.stop()))
            End Using
        End Try

        Dim m0 As istrkeyvt = memory.ctor()
        Dim m1 As istrkeyvt = memory.ctor()
        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(m0, "n0"),
                                  pair.emplace_of(m1, "n1"))))
        Try
            Dim ok As New ref(Of Boolean)()
            For i As Int32 = 0 To 7
                assertion.is_true(async_sync(m0.modify(strcat("rk", i), New Byte() {CByte(i)}, 100L, ok)))
                assertion.is_true(+ok)
                Dim v As New ref(Of Byte())()
                Dim ts As New ref(Of Int64)()
                assertion.is_true(async_sync(d.read(strcat("rk", i), v, ts)))
                Dim retire_ec As event_comb = d.retire()
                assert_begin(retire_ec)
                retire_ec.cancel()
                assertion.is_true(sleep_wait_until(Function() retire_ec.end(), 1, 5000))
            Next
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(d.retire()))
            End Using
        Finally
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(d.stop()))
            End Using
        End Try
    End Sub

    Private NotInheritable Class delayed_read_list_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Public wrap_nested As Boolean
        Public read_started As signal_event
        Public allow_read As signal_event
        Public read_done As signal_event
        Public ReadOnly read_inner_ec As New ref(Of event_comb)()
        Public list_started As signal_event
        Public allow_list As signal_event
        Public list_done As signal_event
        Public ReadOnly list_inner_ec As New ref(Of event_comb)()
        Public modify_started As signal_event
        Public allow_modify As signal_event
        Public ReadOnly modify_inner_ec As New ref(Of event_comb)()
        Public retire_started As signal_event
        Public allow_retire As signal_event
        Public ReadOnly retire_inner_ec As New ref(Of event_comb)()

        Public Sub New(ByVal impl As istrkeyvt)
            Me.impl = impl
        End Sub

        Private Function delay_op(ByVal started As signal_event,
                                  ByVal allow As signal_event,
                                  ByVal done As signal_event,
                                  ByVal tracker As ref(Of event_comb),
                                  ByVal run_inner As Func(Of event_comb)) As event_comb
            If allow Is Nothing Then
                Return run_inner()
            End If
            Dim ec As event_comb = Nothing
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not started Is Nothing Then
                                               started.mark()
                                           End If
                                           Return waitfor(allow) AndAlso goto_next()
                                       End Function,
                                       Function() As Boolean
                                           ec = run_inner()
                                           Return waitfor(ec) AndAlso goto_next()
                                       End Function,
                                       Function() As Boolean
                                           If Not done Is Nothing Then
                                               done.mark()
                                           End If
                                           Return ec.end_result() AndAlso goto_end()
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

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return delay_op(list_started, allow_list, list_done, list_inner_ec, Function() impl.list(result))
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return delay_op(modify_started, allow_modify, Nothing, modify_inner_ec,
                            Function() impl.modify(key, value, ts, result))
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return delay_op(read_started, allow_read, read_done, read_inner_ec,
                            Function() impl.read(key, result, ts))
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return delay_op(retire_started, allow_retire, Nothing, retire_inner_ec, Function() impl.retire())
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return impl.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub cancelled_read_and_list_preserve_caller_sentinels()
        Dim m0 As istrkeyvt = memory.ctor()
        Dim m1 As istrkeyvt = memory.ctor()
        Dim ok As New ref(Of Boolean)()
        Dim stored() As Byte = {11, 22, 33}
        For Each node As istrkeyvt In {m0, m1}
            assertion.is_true(async_sync(node.modify("k1", stored, 555L, ok)))
            assertion.is_true(+ok)
            assertion.is_true(async_sync(node.modify("k2", New Byte() {44}, 666L, ok)))
            assertion.is_true(+ok)
        Next

        Dim b0 As New delayed_read_list_istrkeyvt(m0)
        Dim b1 As New delayed_read_list_istrkeyvt(m1)
        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(DirectCast(b0, istrkeyvt), "n0"),
                                  pair.emplace_of(DirectCast(b1, istrkeyvt), "n1"))))
        Dim raw_rd As istrkeyvt =
            DirectCast(GetType(key_locked_istrkeyvt).GetField("impl",
                                                              BindingFlags.Instance Or BindingFlags.NonPublic).GetValue(d),
                       istrkeyvt)
        Try
            Dim sentinel_val() As Byte = {99}
            Dim val_ref As New ref(Of Byte())(sentinel_val)
            Dim ts_ref As New ref(Of Int64)(987654L)
            For Each use_timeout As Boolean In New Boolean() {False, True}
                For Each nested As Boolean In New Boolean() {False, True}
                    Dim r_started0 As New signal_event()
                    Dim r_started1 As New signal_event()
                    Dim r_allow As New signal_event()
                    Dim r_done0 As New signal_event()
                    Dim r_done1 As New signal_event()
                    b0.wrap_nested = nested
                    b1.wrap_nested = nested
                    b0.read_started = r_started0
                    b0.allow_read = r_allow
                    b0.read_done = r_done0
                    b0.read_inner_ec.clear()
                    b1.read_started = r_started1
                    b1.allow_read = r_allow
                    b1.read_done = r_done1
                    b1.read_inner_ec.clear()
                    val_ref.set(sentinel_val)
                    ts_ref.set(987654L)
                    Dim read_ec As event_comb = raw_rd.read("k1", val_ref, ts_ref)
                    Try
                        assert_begin(read_ec)
                        assertion.is_true(r_started0.wait(5000))
                        assertion.is_true(r_started1.wait(5000))
                        If Not nested Then
                            assertion.is_true(sleep_wait_until(Function() (+b0.read_inner_ec).pending() AndAlso
                                                                          (+b1.read_inner_ec).pending(), 1, 2000))
                        End If
                        If use_timeout Then
                            read_ec.cancellation_control.timeout(30)
                        Else
                            read_ec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() read_ec.end(), 1, 5000)) Then
                            assertion.is_false(read_ec.end_result())
                        End If
                        If Not nested Then
                            If assertion.is_true(sleep_wait_until(Function() (+b0.read_inner_ec).end() AndAlso
                                                                             (+b1.read_inner_ec).end(), 1, 2000)) Then
                                assertion.is_false((+b0.read_inner_ec).end_result())
                                assertion.is_false((+b1.read_inner_ec).end_result())
                            End If
                        End If
                    Finally
                        r_allow.mark()
                        If nested Then
                            assertion.is_true(r_done0.wait(5000))
                            assertion.is_true(r_done1.wait(5000))
                            sleep(30)
                        Else
                            If Not (+b0.read_inner_ec) Is Nothing Then
                                sleep_wait_until(Function() (+b0.read_inner_ec).end(), 1, 2000)
                            End If
                            If Not (+b1.read_inner_ec) Is Nothing Then
                                sleep_wait_until(Function() (+b1.read_inner_ec).end(), 1, 2000)
                            End If
                        End If
                    End Try
                    assertion.reference_equal(+val_ref, sentinel_val)
                    assertion.equal(+ts_ref, 987654L)
                Next
            Next
            b0.allow_read = Nothing
            b1.allow_read = Nothing
            b0.wrap_nested = False
            b1.wrap_nested = False

            assertion.is_true(async_sync(raw_rd.read("k1", val_ref, ts_ref)))
            assertion.array_equal(+val_ref, stored)
            assertion.equal(+ts_ref, 555L)

            Dim sentinel_list As vector(Of String) = vector.of("keep")
            Dim list_ref As New ref(Of vector(Of String))(sentinel_list)
            For Each use_timeout As Boolean In New Boolean() {False, True}
                For Each nested As Boolean In New Boolean() {False, True}
                    Dim l_started0 As New signal_event()
                    Dim l_started1 As New signal_event()
                    Dim l_allow As New signal_event()
                    Dim l_done0 As New signal_event()
                    Dim l_done1 As New signal_event()
                    b0.wrap_nested = nested
                    b1.wrap_nested = nested
                    b0.list_started = l_started0
                    b0.allow_list = l_allow
                    b0.list_done = l_done0
                    b0.list_inner_ec.clear()
                    b1.list_started = l_started1
                    b1.allow_list = l_allow
                    b1.list_done = l_done1
                    b1.list_inner_ec.clear()
                    list_ref.set(sentinel_list)
                    Dim list_ec As event_comb = d.list(list_ref)
                    Try
                        assert_begin(list_ec)
                        assertion.is_true(l_started0.wait(5000))
                        assertion.is_true(l_started1.wait(5000))
                        If Not nested Then
                            assertion.is_true(sleep_wait_until(Function() (+b0.list_inner_ec).pending() AndAlso
                                                                          (+b1.list_inner_ec).pending(), 1, 2000))
                        End If
                        If use_timeout Then
                            list_ec.cancellation_control.timeout(30)
                        Else
                            list_ec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() list_ec.end(), 1, 5000)) Then
                            assertion.is_false(list_ec.end_result())
                        End If
                        If Not nested Then
                            If assertion.is_true(sleep_wait_until(Function() (+b0.list_inner_ec).end() AndAlso
                                                                             (+b1.list_inner_ec).end(), 1, 2000)) Then
                                assertion.is_false((+b0.list_inner_ec).end_result())
                                assertion.is_false((+b1.list_inner_ec).end_result())
                            End If
                        End If
                    Finally
                        l_allow.mark()
                        If nested Then
                            assertion.is_true(l_done0.wait(5000))
                            assertion.is_true(l_done1.wait(5000))
                            sleep(30)
                        Else
                            If Not (+b0.list_inner_ec) Is Nothing Then
                                sleep_wait_until(Function() (+b0.list_inner_ec).end(), 1, 2000)
                            End If
                            If Not (+b1.list_inner_ec) Is Nothing Then
                                sleep_wait_until(Function() (+b1.list_inner_ec).end(), 1, 2000)
                            End If
                        End If
                    End Try
                    assertion.reference_equal(+list_ref, sentinel_list)
                Next
            Next
            b0.allow_list = Nothing
            b1.allow_list = Nothing
            b0.wrap_nested = False
            b1.wrap_nested = False

            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim m_started0 As New signal_event()
                Dim m_started1 As New signal_event()
                Dim m_allow As New signal_event()
                b0.modify_started = m_started0
                b0.allow_modify = m_allow
                b0.modify_inner_ec.clear()
                b1.modify_started = m_started1
                b1.allow_modify = m_allow
                b1.modify_inner_ec.clear()
                Dim mod_ec As event_comb = DirectCast(raw_rd, iredundance_distributor).modify(
                    "k1", New Byte() {77}, 999L, New Boolean() {False, False})
                Try
                    assert_begin(mod_ec)
                    assertion.is_true(m_started0.wait(5000))
                    assertion.is_true(m_started1.wait(5000))
                    assertion.is_true(sleep_wait_until(Function() (+b0.modify_inner_ec).pending() AndAlso
                                                                  (+b1.modify_inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        mod_ec.cancellation_control.timeout(30)
                    Else
                        mod_ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() mod_ec.end(), 1, 5000)) Then
                        assertion.is_false(mod_ec.end_result())
                    End If
                    If assertion.is_true(sleep_wait_until(Function() (+b0.modify_inner_ec).end() AndAlso
                                                                     (+b1.modify_inner_ec).end(), 1, 2000)) Then
                        assertion.is_false((+b0.modify_inner_ec).end_result())
                        assertion.is_false((+b1.modify_inner_ec).end_result())
                    End If
                Finally
                    m_allow.mark()
                    If Not (+b0.modify_inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+b0.modify_inner_ec).end(), 1, 2000)
                    End If
                    If Not (+b1.modify_inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+b1.modify_inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
            b0.allow_modify = Nothing
            b1.allow_modify = Nothing

            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim t_started0 As New signal_event()
                Dim t_started1 As New signal_event()
                Dim t_allow As New signal_event()
                b0.retire_started = t_started0
                b0.allow_retire = t_allow
                b0.retire_inner_ec.clear()
                b1.retire_started = t_started1
                b1.allow_retire = t_allow
                b1.retire_inner_ec.clear()
                Dim ret_ec As event_comb = d.retire()
                Try
                    assert_begin(ret_ec)
                    assertion.is_true(t_started0.wait(5000))
                    assertion.is_true(t_started1.wait(5000))
                    assertion.is_true(sleep_wait_until(Function() (+b0.retire_inner_ec).pending() AndAlso
                                                                  (+b1.retire_inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ret_ec.cancellation_control.timeout(30)
                    Else
                        ret_ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ret_ec.end(), 1, 5000)) Then
                        assertion.is_false(ret_ec.end_result())
                    End If
                    If assertion.is_true(sleep_wait_until(Function() (+b0.retire_inner_ec).end() AndAlso
                                                                     (+b1.retire_inner_ec).end(), 1, 2000)) Then
                        assertion.is_false((+b0.retire_inner_ec).end_result())
                        assertion.is_false((+b1.retire_inner_ec).end_result())
                    End If
                Finally
                    t_allow.mark()
                    If Not (+b0.retire_inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+b0.retire_inner_ec).end(), 1, 2000)
                    End If
                    If Not (+b1.retire_inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+b1.retire_inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
            b0.allow_retire = Nothing
            b1.allow_retire = Nothing

            Dim cancelled_lists As New vector(Of ref(Of vector(Of String)))()
            For i As Int32 = 0 To 15
                Dim lr As New ref(Of vector(Of String))(sentinel_list)
                Dim ec As event_comb = d.list(lr)
                assert_begin(ec)
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                If Not ec.end_result() Then
                    assertion.reference_equal(+lr, sentinel_list)
                    cancelled_lists.emplace_back(lr)
                End If
            Next
            sleep(50)
            For i As Int32 = 0 To CInt(cancelled_lists.size()) - 1
                assertion.reference_equal(+(cancelled_lists(CUInt(i))), sentinel_list)
            Next

            assertion.is_true(async_sync(d.list(list_ref)))
            assertion.equal((+list_ref).size(), uint32_2)
        Finally
            assertion.is_true(async_sync(d.stop()))
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
