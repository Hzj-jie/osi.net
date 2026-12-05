
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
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

    Private NotInheritable Class blocking_indicator
        Implements indicator

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function indicate(ByVal pending As ref(Of Boolean)) As event_comb Implements indicator.indicate
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(pending, True)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function
    End Class

    <test>
    Private Shared Sub sense_forwards_cancel_and_timeout_while_indicating_and_between_polls()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each sentinel As Boolean In New Boolean() {False, True}
                ' Cancel/timeout while blocked inside i.indicate(local_pending).
                Dim ind As New blocking_indicator()
                Dim adapter As New indicator_sensor_adapter(ind)
                Dim pending As New ref(Of Boolean)(sentinel)
                Dim ec As event_comb = adapter.sense(pending, 500)
                Try
                    assert_begin(ec)
                    assertion.is_true(ind.started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+ind.inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                    If assertion.is_true(sleep_wait_until(Function() (+ind.inner_ec).end(), 1, 2000)) Then
                        assertion.is_false((+ind.inner_ec).end_result())
                    End If
                    assertion.equal(+pending, sentinel)
                Finally
                    ind.gate.mark()
                    If Not (+ind.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+ind.inner_ec).end(), 1, 2000)
                    End If
                End Try

                ' Cancel/timeout while waiting between poll rounds stops polling and preserves sentinel.
                Dim calls As New atomic_int()
                Dim first_poll As New signal_event()
                Dim poll_adapter As New indicator_sensor_adapter(
                    New sync_indicator_adapter(Function() As Boolean
                                                   calls.increment()
                                                   first_poll.mark()
                                                   Return False
                                               End Function))
                pending.set(sentinel)
                Dim poll_ec As event_comb = poll_adapter.sense(pending, 500)
                assert_begin(poll_ec)
                assertion.is_true(first_poll.wait(2000))
                sleep(15)
                If use_timeout Then
                    poll_ec.cancellation_control.timeout(30)
                Else
                    poll_ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() poll_ec.end(), 1, 2000)) Then
                    assertion.is_false(poll_ec.end_result())
                End If
                Dim after_cancel As Int32 = +calls
                sleep(40)
                assertion.equal(+calls, after_cancel)
                assertion.equal(+pending, sentinel)
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
