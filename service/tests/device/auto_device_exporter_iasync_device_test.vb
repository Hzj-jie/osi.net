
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
