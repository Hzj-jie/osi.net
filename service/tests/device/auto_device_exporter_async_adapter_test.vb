
Option Explicit On
Option Infer Off
Option Strict On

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

Public Class auto_device_exporter_async_adapter_test
    Inherits [case]

    Private NotInheritable Class plain_async_creator
        Implements iasync_device_creator(Of mock_dev(Of auto_device_exporter_async_adapter_test))

        Public ReadOnly created_dev As New mock_dev(Of auto_device_exporter_async_adapter_test)()

        Public Function create(
                            ByRef o As idevice(Of async_getter(Of mock_dev(Of auto_device_exporter_async_adapter_test)))) _
                            As Boolean Implements idevice_creator(
                                                      Of async_getter(Of mock_dev(Of auto_device_exporter_async_adapter_test))).create
            Dim ag As async_getter(Of mock_dev(Of auto_device_exporter_async_adapter_test)) =
                async_thread_unsafe_lazier.[New](
                    Function(p As ref(Of mock_dev(Of auto_device_exporter_async_adapter_test))) As event_comb
                        Return New event_comb(Function() As Boolean
                                                  Return eva(p, created_dev) AndAlso goto_end()
                                              End Function)
                    End Function)
            o = New delegate_device(Of async_getter(Of mock_dev(Of auto_device_exporter_async_adapter_test)))(ag)
            Return True
        End Function
    End Class

    Private Shared Function basic_case() As Boolean
        mock_dev(Of auto_device_exporter_async_adapter_test).reset()
        Dim creator As New plain_async_creator()
        Dim converter_called As New atomic_int()
        assertion.is_true(async_device_device_converter(Of mock_dev(Of auto_device_exporter_async_adapter_test)).register(
                              Function(ag As async_getter(Of mock_dev(Of auto_device_exporter_async_adapter_test))) _
                                      As mock_dev(Of auto_device_exporter_async_adapter_test)
                                  converter_called.increment()
                                  Dim r As mock_dev(Of auto_device_exporter_async_adapter_test) = Nothing
                                  assertion.is_true(ag.get(r))
                                  Return r
                              End Function))
        Try
            Dim e As auto_device_exporter(Of mock_dev(Of auto_device_exporter_async_adapter_test)) =
                auto_device_exporter.[New](creator, check_interval_ms:=10, failure_wait_ms:=10, max_concurrent_generations:=1)
            Dim count As New atomic_int()
            Dim exported_dev As idevice(Of mock_dev(Of auto_device_exporter_async_adapter_test)) = Nothing
            AddHandler e.new_device_exported,
                Sub(d As idevice(Of mock_dev(Of auto_device_exporter_async_adapter_test)), ByRef export_result As Boolean)
                    assertion.is_true(d.GetType().is(GetType(device_adapter(Of ,))))
                    assertion.is_false(d.GetType().is(GetType(delegate_device(Of ))))
                    assertion.reference_equal(d.get(), creator.created_dev)
                    exported_dev = d
                    export_result = True
                    count.increment()
                End Sub
            assertion.is_true(e.start())
            Try
                e.require()
                Dim deadline As Int64 = nowadays.milliseconds() + seconds_to_milliseconds(5)
                While +count = 0 AndAlso nowadays.milliseconds() < deadline
                    Thread.Yield()
                End While
            Finally
                assertion.is_true(e.stop())
                e.wait_for_stop()
            End Try
            assertion.equal(+count, 1)
            assertion.equal(+converter_called, 1)
            If assertion.is_not_null(exported_dev) Then
                exported_dev.close()
            End If
        Finally
            assertion.is_true(async_device_device_converter(Of mock_dev(Of auto_device_exporter_async_adapter_test)).unregister())
        End Try
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return basic_case()
    End Function
End Class
