
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.device

Public Class device_pool_test
    Inherits chained_case_wrapper

    Public Sub New()
        MyBase.New(New should_stop_once())
    End Sub

    Private Class should_stop_once
        Inherits rinne_case_wrapper

        Public Sub New()
            MyBase.New(multithreading(New run_case(), 8), 1000)
        End Sub

        Private Class run_case
            Inherits [case]

            Private ReadOnly e As ManualResetEvent
            Private ReadOnly i As atomic_int
            Private d As device_pool

            Public Sub New()
                e = New ManualResetEvent(False)
                i = New atomic_int()
            End Sub

            Public Overrides Function prepare() As Boolean
                If MyBase.prepare() Then
                    e.Reset()
                    d = Nothing
                    i.set(0)
                    Return True
                Else
                    Return False
                End If
            End Function

            Public Overrides Function run() As Boolean
                If multithreading_case_wrapper.thread_id = 0 Then
                    Dim pool As device_pool = device_pool.new_for_test()
                    AddHandler pool.closing, Sub()
                                                 assertion.equal(i.increment(), 1)
                                             End Sub
                    d = pool
                    assert(e.Set())
                Else
                    assert(e.WaitOne())
                    assert(Not d Is Nothing)
                    d.close()
                End If
                Return True
            End Function

            Public Overrides Function finish() As Boolean
                assertion.equal(+i, 1)
                If assertion.is_not_null(d) Then
                    assertion.is_true(d.expired())
                End If
                Return MyBase.finish()
            End Function

            Protected Overrides Sub Finalize()
                e.Close()
                MyBase.Finalize()
            End Sub
        End Class
    End Class
End Class

<attributes.test>
Public NotInheritable Class get_all_null_callback_test
    <attributes.test>
    Private Shared Sub release_device_when_callback_returns_nothing()
        Dim pool As delay_generate_device_pool(Of Object) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Object
                                                                               Return New Object()
                                                                           End Function),
                                             uint32_1,
                                             guid_str())
        Dim gate As New ManualResetEvent(False)
        Try
            Dim called As New atomic_int()
            Dim seen As idevice(Of Object) = Nothing
            assertion.is_true(pool.get_all(
                Function(c As idevice(Of Object)) As event_comb
                    seen = c
                    called.increment()
                    assertion.is_true(gate.WaitOne(CInt(seconds_to_milliseconds(5))))
                    Return Nothing
                End Function,
                Function() As Boolean
                    Return +called > 0
                End Function))

            assertion.equal(pool.free_count(), uint32_0)
            assertion.is_true(gate.Set())

            Dim deadline As Int64 = nowadays.milliseconds() + seconds_to_milliseconds(5)
            While (pool.free_count() < uint32_1 OrElse +called = 0) AndAlso nowadays.milliseconds() < deadline
                Thread.Yield()
            End While
            assertion.equal(+called, 1)
            assertion.equal(pool.free_count(), uint32_1)
            assertion.equal(pool.total_count(), uint32_1)

            Dim reacquired As idevice(Of Object) = Nothing
            assertion.is_true(pool.get(reacquired))
            assertion.reference_equal(reacquired, seen)
            assertion.is_true(pool.release(reacquired))
        Finally
            gate.Set()
            pool.close()
            gate.Close()
        End Try
    End Sub

    <attributes.test>
    Private Shared Sub stop_inside_callback_halts_drain_and_unsubscribes()
        Dim unbounded As delay_generate_device_pool(Of Int32) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Int32
                                                                               Return 1
                                                                           End Function),
                                             uint32_0,
                                             guid_str())
        Try
            Dim stop_unbounded As Boolean = False
            Dim unbounded_calls As Int32 = 0
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(unbounded.get_all(
                    Sub(c As idevice(Of Int32))
                        unbounded_calls += 1
                        stop_unbounded = True
                        assertion.is_true(unbounded.release(c))
                    End Sub,
                    Function() As Boolean
                        Return stop_unbounded
                    End Function))
            End Using
            assertion.equal(unbounded_calls, 1)
            assertion.equal(unbounded.free_count(), uint32_1)
            assertion.equal(unbounded.total_count(), uint32_1)
        Finally
            unbounded.close()
        End Try

        Dim exporter As New manual_device_exporter(Of Int32)()
        Dim manual_pool As manual_pre_generated_device_pool(Of Int32) =
            manual_pre_generated_device_pool.[New](exporter, CUInt(8), guid_str())
        Dim acquired As idevice(Of Int32) = Nothing
        Try
            assertion.is_true(exporter.inject((1).make_device()))
            assertion.is_true(exporter.inject((2).make_device()))
            assertion.is_true(exporter.inject((3).make_device()))

            Dim stop_manual As Boolean = False
            Dim manual_calls As Int32 = 0
            assertion.is_true(manual_pool.get_all(
                Sub(c As idevice(Of Int32))
                    manual_calls += 1
                    stop_manual = True
                    acquired = c
                End Sub,
                Function() As Boolean
                    Return stop_manual
                End Function))
            assertion.equal(manual_calls, 1)
            assertion.is_not_null(acquired)
            assertion.equal(manual_pool.free_count(), CUInt(2))

            ' Flipping stop_manual back to False verifies the handler was unsubscribed immediately.
            stop_manual = False
            assertion.is_true(exporter.inject((4).make_device()))
            assertion.equal(manual_calls, 1)
            assertion.equal(manual_pool.free_count(), CUInt(3))
        Finally
            If Not acquired Is Nothing Then
                manual_pool.release(acquired)
            End If
            manual_pool.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class closer_race_test
    Private NotInheritable Class test_closer_pool
        Inherits device_pool(Of Int32)

        Public Sub New()
            MyBase.New(uint32_0, "test_closer_pool")
        End Sub

        Public Sub insert_device(ByVal d As idevice(Of Int32))
            raise_new_device_created(d)
        End Sub

        Protected Overrides Function get_device(ByRef r As idevice(Of Int32)) As Boolean
            Return False
        End Function

        Protected Overrides Function release_device(ByVal c As idevice(Of Int32)) As Boolean
            Return False
        End Function

        Protected Overrides Function get_free_count() As UInt32
            Return uint32_0
        End Function

        Protected Overrides Sub close_devices()
        End Sub

        Protected Overrides Function device_creator() As idevice_creator(Of Int32)
            Return Nothing
        End Function

        Protected Overrides Function auto_device_exporter() As iauto_device_exporter(Of Int32)
            Return Nothing
        End Function
    End Class

    <attributes.test>
    Private Shared Sub pre_closed_and_concurrent_close_do_not_leak_or_double_erase()
        Dim p As New test_closer_pool()
        Try
            For i As Int32 = 1 To 64
                Dim pre_closed As idevice(Of Int32) = i.make_device()
                pre_closed.close()
                assertion.is_true(pre_closed.closed())
                p.insert_device(pre_closed)
            Next

            Dim live As idevice(Of Int32) = 99.make_device()
            p.insert_device(live)
            p.close()
            assertion.is_true(live.closed())

            Dim after_close As idevice(Of Int32) = 100.make_device()
            p.insert_device(after_close)
            assertion.is_true(after_close.closed())
        Finally
            p.close()
        End Try

        For round As Int32 = 1 To 100
            Dim pool As New test_closer_pool()
            Dim go As New ManualResetEvent(False)
            Dim threads(4) As Thread
            For t As Int32 = 0 To 3
                Dim close_device As Boolean = ((t And 1) = 0)
                threads(t) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            For i As Int32 = 0 To 15
                                                Dim d As idevice(Of Int32) = i.make_device()
                                                If close_device AndAlso ((i And 1) = 0) Then
                                                    d.close()
                                                End If
                                                pool.insert_device(d)
                                                If close_device Then
                                                    d.close()
                                                End If
                                            Next
                                        End Sub)
                threads(t).Start()
            Next
            threads(4) = New Thread(Sub()
                                        assert(go.WaitOne())
                                        pool.close()
                                    End Sub)
            threads(4).Start()
            assert(go.Set())
            For t As Int32 = 0 To threads.Length - 1
                threads(t).Join()
            Next
            pool.close()
            go.Close()
        Next

        For round As Int32 = 1 To 50
            Dim created As New atomic_int()
            Dim id As Int32 = round
            Dim pool As delay_generate_device_pool(Of Int32) =
                delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As idevice(Of Int32)
                                                                                   If created.increment() > 16 Then
                                                                                       Return Nothing
                                                                                   End If
                                                                                   Return id.make_device()
                                                                               End Function),
                                                 CUInt(16),
                                                 "closer_race_delay_pool")
            Dim go As New ManualResetEvent(False)
            Dim threads(4) As Thread
            For t As Int32 = 0 To 3
                Dim close_device As Boolean = ((t And 1) = 0)
                threads(t) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            For i As Int32 = 0 To 7
                                                Dim d As idevice(Of Int32) = Nothing
                                                If pool.get(d) Then
                                                    If close_device Then
                                                        d.close()
                                                    End If
                                                    pool.release(d)
                                                End If
                                            Next
                                        End Sub)
                threads(t).Start()
            Next
            threads(4) = New Thread(Sub()
                                        assert(go.WaitOne())
                                        pool.close()
                                    End Sub)
            threads(4).Start()
            assert(go.Set())
            For t As Int32 = 0 To threads.Length - 1
                threads(t).Join()
            Next
            pool.close()
            go.Close()
        Next
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class expired_pool_get_release_test
    <attributes.test>
    Private Shared Sub get_and_release_respect_expired_state()
        Using assertion.timelimited_operation(0, 30000)
            For round As Int32 = 1 To 20
                Dim id As Int32 = round
                Dim pool As delay_generate_device_pool(Of Int32) =
                    delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Int32
                                                                                       Return id
                                                                                   End Function),
                                                     CUInt(16),
                                                     "expired_unbounded_delay_pool")
                Dim go As New ManualResetEvent(False)
                Dim threads(4) As Thread
                For t As Int32 = 0 To 3
                    threads(t) = New Thread(Sub()
                                                assert(go.WaitOne())
                                                For i As Int32 = 0 To 15
                                                    Dim d As idevice(Of Int32) = Nothing
                                                    If pool.get(d) Then
                                                        pool.release(d)
                                                    End If
                                                Next
                                            End Sub)
                    threads(t).Start()
                Next
                threads(4) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            pool.close()
                                        End Sub)
                threads(4).Start()
                assert(go.Set())
                For t As Int32 = 0 To threads.Length - 1
                    threads(t).Join()
                Next
                pool.close()
                go.Close()
            Next
        End Using

        Dim closed_pool As delay_generate_device_pool(Of Int32) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Int32
                                                                               Return 7
                                                                           End Function),
                                             CUInt(4),
                                             "expired_release_pool")
        Dim acquired As idevice(Of Int32) = Nothing
        assertion.is_true(closed_pool.get(acquired))
        closed_pool.close()
        assertion.is_false(closed_pool.release(acquired))
        assertion.is_true(acquired.closed())

        Dim extra As idevice(Of Int32) = 9.make_device()
        assertion.is_true(extra.is_valid())
        assertion.is_false(closed_pool.release(extra))
        assertion.is_true(extra.closed())
        assertion.equal(closed_pool.free_count(), uint32_0)
        assertion.equal(closed_pool.total_count(), uint32_0)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class pre_closed_device_pool_test
    Private NotInheritable Class close_during_validate_device
        Implements idevice(Of Int32)

        Public Event closing() Implements idevice.closing
        Private ReadOnly v As Int32
        Private c As singleentry

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Sub close() Implements idevice.close
            If c.mark_in_use() Then
                RaiseEvent closing()
            End If
        End Sub

        Public Function closed() As Boolean Implements idevice.closed
            Return c.in_use()
        End Function

        Public Function identity() As String Implements idevice.identity
            Return Convert.ToString(v)
        End Function

        Public Function is_valid() As Boolean Implements idevice.is_valid
            If c.not_in_use() Then
                close()
                Return True
            End If
            Return False
        End Function

        Public Sub check() Implements idevice.check
        End Sub

        Public Function [get]() As Int32 Implements idevice(Of Int32).get
            Return v
        End Function
    End Class

    <attributes.test>
    Private Shared Sub delay_generate_pool_rolls_back_device_closed_before_handler()
        Dim pool As delay_generate_device_pool(Of Int32) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As idevice(Of Int32)
                                                                               Return New close_during_validate_device(1)
                                                                           End Function),
                                             CUInt(4),
                                             "pre_closed_delay_pool")
        Dim d As idevice(Of Int32) = Nothing
        assertion.is_false(pool.get(d))
        assertion.equal(pool.total_count(), uint32_0)
        assertion.equal(pool.free_count(), uint32_0)
        Using assertion.timelimited_operation(0, 5000)
            pool.close()
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub pre_generated_pool_rolls_back_device_closed_before_handler_and_concurrent_close()
        Dim exporter As New manual_device_exporter(Of Int32)()
        Dim pool As manual_pre_generated_device_pool(Of Int32) =
            manual_pre_generated_device_pool.[New](exporter, CUInt(4), "pre_closed_manual_pool")
        assertion.is_false(exporter.inject(New close_during_validate_device(2)))
        assertion.equal(pool.total_count(), uint32_0)
        assertion.equal(pool.free_count(), uint32_0)
        Using assertion.timelimited_operation(0, 5000)
            pool.close()
        End Using

        Using assertion.timelimited_operation(0, 30000)
            For round As Int32 = 1 To 20
                Dim exp As New manual_device_exporter(Of Int32)()
                Dim p As manual_pre_generated_device_pool(Of Int32) =
                    manual_pre_generated_device_pool.[New](exp, CUInt(16), "concurrent_pre_generated_close_pool")
                Dim go As New ManualResetEvent(False)
                Dim threads(4) As Thread
                For t As Int32 = 0 To 3
                    Dim close_dev As Boolean = ((t And 1) = 0)
                    threads(t) = New Thread(Sub()
                                                assert(go.WaitOne())
                                                For i As Int32 = 0 To 15
                                                    Dim dev As idevice(Of Int32) = i.make_device()
                                                    If close_dev Then
                                                        If (i And 1) = 0 Then
                                                            dev.close()
                                                        End If
                                                        exp.inject(dev)
                                                        dev.close()
                                                    Else
                                                        exp.inject(dev)
                                                    End If
                                                Next
                                            End Sub)
                    threads(t).Start()
                Next
                threads(4) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            p.close()
                                        End Sub)
                threads(4).Start()
                assert(go.Set())
                For t As Int32 = 0 To threads.Length - 1
                    threads(t).Join()
                Next
                p.close()
                assertion.equal(p.total_count(), uint32_0)
                assertion.equal(p.free_count(), uint32_0)
                go.Close()
            Next
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class device_pool_output_preservation_test
    Private NotInheritable Class closing_after_valid_device
        Implements idevice(Of Int32)

        Private is_closed As Boolean
        Public Event closing() Implements idevice.closing

        Public Sub close() Implements idevice.close
            is_closed = True
            RaiseEvent closing()
        End Sub

        Public Function closed() As Boolean Implements idevice.closed
            Return is_closed
        End Function

        Public Function identity() As String Implements idevice.identity
            Return "closing_after_valid"
        End Function

        Public Function is_valid() As Boolean Implements idevice.is_valid
            If is_closed Then
                Return False
            End If
            is_closed = True
            Return True
        End Function

        Public Sub check() Implements idevice.check
        End Sub

        Public Function [get]() As Int32 Implements idevice(Of Int32).get
            Return 7
        End Function
    End Class

    Private NotInheritable Class stub_pool
        Inherits device_pool(Of Int32)

        Private pending As idevice(Of Int32)
        Private ReadOnly creator As idevice_creator(Of Int32)

        Public Sub New(ByVal pending As idevice(Of Int32), ByVal creator As idevice_creator(Of Int32))
            MyBase.New(uint32_0, "stub_pool")
            Me.pending = pending
            Me.creator = creator
        End Sub

        Public Function call_create_new_device(ByRef r As idevice(Of Int32)) As Boolean
            Return create_new_device(r)
        End Function

        Protected Overrides Function get_device(ByRef r As idevice(Of Int32)) As Boolean
            If pending Is Nothing Then
                Return False
            End If
            r = pending
            pending = Nothing
            Return True
        End Function

        Protected Overrides Function release_device(ByVal c As idevice(Of Int32)) As Boolean
            Return False
        End Function

        Protected Overrides Function get_free_count() As UInt32
            Return uint32_0
        End Function

        Protected Overrides Sub close_devices()
        End Sub

        Protected Overrides Function device_creator() As idevice_creator(Of Int32)
            Return creator
        End Function

        Protected Overrides Function auto_device_exporter() As iauto_device_exporter(Of Int32)
            Return Nothing
        End Function
    End Class

    <attributes.test>
    Private Shared Sub get_and_create_new_device_preserve_output_on_failure()
        Dim sentinel As idevice(Of Int32) = (99).make_device()
        Dim invalid_close_count As Int32 = 0
        Dim invalid_dev As idevice(Of Int32) =
            (1).make_device(validator:=Function(ByVal x As Int32) As Boolean
                                           Return False
                                       End Function,
                            closer:=Sub(ByVal x As Int32)
                                        invalid_close_count += 1
                                    End Sub)
        Dim creator As idevice_creator(Of Int32) =
            delegate_device_creator.[New](Function() As idevice(Of Int32)
                                              Return New closing_after_valid_device()
                                          End Function)
        Dim p As New stub_pool(invalid_dev, creator)
        Try
            Dim r As idevice(Of Int32) = sentinel
            assertion.is_false(p.get(r))
            assertion.reference_equal(r, sentinel)
            assertion.equal(invalid_close_count, 1)

            r = sentinel
            assertion.is_false(p.call_create_new_device(r))
            assertion.reference_equal(r, sentinel)
            assertion.equal(p.total_count(), uint32_0)
        Finally
            p.close()
            sentinel.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class get_all_throwing_callback_test
    <attributes.test>
    Private Shared Sub release_device_when_async_callback_throws()
        Dim pool As delay_generate_device_pool(Of Object) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Object
                                                                               Return New Object()
                                                                           End Function),
                                             uint32_1,
                                             guid_str())
        Try
            Dim called As New atomic_int()
            Dim seen As idevice(Of Object) = Nothing
            assertion.is_true(pool.get_all(
                Function(ByVal c As idevice(Of Object)) As event_comb
                    seen = c
                    called.increment()
                    Throw New InvalidOperationException("injected_get_all_error")
                End Function,
                Function() As Boolean
                    Return (+called) > 0
                End Function))
            assertion.is_true(sleep_wait_until(Function() (+called) = 1 AndAlso pool.free_count() = uint32_1, 1, 3000))
            assertion.equal(pool.total_count(), uint32_1)

            Dim reacquired As idevice(Of Object) = Nothing
            assertion.is_true(pool.get(reacquired))
            assertion.reference_equal(reacquired, seen)
            assertion.is_true(pool.release(reacquired))
            Using assertion.timelimited_operation(0, 2000)
                pool.close()
            End Using
            assertion.is_true(pool.expired())
            assertion.equal(pool.total_count(), uint32_0)
        Finally
            pool.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class release_close_race_test
    <attributes.test>
    Private Shared Sub release_device_drains_queue_when_expired_and_concurrent_close_closes_every_device_once()
        Dim pre_rel As System.Reflection.MethodInfo =
            GetType(pre_generated_device_pool(Of Int32)).GetMethod(
                "release_device",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
        Dim delay_rel As System.Reflection.MethodInfo =
            GetType(delay_generate_device_pool(Of Int32, osi.root.template._true)).GetMethod(
                "release_device",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
        assertion.is_not_null(pre_rel)
        assertion.is_not_null(delay_rel)

        ' Deterministic post-close release_device drain on pre_generated_device_pool (untracked devices).
        Dim exp1 As New manual_device_exporter(Of Int32)()
        Dim pp As manual_pre_generated_device_pool(Of Int32) =
            manual_pre_generated_device_pool.[New](exp1, 4UI, guid_str())
        Dim pp_q As osi.root.formation.qless2(Of idevice(Of Int32)) =
            DirectCast(GetType(pre_generated_device_pool(Of Int32)).GetField(
                "q",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).GetValue(pp),
                       osi.root.formation.qless2(Of idevice(Of Int32)))
        pp.close()
        Dim pp_self_closes As New atomic_int()
        Dim pp_other_closes As New atomic_int()
        Dim pp_self As idevice(Of Int32) = (1).make_device(closer:=Sub(ByVal x As Int32) pp_self_closes.increment())
        Dim pp_other As idevice(Of Int32) = (2).make_device(closer:=Sub(ByVal x As Int32) pp_other_closes.increment())
        pp_q.emplace(pp_other)
        assertion.is_false(CBool(pre_rel.Invoke(pp, New Object() {pp_self})))
        assertion.equal(pp.free_count(), uint32_0)
        assertion.equal(+pp_other_closes, 1)
        assertion.equal(+pp_self_closes, 0)
        pp_self.close()
        assertion.equal(+pp_self_closes, 1)

        ' Deterministic post-close release_device drain on delay_generate_device_pool (untracked devices).
        Dim dp As delay_generate_device_pool(Of Int32) =
            delay_generate_device_pool.[New](
                delegate_device_creator.[New](Function() As Int32
                                                  Return 2
                                              End Function),
                4UI,
                guid_str())
        Dim dp_q As osi.root.formation.qless2(Of idevice(Of Int32)) =
            DirectCast(GetType(delay_generate_device_pool(Of Int32, osi.root.template._true)).GetField(
                "q",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).GetValue(dp),
                       osi.root.formation.qless2(Of idevice(Of Int32)))
        dp.close()
        Dim dp_self_closes As New atomic_int()
        Dim dp_other_closes As New atomic_int()
        Dim dp_self As idevice(Of Int32) = (3).make_device(closer:=Sub(ByVal x As Int32) dp_self_closes.increment())
        Dim dp_other As idevice(Of Int32) = (4).make_device(closer:=Sub(ByVal x As Int32) dp_other_closes.increment())
        dp_q.push(dp_other)
        assertion.is_false(CBool(delay_rel.Invoke(dp, New Object() {dp_self})))
        assertion.equal(dp.free_count(), uint32_0)
        assertion.equal(+dp_other_closes, 1)
        assertion.equal(+dp_self_closes, 0)
        dp_self.close()
        assertion.equal(+dp_self_closes, 1)

        ' Concurrent release vs close on both pool types closes every created device strictly once.
        For round As Int32 = 1 To 40
            Dim counters As New System.Collections.Concurrent.ConcurrentBag(Of atomic_int)()
            Dim devices As New System.Collections.Concurrent.ConcurrentBag(Of idevice(Of Int32))()
            Dim exp As New manual_device_exporter(Of Int32)()
            Dim p As manual_pre_generated_device_pool(Of Int32) =
                manual_pre_generated_device_pool.[New](exp, 8UI, guid_str())
            For i As Int32 = 0 To 7
                Dim cnt As New atomic_int()
                Dim dev As idevice(Of Int32) = i.make_device(closer:=Sub(ByVal x As Int32) cnt.increment())
                counters.Add(cnt)
                devices.Add(dev)
                assertion.is_true(exp.inject(dev))
            Next
            Using go As New ManualResetEvent(False)
                Dim ts(4) As Thread
                For t As Int32 = 0 To 3
                    ts(t) = New Thread(Sub()
                                           go.WaitOne()
                                           For k As Int32 = 0 To 15
                                               Dim d As idevice(Of Int32) = Nothing
                                               If p.get(d) Then
                                                   p.release(d)
                                               End If
                                           Next
                                       End Sub)
                    ts(t).Start()
                Next
                ts(4) = New Thread(Sub()
                                       go.WaitOne()
                                       p.close()
                                   End Sub)
                ts(4).Start()
                go.Set()
                For t As Int32 = 0 To 4
                    ts(t).Join()
                Next
            End Using
            p.close()
            assertion.equal(p.free_count(), uint32_0)
            assertion.equal(p.total_count(), uint32_0)
            For Each d As idevice(Of Int32) In devices
                assertion.is_true(d.closed())
            Next
            For Each cnt As atomic_int In counters
                assertion.equal(+cnt, 1)
            Next
        Next

        For round As Int32 = 1 To 40
            Dim counters As New System.Collections.Concurrent.ConcurrentBag(Of atomic_int)()
            Dim devices As New System.Collections.Concurrent.ConcurrentBag(Of idevice(Of Int32))()
            Dim p As delay_generate_device_pool(Of Int32) =
                delay_generate_device_pool.[New](
                    delegate_device_creator.[New](Function() As idevice(Of Int32)
                                                      Dim cnt As New atomic_int()
                                                      Dim dev As idevice(Of Int32) =
                                                          (1).make_device(closer:=Sub(ByVal x As Int32) cnt.increment())
                                                      counters.Add(cnt)
                                                      devices.Add(dev)
                                                      Return dev
                                                  End Function),
                    8UI,
                    guid_str())
            Using go As New ManualResetEvent(False)
                Dim ts(4) As Thread
                For t As Int32 = 0 To 3
                    ts(t) = New Thread(Sub()
                                           go.WaitOne()
                                           For k As Int32 = 0 To 15
                                               Dim d As idevice(Of Int32) = Nothing
                                               If p.get(d) Then
                                                   p.release(d)
                                               End If
                                           Next
                                       End Sub)
                    ts(t).Start()
                Next
                ts(4) = New Thread(Sub()
                                       go.WaitOne()
                                       p.close()
                                   End Sub)
                ts(4).Start()
                go.Set()
                For t As Int32 = 0 To 4
                    ts(t).Join()
                Next
            End Using
            p.close()
            assertion.equal(p.free_count(), uint32_0)
            assertion.equal(p.total_count(), uint32_0)
            For Each d As idevice(Of Int32) In devices
                assertion.is_true(d.closed())
            Next
            For Each cnt As atomic_int In counters
                assertion.equal(+cnt, 1)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class device_pool_async_get_test
    <attributes.test>
    Private Shared Sub async_get_handles_null_expired_timeout_cancel_and_delayed_release()
        Dim pool As delay_generate_device_pool(Of Int32) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Int32
                                                                               Return 7
                                                                           End Function),
                                             uint32_1,
                                             guid_str())
        Dim held As idevice(Of Int32) = Nothing
        Try
            ' Null pool or null output ref fails without checking out or leaking a device.
            Dim r_null As New ref(Of idevice(Of Int32))()
            assertion.is_false(async_sync(_device_pool.[get](Of Int32)(Nothing, r_null, 50)))
            assertion.is_false(async_sync(pool.[get](DirectCast(Nothing, ref(Of idevice(Of Int32))), 50)))
            assertion.equal(pool.total_count(), uint32_0)
            assertion.equal(pool.free_count(), uint32_0)

            ' Immediate get succeeds.
            Dim r As New ref(Of idevice(Of Int32))()
            assertion.is_true(async_sync(pool.[get](r, 1000)))
            assertion.is_not_null(+r)
            held = +r
            assertion.equal(pool.total_count(), uint32_1)
            assertion.equal(pool.free_count(), uint32_0)

            ' Timeout expiry fails and preserves caller sentinel.
            Dim sentinel As idevice(Of Int32) = 99.make_device()
            Dim r_wait As New ref(Of idevice(Of Int32))(sentinel)
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_false(async_sync(pool.[get](r_wait, 40)))
            End Using
            assertion.reference_equal(+r_wait, sentinel)
            assertion.equal(pool.free_count(), uint32_0)

            ' External cancel() and cancellation_control.timeout(30) abort promptly without leaking or mutating sentinel.
            For Each use_timeout As Boolean In New Boolean() {False, True}
                r_wait.set(sentinel)
                Dim ec As event_comb = pool.[get](r_wait, npos)
                Using assertion.timelimited_operation(0, 5000)
                    assert_begin(ec)
                    sleep(20)
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                End Using
                assertion.reference_equal(+r_wait, sentinel)
                assertion.is_true(pool.release(held))
                held = Nothing
                sleep(30)
                assertion.equal(pool.free_count(), uint32_1)
                assertion.is_true(pool.[get](held))
                assertion.equal(pool.free_count(), uint32_0)
            Next

            ' Delayed release wakes waiting get and transfers device.
            Dim r_delayed As New ref(Of idevice(Of Int32))()
            Dim ec_delayed As event_comb = pool.[get](r_delayed, 5000)
            Using assertion.timelimited_operation(0, 5000)
                assert_begin(ec_delayed)
                sleep(20)
                Dim to_release As idevice(Of Int32) = held
                held = Nothing
                assertion.is_true(pool.release(to_release))
                If assertion.is_true(sleep_wait_until(Function() ec_delayed.end(), 1, 3000)) Then
                    assertion.is_true(ec_delayed.end_result())
                    held = +r_delayed
                    assertion.reference_equal(held, to_release)
                End If
            End Using

            ' Closing the pool while waiting with timeout_ms = npos fails fast instead of hanging.
            r_wait.set(sentinel)
            Dim ec_exp As event_comb = pool.[get](r_wait, npos)
            Using assertion.timelimited_operation(0, 5000)
                assert_begin(ec_exp)
                sleep(20)
                pool.close()
                If assertion.is_true(sleep_wait_until(Function() ec_exp.end(), 1, 3000)) Then
                    assertion.is_false(ec_exp.end_result())
                End If
            End Using
            assertion.reference_equal(+r_wait, sentinel)
            held = Nothing

            ' Already-expired pool fails immediately even with timeout_ms = npos.
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_false(async_sync(pool.[get](r_wait, npos)))
            End Using
            assertion.reference_equal(+r_wait, sentinel)
            sentinel.close()
        Finally
            If Not held Is Nothing Then
                pool.release(held)
            End If
            pool.close()
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class device_pool_new_for_test_counter_test
    <attributes.test>
    <attributes.reserved_processors(max_int16)>
    Private Shared Sub new_for_test_uses_npos_counters_without_registering()
        Dim before_count As Int64 = osi.root.utils.counter.count()
        Dim pool As device_pool = device_pool.new_for_test()
        Try
            assertion.equal(osi.root.utils.counter.count(), before_count)
            assertion.equal(
                CLng(GetType(device_pool).GetField("TOTAL_COUNT_COUNTER", binding_flags.instance_private).GetValue(pool)),
                CLng(npos))
            assertion.equal(
                CLng(GetType(device_pool).GetField("FREE_COUNT_COUNTER", binding_flags.instance_private).GetValue(pool)),
                CLng(npos))
            assertion.is_false(osi.root.utils.counter.increase(npos, 1))
            assertion.equal(pool.free_count(), uint32_0)
            assertion.is_false(pool.ToString().null_or_empty())
            assertion.equal(osi.root.utils.counter.count(), before_count)
        Finally
            pool.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
