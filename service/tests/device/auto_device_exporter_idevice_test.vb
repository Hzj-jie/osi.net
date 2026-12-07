
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.device

Public Class auto_device_exporter_idevice_test
    Inherits [case]

    Private Shared Function no_concurrent_generation_case() As Boolean
        mock_dev(Of auto_device_exporter_idevice_test).reset()
        Const count As UInt32 = 100
        Dim d As auto_device_exporter(Of mock_dev(Of auto_device_exporter_idevice_test)) = auto_device_exporter.[New](New mock_device_creator(Of auto_device_exporter_idevice_test)(),
                                       max_concurrent_generations:=1)
        Dim c As New atomic_uint()
        AddHandler d.new_device_exported, Sub(i As idevice(Of mock_dev(Of auto_device_exporter_idevice_test)),
                                              ByRef export_result As Boolean)
                                              If assertion.is_not_null(i) AndAlso assertion.is_not_null(i.get()) Then
                                                  assertion.equal(i.get().id, +c)
                                              End If
                                              c.increment()
                                              export_result = True
                                          End Sub
        Dim started As Boolean = False
        Dim stopped As singleentry
        AddHandler d.after_start, Sub()
                                      started = True
                                  End Sub
        AddHandler d.after_stop, Sub()
                                     stopped.mark_in_use()
                                 End Sub
        assertion.is_false(d.started())
        d.require(count)
        ' d has not been started yet
        assertion.equal(+c, uint32_0)
        assertion.equal(d.exported(), uint32_0)
        assertion.is_true(d.start())
        'd.wait_for_start() ' Start procedure is synchronized.
        assertion.is_true(started)
        assertion.is_true(d.started())
        assertion.is_false(d.stopping())
        assertion.is_false(d.stopped())
        assertion.is_true(timeslice_sleep_wait_until(Function() d.exported() = count, minutes_to_milliseconds(10)))
        assertion.equal(+c, count)
        assertion.equal(d.exported(), count)
        assertion.equal(mock_dev(Of auto_device_exporter_idevice_test).constructed(), +c)
        d.require(count)
        assertion.is_true(timeslice_sleep_wait_until(Function() d.exported() = (count << 1), minutes_to_milliseconds(10)))
        assertion.equal(+c, count << 1)
        assertion.equal(d.exported(), count << 1)
        assertion.equal(mock_dev(Of auto_device_exporter_idevice_test).constructed(), +c)
        assertion.is_true(d.stop())
        d.wait_for_stop()
        assertion.is_true(d.stopped())
        assertion.is_true(timeslice_sleep_wait_until(Function() stopped.in_use(), minutes_to_milliseconds(10)))
        d.require(count)
        assertion.is_false(timeslice_sleep_wait_when(Function() d.exported() = (count << 1), seconds_to_milliseconds(2)))
        assertion.equal(+c, count << 1)
        assertion.equal(d.exported(), count << 1)
        assertion.equal(mock_dev(Of auto_device_exporter_idevice_test).constructed(), +c)
        Return True
    End Function

    Private Shared Function concurrent_generation_case() As Boolean
        mock_dev(Of auto_device_exporter_idevice_test).reset()
        Const count As UInt32 = 100
        Dim d As auto_device_exporter(Of mock_dev(Of auto_device_exporter_idevice_test)) = auto_device_exporter.[New](New mock_device_creator(Of auto_device_exporter_idevice_test))
        Dim c As New atomic_uint()
        AddHandler d.new_device_exported, Sub(i As idevice(Of mock_dev(Of auto_device_exporter_idevice_test)),
                                              ByRef export_result As Boolean)
                                              c.increment()
                                              export_result = True
                                          End Sub
        assertion.is_false(d.started())
        d.require(count)
        ' d has not been started yet
        assertion.equal(+c, uint32_0)
        assertion.equal(d.exported(), uint32_0)
        assertion.is_true(d.start())
        assertion.is_true(d.started())
        assertion.is_false(d.stopping())
        assertion.is_false(d.stopped())
        assertion.is_true(timeslice_sleep_wait_until(Function() d.exported() = count, minutes_to_milliseconds(10)))
        assertion.equal(+c, count)
        assertion.equal(d.exported(), count)
        assertion.equal(mock_dev(Of auto_device_exporter_idevice_test).constructed(), +c)
        d.require(count)
        assertion.is_true(timeslice_sleep_wait_until(Function() d.exported() = (count << 1), minutes_to_milliseconds(10)))
        assertion.equal(+c, count << 1)
        assertion.equal(d.exported(), count << 1)
        assertion.equal(mock_dev(Of auto_device_exporter_idevice_test).constructed(), +c)
        assertion.is_true(d.stop())
        d.wait_for_stop()
        assertion.is_true(d.stopped())
        d.require(count)
        assertion.is_false(timeslice_sleep_wait_when(Function() d.exported() = (count << 1), seconds_to_milliseconds(2)))
        assertion.equal(+c, count << 1)
        assertion.equal(d.exported(), count << 1)
        assertion.equal(mock_dev(Of auto_device_exporter_idevice_test).constructed(), +c)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return no_concurrent_generation_case() AndAlso
               concurrent_generation_case()
    End Function
End Class

<test>
Public NotInheritable Class auto_device_exporter_wakeup_test
    Private NotInheritable Class failing_device_creator
        Implements idevice_creator(Of mock_dev(Of auto_device_exporter_wakeup_test))

        Public ReadOnly attempts As New atomic_int()

        Public Function create(ByRef o As idevice(Of mock_dev(Of auto_device_exporter_wakeup_test))) As Boolean _
                              Implements idevice_creator(Of mock_dev(Of auto_device_exporter_wakeup_test)).create
            attempts.increment()
            Return False
        End Function
    End Class

    <test>
    Private Shared Sub require_wakes_idle_exporter_promptly()
        mock_dev(Of auto_device_exporter_wakeup_test).reset()
        Dim d As auto_device_exporter(Of mock_dev(Of auto_device_exporter_wakeup_test)) =
            auto_device_exporter.[New](New mock_device_creator(Of auto_device_exporter_wakeup_test)(),
                                       check_interval_ms:=minutes_to_milliseconds(60),
                                       failure_wait_ms:=minutes_to_milliseconds(60))
        Dim exported_count As New atomic_uint()
        AddHandler d.new_device_exported, Sub(i As idevice(Of mock_dev(Of auto_device_exporter_wakeup_test)),
                                              ByRef export_result As Boolean)
                                              exported_count.increment()
                                              export_result = True
                                          End Sub
        assertion.is_true(d.start())
        sleep(30)
        Using assertion.timelimited_operation(0, 2000)
            d.require(uint32_1)
            assertion.is_true(sleep_wait_until(Function() d.exported() = uint32_1, 1, 2000))
        End Using
        assertion.equal(+exported_count, uint32_1)
        assertion.equal(d.exported(), uint32_1)
        assertion.equal(mock_dev(Of auto_device_exporter_wakeup_test).constructed(), uint32_1)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(d.stop())
            d.wait_for_stop()
        End Using
        assertion.is_true(d.stopped())
    End Sub

    <test>
    Private Shared Sub stop_wakes_idle_exporter_promptly()
        Dim d As auto_device_exporter(Of mock_dev(Of auto_device_exporter_wakeup_test)) =
            auto_device_exporter.[New](New mock_device_creator(Of auto_device_exporter_wakeup_test)(),
                                       check_interval_ms:=minutes_to_milliseconds(60),
                                       failure_wait_ms:=minutes_to_milliseconds(60))
        assertion.is_true(d.start())
        sleep(30)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(d.stop())
            d.wait_for_stop()
        End Using
        assertion.is_true(d.stopped())
    End Sub

    <test>
    Private Shared Sub stop_wakes_exporter_in_failure_backoff_promptly()
        Dim creator As New failing_device_creator()
        Dim d As auto_device_exporter(Of mock_dev(Of auto_device_exporter_wakeup_test)) =
            auto_device_exporter.[New](creator,
                                       check_interval_ms:=minutes_to_milliseconds(60),
                                       failure_wait_ms:=minutes_to_milliseconds(60))
        d.require(uint32_1)
        assertion.is_true(d.start())
        assertion.is_true(sleep_wait_until(Function() +creator.attempts >= 1, 1, 2000))
        sleep(30)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(d.stop())
            d.wait_for_stop()
        End Using
        assertion.is_true(d.stopped())
    End Sub

    Private Sub New()
    End Sub
End Class
