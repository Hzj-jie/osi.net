
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.device
Imports osi.service.selector

Public Class auto_device_exporter_iasync_device_test
    Inherits [case]

    Private NotInheritable Class failing_item
    End Class

    Private NotInheritable Class failing_async_creator
        Implements iasync_device_creator(Of failing_item)

        Public ReadOnly attempts As New atomic_int()
        Public ReadOnly failed_devices As New qless2(Of idevice(Of async_getter(Of failing_item)))()
        Public ReadOnly succeeded_item As New failing_item()

        Public Function create(ByRef o As idevice(Of async_getter(Of failing_item))) As Boolean _
                              Implements idevice_creator(Of async_getter(Of failing_item)).create
            Dim n As Int32 = attempts.increment()
            If n <= 2 Then
                o = New async_getter_delegate_device(Of failing_item)(
                        async_thread_unsafe_lazier.[New](
                            Function(p As ref(Of failing_item)) As event_comb
                                Return event_comb.failed()
                            End Function))
                failed_devices.emplace(o)
            Else
                o = New async_getter_delegate_device(Of failing_item)(
                        async_thread_unsafe_lazier.[New](
                            Function(p As ref(Of failing_item)) As event_comb
                                Return New event_comb(Function() As Boolean
                                                          Return eva(p, succeeded_item) AndAlso goto_end()
                                                      End Function)
                            End Function))
            End If
            Return True
        End Function
    End Class

    Private Shared Function basic_case() As Boolean
        Dim e As auto_device_exporter(Of mock_dev(Of auto_device_exporter_iasync_device_test)) =
            auto_device_exporter.[New](New mock_device_async_creator(Of auto_device_exporter_iasync_device_test)())
        Dim count As Int32 = 0
        AddHandler e.new_device_exported, Sub(d As idevice(Of mock_dev(Of auto_device_exporter_iasync_device_test)),
                                              ByRef export_result As Boolean)
                                              assertion.is_false(d.GetType().is(GetType(device_adapter(Of ,))))
                                              assertion.is_true(d.GetType().is(GetType(delegate_device(Of ))))
                                              export_result = True
                                              count += 1
                                          End Sub
        assertion.is_true(e.start())
        e.require()
        assertion.is_true(timeslice_sleep_wait_when(Function() count = 0, seconds_to_milliseconds(1)))
        assertion.is_true(e.stop())
        e.wait_for_stop()
        Return True
    End Function

    Private Shared Function failing_async_init_case() As Boolean
        Dim creator As New failing_async_creator()
        Dim e As auto_device_exporter(Of failing_item) =
            auto_device_exporter.[New](creator,
                                       check_interval_ms:=10,
                                       failure_wait_ms:=10,
                                       max_concurrent_generations:=1)
        Dim exported_count As New atomic_int()
        Dim exported_dev As idevice(Of failing_item) = Nothing
        AddHandler e.new_device_exported, Sub(d As idevice(Of failing_item), ByRef export_result As Boolean)
                                              assertion.is_not_null(d)
                                              assertion.is_true(d.is_valid())
                                              assertion.reference_equal(d.get(), creator.succeeded_item)
                                              exported_dev = d
                                              exported_count.increment()
                                              export_result = True
                                          End Sub
        assertion.is_true(e.start())
        Try
            e.require(uint32_1)
            Dim deadline As Int64 = nowadays.milliseconds() + seconds_to_milliseconds(5)
            While e.exported() < uint32_1 AndAlso nowadays.milliseconds() < deadline
                Thread.Yield()
            End While
        Finally
            assertion.is_true(e.stop())
            e.wait_for_stop()
        End Try

        assertion.equal(+creator.attempts, 3)
        assertion.equal(+exported_count, 1)
        assertion.equal(e.exported(), uint32_1)
        If assertion.is_not_null(exported_dev) Then
            exported_dev.close()
        End If

        Dim fd As idevice(Of async_getter(Of failing_item)) = Nothing
        Dim closed_failed_count As Int32 = 0
        While creator.failed_devices.pop(fd)
            assertion.is_true(fd.closed())
            closed_failed_count += 1
        End While
        assertion.equal(closed_failed_count, 2)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return basic_case() AndAlso
               failing_async_init_case()
    End Function
End Class

<attributes.test>
Public NotInheritable Class auto_device_exporter_cancel_test
    Private NotInheritable Class stub_async_getter
        Implements async_getter(Of Object)

        Private ReadOnly get_fn As Func(Of ref(Of Object), event_comb)
        Private ReadOnly sync_val As Object
        Private ReadOnly has_sync_val As Boolean

        Public Sub New(ByVal get_fn As Func(Of ref(Of Object), event_comb),
                       Optional ByVal sync_val As Object = Nothing,
                       Optional ByVal has_sync_val As Boolean = False)
            Me.get_fn = get_fn
            Me.sync_val = sync_val
            Me.has_sync_val = has_sync_val
        End Sub

        Public Function alive() As ternary Implements async_getter(Of Object).alive
            Return If(has_sync_val, ternary.[true], ternary.unknown)
        End Function

        Public Function [get](ByRef r As Object) As Boolean Implements async_getter(Of Object).get
            If has_sync_val Then
                r = sync_val
                Return True
            End If
            Return False
        End Function

        Public Function [get](ByVal r As ref(Of Object)) As event_comb Implements async_getter(Of Object).get
            Return get_fn(r)
        End Function

        Public Function initialized_wait_handle() As WaitHandle Implements async_getter(Of Object).initialized_wait_handle
            Return Nothing
        End Function
    End Class

    Private NotInheritable Class delegate_async_creator
        Implements iasync_device_creator(Of Object)

        Private ReadOnly fn As Func(Of idevice(Of async_getter(Of Object)))

        Public Sub New(ByVal fn As Func(Of idevice(Of async_getter(Of Object))))
            Me.fn = fn
        End Sub

        Public Function create(ByRef o As idevice(Of async_getter(Of Object))) As Boolean _
                              Implements idevice_creator(Of async_getter(Of Object)).create
            o = fn()
            Return Not o Is Nothing
        End Function
    End Class

    <attributes.test>
    Private Shared Sub stop_cancels_blocked_get_and_closes_pending_sibling_and_throwing_devices()
        ' 1. Single blocked ag.get is cancelled by stop() + wait_for_stop() and closed strictly once.
        Dim g1 As New osi.root.event.signal_event()
        Dim started1 As New osi.root.event.signal_event()
        Dim inner1 As New ref(Of event_comb)()
        Dim dev1_closes As New atomic_int()
        Dim dev1 As New ref(Of idevice(Of async_getter(Of Object)))()
        Dim e1 As auto_device_exporter(Of Object) = auto_device_exporter.[New](
            New delegate_async_creator(
                Function() As idevice(Of async_getter(Of Object))
                    Dim get_calls1 As New atomic_int()
                    Dim ag As New stub_async_getter(
                        Function(ByVal r As ref(Of Object)) As event_comb
                            If get_calls1.increment() > 1 Then
                                Return event_comb.failed()
                            End If
                            Dim ie As New event_comb(Function() As Boolean
                                                         started1.mark()
                                                         Return waitfor(g1) AndAlso goto_next()
                                                     End Function,
                                                     Function() As Boolean
                                                         Return goto_end()
                                                     End Function)
                            inner1.set(ie)
                            Return ie
                        End Function)
                    Dim td As New async_getter_delegate_device(Of Object)(ag)
                    AddHandler td.closing, Sub() dev1_closes.increment()
                    dev1.set(td)
                    Return td
                End Function),
            check_interval_ms:=10,
            failure_wait_ms:=10,
            max_concurrent_generations:=1)
        Dim stopped1 As Boolean = False
        Try
            assertion.is_true(e1.start())
            e1.require(uint32_1)
            assertion.is_true(started1.wait(2000))
            assertion.is_true(sleep_wait_until(Function() (+inner1).pending(), 1, 2000))
            Using assertion.timelimited_operation(0, 2000)
                stopped1 = True
                assertion.is_true(e1.stop())
                e1.wait_for_stop()
            End Using
            assertion.is_true(sleep_wait_until(Function() (+inner1).end(), 1, 2000))
            assertion.is_false((+inner1).end_result())
            assertion.is_true((+dev1).closed())
            assertion.equal(+dev1_closes, 1)
            assertion.equal(e1.exported(), uint32_0)
        Finally
            g1.mark()
            If Not stopped1 Then
                e1.stop()
                e1.wait_for_stop()
            End If
        End Try

        ' 2. Concurrent generation: slot 0 succeeds immediately, slot 1 blocks; stop() closes both once.
        Dim g2 As New osi.root.event.signal_event()
        Dim slot0_done As New osi.root.event.signal_event()
        Dim slot1_started As New osi.root.event.signal_event()
        Dim inner2 As New ref(Of event_comb)()
        Dim slot0_closes As New atomic_int()
        Dim slot1_closes As New atomic_int()
        Dim slot1_dev As New ref(Of idevice(Of async_getter(Of Object)))()
        Dim seq As New atomic_int()
        Dim e2 As auto_device_exporter(Of Object) = auto_device_exporter.[New](
            New delegate_async_creator(
                Function() As idevice(Of async_getter(Of Object))
                    If seq.increment() = 1 Then
                        Dim item As New Object()
                        Dim ag0 As New stub_async_getter(
                            Function(ByVal r As ref(Of Object)) As event_comb
                                Return sync_async(Sub()
                                                      eva(r, item)
                                                      slot0_done.mark()
                                                  End Sub)
                            End Function,
                            item,
                            True)
                        Return New async_getter_delegate_device(Of Object)(
                            ag0,
                            closer:=Sub(ByVal x As Object) slot0_closes.increment())
                    End If
                    Dim get_calls2 As New atomic_int()
                    Dim ag1 As New stub_async_getter(
                        Function(ByVal r As ref(Of Object)) As event_comb
                            If get_calls2.increment() > 1 Then
                                Return event_comb.failed()
                            End If
                            Dim ie As New event_comb(Function() As Boolean
                                                         slot1_started.mark()
                                                         Return waitfor(g2) AndAlso goto_next()
                                                     End Function,
                                                     Function() As Boolean
                                                         Return goto_end()
                                                     End Function)
                            inner2.set(ie)
                            Return ie
                        End Function)
                    Dim td1 As New async_getter_delegate_device(Of Object)(ag1)
                    AddHandler td1.closing, Sub() slot1_closes.increment()
                    slot1_dev.set(td1)
                    Return td1
                End Function),
            check_interval_ms:=10,
            failure_wait_ms:=10,
            max_concurrent_generations:=2)
        Dim stopped2 As Boolean = False
        Try
            assertion.is_true(e2.start())
            e2.require(2UI)
            assertion.is_true(slot0_done.wait(2000))
            assertion.is_true(slot1_started.wait(2000))
            assertion.is_true(sleep_wait_until(Function() (+inner2).pending(), 1, 2000))
            sleep(30)
            Using assertion.timelimited_operation(0, 2000)
                stopped2 = True
                assertion.is_true(e2.stop())
                e2.wait_for_stop()
            End Using
            assertion.is_true(sleep_wait_until(Function() (+inner2).end(), 1, 2000))
            assertion.is_false((+inner2).end_result())
            assertion.equal(+slot0_closes, 1)
            assertion.is_true((+slot1_dev).closed())
            assertion.equal(+slot1_closes, 1)
            assertion.equal(e2.exported(), uint32_0)
        Finally
            g2.mark()
            If Not stopped2 Then
                e2.stop()
                e2.wait_for_stop()
            End If
        End Try

        ' 3. Throwing ag.get closes ad strictly once and does not prevent subsequent export.
        Dim thrown_closes As New atomic_int()
        Dim thrown_dev As New ref(Of idevice(Of async_getter(Of Object)))()
        Dim exported_dev As idevice(Of Object) = Nothing
        Dim attempt As New atomic_int()
        Dim e3 As auto_device_exporter(Of Object) = auto_device_exporter.[New](
            New delegate_async_creator(
                Function() As idevice(Of async_getter(Of Object))
                    If attempt.increment() = 1 Then
                        Dim throw_calls As New atomic_int()
                        Dim ag_throw As New stub_async_getter(
                            Function(ByVal r As ref(Of Object)) As event_comb
                                If throw_calls.increment() = 1 Then
                                    Throw New InvalidOperationException("injected_auto_exporter_get_error")
                                End If
                                Return event_comb.failed()
                            End Function)
                        Dim td As New async_getter_delegate_device(Of Object)(ag_throw)
                        AddHandler td.closing, Sub() thrown_closes.increment()
                        thrown_dev.set(td)
                        Return td
                    End If
                    Dim ok_item As New Object()
                    Return New async_getter_delegate_device(Of Object)(
                        New stub_async_getter(Function(ByVal r As ref(Of Object)) As event_comb
                                                  Return sync_async(Sub() eva(r, ok_item))
                                              End Function,
                                              ok_item,
                                              True))
                End Function),
            check_interval_ms:=10,
            failure_wait_ms:=10,
            max_concurrent_generations:=1)
        AddHandler e3.new_device_exported, Sub(ByVal d As idevice(Of Object), ByRef export_result As Boolean)
                                               exported_dev = d
                                               export_result = True
                                           End Sub
        Try
            assertion.is_true(e3.start())
            e3.require(uint32_1)
            assertion.is_true(sleep_wait_until(Function() e3.exported() = uint32_1, 1, 3000))
        Finally
            e3.stop()
            e3.wait_for_stop()
            If Not exported_dev Is Nothing Then
                exported_dev.close()
            End If
        End Try
        assertion.is_true((+thrown_dev).closed())
        assertion.equal(+thrown_closes, 1)
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
