
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.device
Imports osi.service.selector

Public Class manual_device_exporter_test
    Inherits multithreading_case_wrapper

    Private Const test_size As Int32 = 1024 * 64
    Private Const thread_count As Int32 = 8
    Private Const device_id_space As Int32 = test_size * thread_count

    Public Sub New()
        MyBase.New(repeat(New run_case(), test_size), thread_count)
    End Sub

    Private Class run_case
        Inherits [case]

        Private ReadOnly m As imanual_device_exporter(Of Int32)
        Private ReadOnly i As atomic_int
        Private ReadOnly c As atomic_int
        Private ReadOnly b As bit_array_thread_safe

        Public Sub New()
            m = New manual_device_exporter(Of Int32)()
            i = New atomic_int()
            c = New atomic_int()
            b = New bit_array_thread_safe()
            AddHandler m.new_device_exported, Sub(d As idevice(Of Int32), ByRef export_result As Boolean)
                                                  If assertion.is_not_null(d) Then
                                                      c.increment()
                                                      assertion.less_or_equal(+c, +i)
                                                      Dim id As UInt32 = CUInt(d.get())
                                                      assertion.is_false(b(id))
                                                      b(id) = True
                                                  End If
                                                  export_result = True
                                              End Sub
        End Sub

        Public Overrides Function prepare() As Boolean
            If MyBase.prepare() Then
                i.set(0)
                c.set(0)
                b.clear()
                b.resize(CUInt(device_id_space))
                Return True
            Else
                Return False
            End If
        End Function

        Public Overrides Function run() As Boolean
            assertion.is_true(m.inject((i.increment() - 1).make_device()))
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            assertion.equal(+c, device_id_space)
            assertion.equal(+i, device_id_space)
            b.clear()
            Return MyBase.finish()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class manual_device_exporter_lifecycle_test
    <attributes.test>
    Private Shared Sub stop_when_stopped_and_ref_counting()
        Dim m As New manual_device_exporter(Of Int32)()
        Dim start_events As Int32 = 0
        Dim stop_events As Int32 = 0
        AddHandler m.after_start, Sub()
                                      start_events += 1
                                  End Sub
        AddHandler m.after_stop, Sub()
                                     stop_events += 1
                                 End Sub

        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.is_false(m.stop())
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(stop_events, 0)

        assertion.is_true(m.start())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(start_events, 1)

        assertion.is_false(m.start())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(start_events, 1)

        assertion.is_false(m.stop())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(stop_events, 0)

        assertion.is_true(m.stop())
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(stop_events, 1)

        assertion.is_false(m.stop())
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(stop_events, 1)

        assertion.is_true(m.start())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(start_events, 2)
        assertion.is_true(m.stop())
        assertion.is_true(m.stopped())
        assertion.equal(stop_events, 2)
    End Sub

    <attributes.test>
    Private Shared Sub concurrent_start_stop_events_alternate()
        Dim m As New manual_device_exporter(Of Int32)()
        Dim state As Int32 = 0
        AddHandler m.after_start, Sub()
                                      assertion.equal(state, 0)
                                      state = 1
                                  End Sub
        AddHandler m.after_stop, Sub()
                                     assertion.equal(state, 1)
                                     state = 0
                                 End Sub
        Const thread_count As Int32 = 4
        Const iterations As Int32 = 500
        Dim threads(thread_count - 1) As Thread
        For i As Int32 = 0 To thread_count - 1
            threads(i) = New Thread(Sub()
                                        For j As Int32 = 0 To iterations - 1
                                            m.start()
                                            m.stop()
                                        Next
                                    End Sub)
            threads(i).Start()
        Next
        For i As Int32 = 0 To thread_count - 1
            threads(i).Join()
        Next
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(state, 0)
    End Sub

    Private NotInheritable Class tracking_async_getter_device
        Implements idevice(Of async_getter(Of String))

        Private ReadOnly ag As async_getter(Of String)
        Public close_count As Int32 = 0

        Public Event closing() Implements idevice.closing

        Public Sub New(ByVal ag As async_getter(Of String))
            Me.ag = ag
        End Sub

        Public Sub close() Implements idevice.close
            close_count += 1
            RaiseEvent closing()
        End Sub

        Public Function closed() As Boolean Implements idevice.closed
            Return close_count > 0
        End Function

        Public Function identity() As String Implements idevice.identity
            Return "tracking"
        End Function

        Public Function is_valid() As Boolean Implements idevice.is_valid
            Return Not closed()
        End Function

        Public Sub check() Implements idevice.check
        End Sub

        Public Function [get]() As async_getter(Of String) Implements idevice(Of async_getter(Of String)).get
            Return ag
        End Function
    End Class

    <attributes.test>
    Private Shared Sub inject_async_getter_closes_device_on_every_failure_path()
        Dim m As New manual_device_exporter(Of String)()
        Dim exported As idevice(Of String) = Nothing
        AddHandler m.new_device_exported,
            Sub(ByVal d As idevice(Of String), ByRef export_result As Boolean)
                exported = d
                export_result = True
            End Sub

        Dim null_getter_dev As New tracking_async_getter_device(Nothing)
        assertion.is_false(async_sync(m.inject(null_getter_dev)))
        assertion.equal(null_getter_dev.close_count, 1)
        assertion.is_null(exported)

        Dim failing_getter As New async_thread_safe_lazier(Of String)(
            Function(ByVal r As ref(Of String)) As event_comb
                Return event_comb.failed()
            End Function)
        Dim failing_dev As New tracking_async_getter_device(failing_getter)
        assertion.is_false(async_sync(m.inject(failing_dev)))
        assertion.equal(failing_dev.close_count, 1)
        assertion.is_null(exported)

        Dim empty_getter As New async_thread_safe_lazier(Of String)(
            Function(ByVal r As ref(Of String)) As event_comb
                Return sync_async(Sub()
                                  End Sub)
            End Function)
        Dim empty_dev As New tracking_async_getter_device(empty_getter)
        assertion.is_false(async_sync(m.inject(empty_dev)))
        assertion.equal(empty_dev.close_count, 1)
        assertion.is_null(exported)

        Dim ok_getter As New async_thread_safe_lazier(Of String)(
            Function(ByVal r As ref(Of String)) As event_comb
                Return sync_async(Sub()
                                      r.set("ok")
                                  End Sub)
            End Function)
        Dim ok_dev As New tracking_async_getter_device(ok_getter)
        assertion.is_true(async_sync(m.inject(ok_dev)))
        assertion.equal(ok_dev.close_count, 0)
        If assertion.is_not_null(exported) Then
            assertion.equal(exported.get(), "ok")
            exported.close()
        End If
        assertion.equal(ok_dev.close_count, 1)
    End Sub

    Private NotInheritable Class blocking_async_getter
        Implements async_getter(Of String)

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public inner_ec As event_comb
        Public throw_on_get As Boolean

        Public Function alive() As ternary Implements async_getter(Of String).alive
            Return ternary.unknown
        End Function

        Public Function [get](ByVal r As ref(Of String)) As event_comb Implements async_getter(Of String).get
            If throw_on_get Then
                Throw New InvalidOperationException("injected_exporter_getter_error")
            End If
            inner_ec = New event_comb(Function() As Boolean
                                          started.mark()
                                          Return waitfor(gate) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          r.set("late")
                                          Return goto_end()
                                      End Function)
            Return inner_ec
        End Function

        Public Function [get](ByRef r As String) As Boolean Implements async_getter(Of String).get
            Return False
        End Function

        Public Function initialized_wait_handle() As WaitHandle Implements async_getter(Of String).initialized_wait_handle
            Return Nothing
        End Function
    End Class

    <attributes.test>
    Private Shared Sub inject_async_getter_cancels_inner_and_closes_once_on_cancel_timeout_and_throw()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim m As New manual_device_exporter(Of String)()
            Dim exported As idevice(Of String) = Nothing
            AddHandler m.new_device_exported,
                Sub(ByVal d As idevice(Of String), ByRef export_result As Boolean)
                    exported = d
                    export_result = True
                End Sub
            Dim ag As New blocking_async_getter()
            Dim dev As New tracking_async_getter_device(ag)
            Dim ec As event_comb = m.inject(dev)
            Try
                assert_begin(ec)
                assertion.is_true(ag.started.wait(seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() ag.inner_ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false(ag.inner_ec.end_result())
                assertion.equal(dev.close_count, 1)
                assertion.is_null(exported)
            Finally
                ag.gate.mark()
            End Try
            sleep(20)
            assertion.equal(dev.close_count, 1)
            assertion.is_null(exported)
        Next

        Dim m_throw As New manual_device_exporter(Of String)()
        Dim exported_throw As idevice(Of String) = Nothing
        AddHandler m_throw.new_device_exported,
            Sub(ByVal d As idevice(Of String), ByRef export_result As Boolean)
                exported_throw = d
                export_result = True
            End Sub
        Dim ag_throw As New blocking_async_getter()
        ag_throw.throw_on_get = True
        Dim dev_throw As New tracking_async_getter_device(ag_throw)
        assertion.is_false(async_sync(m_throw.inject(dev_throw)))
        assertion.equal(dev_throw.close_count, 1)
        assertion.is_null(exported_throw)
    End Sub

    Private Sub New()
    End Sub
End Class
