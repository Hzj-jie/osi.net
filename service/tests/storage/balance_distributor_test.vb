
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
Imports osi.service.device
Imports osi.service.storage

Public NotInheritable Class balance_distributor_test
    Inherits istrkeyvt_case

    Private Const strkeyvt_count As Int32 = 4
    Private ReadOnly istrkeyvt_name_base As String

    Public Sub New()
        MyBase.New(New istrkeyvt_case(Of _2, _2, _8, _1024, _1024, _false)())
        istrkeyvt_name_base = guid_str()
    End Sub

    Private Function istrkeyvt_name(ByVal i As Int32) As String
        Return strcat(istrkeyvt_name_base, i)
    End Function

    Protected Overrides Function create_istrkeyvt(ByVal p As ref(Of istrkeyvt)) As event_comb
        Dim ecs() As event_comb = Nothing
        Dim fs() As ref(Of istrkeyvt) = Nothing
        Return New event_comb(Function() As Boolean
                                  ReDim ecs(strkeyvt_count - 1)
                                  ReDim fs(strkeyvt_count - 1)
                                  For i As Int32 = 0 To strkeyvt_count - 1
                                      fs(i) = New ref(Of istrkeyvt)()
                                      ecs(i) = fces.memory_fces(fs(i))
                                  Next
                                  Return waitfor(ecs) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ecs.end_result()) Then
                                      Dim names() As String = Nothing
                                      ReDim names(strkeyvt_count - 1)
                                      For i As Int32 = 0 To strkeyvt_count - 1
                                          names(i) = istrkeyvt_name(i)
                                          assertion.is_true(manager.register(names(i), +(fs(i))))
                                      Next
                                      Return eva(p, New balance_distributor(names, 50)) AndAlso
                                             goto_end()
                                  Else
                                      Return False
                                  End If
                              End Function)
    End Function

    Protected Overrides Function clean_up() As event_comb
        Return sync_async(Sub()
                              For i As Int32 = 0 To strkeyvt_count - 1
                                  assertion.is_true(manager.erase(istrkeyvt_name(i), [default](Of istrkeyvt).null))
                              Next
                          End Sub)
    End Function
End Class

<test>
Public NotInheritable Class balance_distributor_behavior_test
    <test>
    Private Shared Sub missing_key_read_sizeof_and_unlimited_capacity()
        Dim n0 As String = guid_str()
        Dim n1 As String = guid_str()
        Dim s0 As istrkeyvt = adapt(New memory())
        Dim s1 As istrkeyvt = adapt(New memory())
        assertion.is_true(manager.register(n0, s0))
        assertion.is_true(manager.register(n1, s1))
        Dim bd As New balance_distributor(New String() {n0, n1}, 20)
        Try
            Dim read_val As New ref(Of Byte())(New Byte() {1, 2})
            Dim read_ts As New ref(Of Int64)(12345)
            assertion.is_true(async_sync(bd.read("missing", read_val, read_ts)))
            assertion.is_null(+read_val)
            assertion.equal(+read_ts, CLng(npos))

            Dim sz As New ref(Of Int64)(999)
            assertion.is_true(async_sync(bd.sizeof("missing", sz)))
            assertion.equal(+sz, CLng(npos))

            ' Write immediately after construction before background update_capacity completes.
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(bd.unique_write("k1", New Byte() {10, 20}, 777, ok)))
            assertion.is_true(+ok)

            assertion.is_true(async_sync(bd.read("k1", read_val, read_ts)))
            assertion.array_equal(+read_val, New Byte() {10, 20})
            assertion.equal(+read_ts, 777L)
            assertion.is_true(async_sync(bd.sizeof("k1", sz)))
            assertion.equal(+sz, 2L)

            ' Allow update_capacity to observe npos (unlimited) capacity and ensure writes still succeed.
            sleep(80)
            assertion.is_true(async_sync(bd.unique_write("k2", New Byte() {30}, 888, ok)))
            assertion.is_true(+ok)
        Finally
            assertion.is_true(async_sync(bd.stop()))
            assertion.is_true(manager.erase(n0, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub prefers_higher_capacity_shard()
        Dim n0 As String = guid_str()
        Dim n1 As String = guid_str()
        Dim s0 As istrkeyvt = adapt(New memory(10))
        Dim s1 As istrkeyvt = adapt(New memory(1000))
        assertion.is_true(manager.register(n0, s0))
        assertion.is_true(manager.register(n1, s1))
        Dim bd As New balance_distributor(New String() {n0, n1}, 20)
        Try
            sleep(80)
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(bd.unique_write("hi", New Byte() {1, 2, 3}, 100, ok)))
            assertion.is_true(+ok)

            Dim exists0 As New ref(Of Boolean)()
            Dim exists1 As New ref(Of Boolean)()
            assertion.is_true(async_sync(s0.seek("hi", exists0)))
            assertion.is_true(async_sync(s1.seek("hi", exists1)))
            assertion.is_false(+exists0)
            assertion.is_true(+exists1)
        Finally
            assertion.is_true(async_sync(bd.stop()))
            assertion.is_true(manager.erase(n0, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub failing_backend_seek_propagates_failure_across_ops()
        Dim n0 As String = guid_str()
        Dim n1 As String = guid_str()
        Dim s0 As istrkeyvt = adapt(New memory())
        Dim s1_inner As istrkeyvt = adapt(New memory())
        Dim seed_ok As New ref(Of Boolean)()
        assertion.is_true(async_sync(s1_inner.modify("k_existing", New Byte() {7, 8}, 100, seed_ok)))
        assertion.is_true(+seed_ok)
        Dim s1 As istrkeyvt = New disable_istrkeyvt(False, False, False, False, False, False, False, False,
                                                    False, False, False, True, False, False, False, False,
                                                    s1_inner)
        assertion.is_true(manager.register(n0, s0))
        assertion.is_true(manager.register(n1, s1))
        Dim bd As New balance_distributor(New String() {n0, n1}, 20)
        Try
            For Each k As String In {"k_existing", "k_missing"}
                Dim val As New ref(Of Byte())()
                Dim ts As New ref(Of Int64)()
                assertion.is_false(async_sync(bd.read(k, val, ts)), k)

                Dim exists As New ref(Of Boolean)()
                assertion.is_false(async_sync(bd.seek(k, exists)), k)

                Dim sz As New ref(Of Int64)()
                assertion.is_false(async_sync(bd.sizeof(k, sz)), k)

                Dim ok As New ref(Of Boolean)()
                assertion.is_false(async_sync(bd.modify(k, New Byte() {1, 2}, 200, ok)), k)
                assertion.is_false(async_sync(bd.append(k, New Byte() {3, 4}, 201, ok)), k)
                assertion.is_false(async_sync(bd.unique_write(k, New Byte() {5, 6}, 202, ok)), k)
            Next

            Dim dup As New ref(Of Boolean)()
            assertion.is_true(async_sync(s0.seek("k_existing", dup)))
            assertion.is_false(+dup)
            assertion.is_true(async_sync(s0.seek("k_missing", dup)))
            assertion.is_false(+dup)
        Finally
            assertion.is_true(async_sync(bd.stop()))
            assertion.is_true(manager.erase(n0, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub single_backend_supports_crud_and_metadata()
        Dim bd As New balance_distributor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(memory.ctor(100), "s0"))),
            20)
        Try
            Dim cap As New ref(Of Int64)()
            assertion.is_true(async_sync(bd.capacity(cap)))
            assertion.equal(+cap, 100L)

            Dim flag As New ref(Of Boolean)()
            assertion.is_true(async_sync(bd.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.full(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(bd.heartbeat()))

            Dim n As New ref(Of Int64)()
            assertion.is_true(async_sync(bd.keycount(n)))
            assertion.equal(+n, 0L)
            assertion.is_true(async_sync(bd.valuesize(n)))
            assertion.equal(+n, 0L)

            assertion.is_true(async_sync(bd.modify("k1", {1, 2, 3}, 100L, flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.empty(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(bd.seek("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.keycount(n)))
            assertion.equal(+n, 1L)
            assertion.is_true(async_sync(bd.valuesize(n)))
            assertion.more(+n, 0L)
            assertion.is_true(async_sync(bd.sizeof("k1", n)))
            assertion.equal(+n, 3L)

            Dim keys As New ref(Of vector(Of String))()
            assertion.is_true(async_sync(bd.list(keys)))
            assertion.equal((+keys).size(), uint32_1)
            assertion.equal((+keys)(0), "k1")

            Dim val As New ref(Of Byte())()
            Dim ts As New ref(Of Int64)()
            assertion.is_true(async_sync(bd.read("k1", val, ts)))
            assertion.array_equal(+val, New Byte() {1, 2, 3})
            assertion.equal(+ts, 100L)

            assertion.is_true(async_sync(bd.delete("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.seek("k1", flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(bd.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.retire()))
        Finally
            assertion.is_true(async_sync(bd.stop()))
        End Try
    End Sub

    Private NotInheritable Class blocking_capacity_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Private ReadOnly capacity_started As signal_event
        Private ReadOnly allow_capacity As signal_event
        Public ReadOnly calls As New atomic_int()
        Public ReadOnly completed As New atomic_int()

        Public Sub New(ByVal impl As istrkeyvt,
                       Optional ByVal capacity_started As signal_event = Nothing,
                       Optional ByVal allow_capacity As signal_event = Nothing)
            Me.impl = impl
            Me.capacity_started = capacity_started
            Me.allow_capacity = allow_capacity
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      calls.increment()
                                      If Not capacity_started Is Nothing Then
                                          capacity_started.mark()
                                      End If
                                      If Not allow_capacity Is Nothing Then
                                          Return waitfor(allow_capacity) AndAlso
                                                 goto_next()
                                      End If
                                      Return goto_next()
                                  End Function,
                                  Function() As Boolean
                                      ec = impl.capacity(result)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      completed.increment()
                                      Return ec.end_result() AndAlso
                                             goto_end()
                                  End Function)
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
    Private Shared Sub stop_wakes_idle_and_is_idempotent()
        Dim s0 As New blocking_capacity_istrkeyvt(memory.ctor())
        Dim s1 As New blocking_capacity_istrkeyvt(memory.ctor())
        Dim bd As New balance_distributor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(DirectCast(s0, istrkeyvt), "s0"),
                                  pair.emplace_of(DirectCast(s1, istrkeyvt), "s1"))),
            CInt(minutes_to_milliseconds(60)))
        assertion.is_true(sleep_wait_until(Function() +s0.completed >= 1 AndAlso +s1.completed >= 1, 1, 5000))
        sleep(20)
        Using assertion.timelimited_operation(0, 1000)
            assertion.is_true(async_sync(bd.stop()))
        End Using
        assertion.is_false(async_sync(bd.stop()))
    End Sub

    <test>
    Private Shared Sub stop_awaits_inflight_capacity_and_stops_further_calls()
        Dim started As New signal_event()
        Dim allow As New signal_event()
        Dim s0 As New blocking_capacity_istrkeyvt(memory.ctor(), started, allow)
        Dim bd As New balance_distributor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(DirectCast(s0, istrkeyvt), "s0"))),
            10)
        assertion.is_true(sleep_wait_until(Function() +s0.calls >= 1 AndAlso started.marked(), 1, 5000))
        Dim stop_ec As event_comb = bd.stop()
        assert_begin(stop_ec)
        sleep(50)
        assertion.is_false(stop_ec.end())
        allow.mark()
        assertion.is_true(sleep_wait_until(Function() stop_ec.end(), 1, 2000))
        assertion.is_true(stop_ec.end_result())
        Dim calls_after_stop As Int32 = +s0.calls
        assertion.equal(calls_after_stop, 1)
        sleep(60)
        assertion.equal(+s0.calls, calls_after_stop)
        assertion.is_false(async_sync(bd.stop()))
    End Sub

    Private NotInheritable Class controllable_backend_istrkeyvt
        Implements istrkeyvt

        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public fail_op As Boolean
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public ReadOnly capacity_completed As New atomic_int()

        Private Function run_op(ByVal mutate As Action) As event_comb
            Dim s As signal_event = started
            Dim a As signal_event = allow
            Dim d As signal_event = done
            Dim should_fail As Boolean = fail_op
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
                                           mutate()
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

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return sync_async(Sub()
                                  eva(result, 1024L)
                                  capacity_completed.increment()
                              End Sub)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return sync_async(Sub() eva(result, True))
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return sync_async(Sub() eva(result, False))
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return sync_async(Sub() eva(result, False))
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return event_comb.succeeded()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return sync_async(Sub() eva(result, 1L))
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return sync_async(Sub() eva(result, vector.of("k")))
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return run_op(Sub()
                              eva(result, New Byte() {3, 4})
                              eva(ts, 777L)
                          End Sub)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return sync_async(Sub() eva(result, True))
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return run_op(Sub() eva(result, 88L))
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return event_comb.succeeded()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return run_op(Sub() eva(result, True))
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return sync_async(Sub() eva(result, 2L))
        End Function
    End Class

    Private Shared Sub verify_staged_op(ByVal backend As controllable_backend_istrkeyvt,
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
    Private Shared Sub key_ops_stage_output_refs_on_failure_and_cancel()
        Dim backend As New controllable_backend_istrkeyvt()
        Dim bd As New balance_distributor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(DirectCast(backend, istrkeyvt), "b0"))),
            CInt(minutes_to_milliseconds(60)))
        Try
            assertion.is_true(sleep_wait_until(Function() +backend.capacity_completed >= 1, 1, 5000))
            Dim br As New ref(Of Boolean)()
            Dim sentinel_bytes() As Byte = {9}
            Dim vr As New ref(Of Byte())()
            Dim tr As New ref(Of Int64)()
            Dim sr As New ref(Of Int64)()

            verify_staged_op(backend,
                             Function() bd.append("k", New Byte() {1}, 10L, br),
                             Sub() br.set(False),
                             Sub() assertion.is_false(+br),
                             Sub() assertion.is_true(+br))
            verify_staged_op(backend,
                             Function() bd.modify("k", New Byte() {1}, 10L, br),
                             Sub() br.set(False),
                             Sub() assertion.is_false(+br),
                             Sub() assertion.is_true(+br))
            verify_staged_op(backend,
                             Function() bd.unique_write("k", New Byte() {1}, 10L, br),
                             Sub() br.set(False),
                             Sub() assertion.is_false(+br),
                             Sub() assertion.is_true(+br))
            verify_staged_op(backend,
                             Function() bd.read("k", vr, tr),
                             Sub()
                                 vr.set(sentinel_bytes)
                                 tr.set(-55L)
                             End Sub,
                             Sub()
                                 assertion.reference_equal(+vr, sentinel_bytes)
                                 assertion.equal(+tr, -55L)
                             End Sub,
                             Sub()
                                 assertion.array_equal(+vr, New Byte() {3, 4})
                                 assertion.equal(+tr, 777L)
                             End Sub)
            verify_staged_op(backend,
                             Function() bd.sizeof("k", sr),
                             Sub() sr.set(-66L),
                             Sub() assertion.equal(+sr, -66L),
                             Sub() assertion.equal(+sr, 88L))
        Finally
            assertion.is_true(async_sync(bd.stop()))
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private NotInheritable Class seek_controllable_istrkeyvt
        Implements istrkeyvt

        Public started As signal_event
        Public allow As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public fail_seek As Boolean
        Public seek_value As Boolean
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public ReadOnly step1_calls As New atomic_int()
        Public ReadOnly capacity_completed As New atomic_int()

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            step1_calls.increment()
            Return event_comb.failed()
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return sync_async(Sub()
                                  eva(result, 1024L)
                                  capacity_completed.increment()
                              End Sub)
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
            step1_calls.increment()
            Return event_comb.failed()
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return event_comb.succeeded()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Dim s As signal_event = started
            Dim a As signal_event = allow
            Dim d As signal_event = done
            Dim f As Boolean = fail_seek
            Dim v As Boolean = seek_value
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
                                           eva(result, v)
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
    Private Shared Sub seek_preserves_sentinel_on_failure_and_cancel_and_reports_hit_and_miss()
        Dim backend As New seek_controllable_istrkeyvt()
        Dim bd As New balance_distributor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(DirectCast(backend, istrkeyvt), "s0"))),
            CInt(minutes_to_milliseconds(60)))
        Try
            assertion.is_true(sleep_wait_until(Function() +backend.capacity_completed >= 1, 1, 5000))
            Dim br As New ref(Of Boolean)()

            For Each sentinel As Boolean In New Boolean() {False, True}
                backend.started = Nothing
                backend.allow = Nothing
                backend.done = Nothing
                backend.fail_seek = True
                backend.seek_value = Not sentinel
                br.set(sentinel)
                assertion.is_false(async_sync(bd.seek("k", br)))
                assertion.equal(+br, sentinel)

                For Each use_timeout As Boolean In New Boolean() {False, True}
                    For Each nested As Boolean In New Boolean() {False, True}
                        Dim s As New signal_event()
                        Dim a As New signal_event()
                        Dim d As New signal_event()
                        backend.started = s
                        backend.allow = a
                        backend.done = d
                        backend.wrap_nested = nested
                        backend.fail_seek = False
                        backend.seek_value = Not sentinel
                        backend.inner_ec.clear()
                        br.set(sentinel)
                        Dim ec As event_comb = bd.seek("k", br)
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
                        assertion.equal(+br, sentinel)
                    Next
                Next
            Next

            ' Cancelling during step 0 (seek) inside both select_by_key (read) and [select] (append).
            Dim sentinel_bytes() As Byte = {5}
            Dim vr As New ref(Of Byte())(sentinel_bytes)
            Dim tr As New ref(Of Int64)(-9L)
            For Each use_timeout As Boolean In New Boolean() {False, True}
                For Each invoke As Func(Of event_comb) In {
                    Function() bd.read("k", vr, tr),
                    Function() bd.append("k", New Byte() {1}, 10L, br)
                }
                    Dim s As New signal_event()
                    Dim a As New signal_event()
                    backend.started = s
                    backend.allow = a
                    backend.done = Nothing
                    backend.wrap_nested = False
                    backend.fail_seek = False
                    backend.seek_value = True
                    backend.inner_ec.clear()
                    backend.step1_calls.exchange(0)
                    br.set(False)
                    vr.set(sentinel_bytes)
                    tr.set(-9L)
                    Dim ec As event_comb = invoke()
                    Try
                        assert_begin(ec)
                        assertion.is_true(s.wait(5000))
                        assertion.is_true(sleep_wait_until(Function() (+backend.inner_ec).pending(), 1, 2000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000)) Then
                            assertion.is_false(ec.end_result())
                        End If
                        If assertion.is_true(sleep_wait_until(Function() (+backend.inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+backend.inner_ec).end_result())
                        End If
                        assertion.equal(+backend.step1_calls, 0)
                        assertion.is_false(+br)
                        assertion.reference_equal(+vr, sentinel_bytes)
                        assertion.equal(+tr, -9L)
                    Finally
                        a.mark()
                        If Not (+backend.inner_ec) Is Nothing Then
                            sleep_wait_until(Function() (+backend.inner_ec).end(), 1, 2000)
                        End If
                    End Try
                Next
            Next

            backend.started = Nothing
            backend.allow = Nothing
            backend.done = Nothing
            backend.wrap_nested = False
            backend.fail_seek = False
            backend.seek_value = True
            br.set(False)
            assertion.is_true(async_sync(bd.seek("k", br)))
            assertion.is_true(+br)
            assertion.is_true(async_sync(bd.seek("k", Nothing)))

            backend.seek_value = False
            br.set(True)
            assertion.is_true(async_sync(bd.seek("k", br)))
            assertion.is_false(+br)
            assertion.is_true(async_sync(bd.seek("k", Nothing)))
        Finally
            assertion.is_true(async_sync(bd.stop()))
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
