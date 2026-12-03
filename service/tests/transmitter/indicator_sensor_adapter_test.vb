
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

    Private NotInheritable Class failing_indicator
        Implements indicator

        Private ReadOnly write_value As Boolean?

        Public Sub New(Optional ByVal write_value As Boolean? = Nothing)
            Me.write_value = write_value
        End Sub

        Public Function indicate(ByVal pending As ref(Of Boolean)) As event_comb Implements indicator.indicate
            If Not write_value.HasValue Then
                Return event_comb.failed()
            End If
            Return sync_async(Function() As Boolean
                                  pending.set(write_value.Value)
                                  Return False
                              End Function)
        End Function
    End Class

    <test>
    Private Shared Sub sense_preserves_sentinel_on_failure_and_allows_null_pending()
        Dim plain As New indicator_sensor_adapter(New failing_indicator())
        Dim pending As New ref(Of Boolean)(True)
        assertion.is_false(async_sync(plain.sense(pending, 10)))
        assertion.is_true(+pending)

        pending.set(False)
        assertion.is_false(async_sync(plain.sense(pending, 10)))
        assertion.is_false(+pending)

        Dim write_false As New indicator_sensor_adapter(New failing_indicator(False))
        pending.set(True)
        assertion.is_false(async_sync(write_false.sense(pending, 10)))
        assertion.is_true(+pending)

        Dim write_true As New indicator_sensor_adapter(New failing_indicator(True))
        pending.set(False)
        assertion.is_false(async_sync(write_true.sense(pending, 10)))
        assertion.is_false(+pending)

        assertion.is_true(async_sync((New indicator_sensor_adapter(New sync_indicator_adapter(Function() True))).sense(Nothing, 10)))
        assertion.is_true(async_sync((New indicator_sensor_adapter(New sync_indicator_adapter(Function() False))).sense(Nothing, 10)))
    End Sub

    Private Sub New()
    End Sub
End Class
