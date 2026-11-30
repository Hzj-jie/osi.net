
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class indicator_sensor_adapter_test
    <test>
    Private Shared Sub sense_with_max_int64_timeout_does_not_overflow()
        Dim adapter As New indicator_sensor_adapter(New sync_indicator_adapter(Function() True))
        Dim pending As New ref(Of Boolean)()
        assertion.is_true(async_sync(adapter.sense(pending, max_int64)))
        assertion.is_true(+pending)
    End Sub

    <test>
    Private Shared Sub sense_with_short_timeout_returns_promptly_when_not_ready()
        Dim adapter As New indicator_sensor_adapter(New sync_indicator_adapter(Function() False))
        Dim pending As New ref(Of Boolean)(True)
        Dim start_ms As Int64 = nowadays.milliseconds()
        assertion.is_true(async_sync(adapter.sense(pending, 20)))
        assertion.is_false(+pending)
        assertion.less(nowadays.milliseconds() - start_ms, 500)
    End Sub

    <test>
    Private Shared Sub sense_with_zero_timeout_returns_immediately()
        Dim calls As Int32 = 0
        Dim adapter As New indicator_sensor_adapter(New sync_indicator_adapter(Function() As Boolean
                                                                                   calls += 1
                                                                                   Return False
                                                                               End Function))
        Dim pending As New ref(Of Boolean)(True)
        assertion.is_true(async_sync(adapter.sense(pending, 0)))
        assertion.is_false(+pending)
        assertion.equal(calls, 1)
    End Sub

    <test>
    Private Shared Sub sense_with_null_indicator_returns_false()
        Dim adapter As New indicator_sensor_adapter(DirectCast(Nothing, indicator))
        Dim pending As New ref(Of Boolean)()
        assertion.is_false(async_sync(adapter.sense(pending, 10)))
    End Sub

    Private Sub New()
    End Sub
End Class
