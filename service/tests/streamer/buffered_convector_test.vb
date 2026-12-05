
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.streamer
Imports osi.service.transmitter
Imports osi.tests.service.transmitter

Public Class buffered_convector_test
    Inherits convector_test

    Protected Overrides Function create_convector(ByVal dev1 As mock_dev_int,
                                                  ByVal dev2 As mock_dev_int) As convector(Of Int32)
        Return New convector(Of Int32)(dev1, dev2, npos, True, npos)
    End Function
End Class

<test>
Public NotInheritable Class convector_behavior_test
    <test>
    Private Shared Sub stop_returns_true_once_then_false()
        Dim dev1 As New mock_dev_int()
        Dim dev2 As New mock_dev_int()
        Dim c As New convector(Of Int32)(dev1, dev2)
        assertion.is_true(c.stop())
        assertion.is_false(c.stop())
    End Sub

    <test>
    Private Shared Sub four_arg_ctor_counts_both_directions_and_honors_treat_no_flow_as_failure()
        Dim dev1 As New mock_dev_int()
        Dim dev2 As New mock_dev_int()
        For Each v As Int32 In New Int32() {1, 2, 3, max_int32}
            dev1.receive_pump.emplace(v)
        Next
        For Each v As Int32 In New Int32() {10, 20, 30, 40, 50, max_int32}
            dev2.receive_pump.emplace(v)
        Next
        Dim res As New atomic_int64()
        Dim c As New convector(Of Int32)(dev1, dev2, res, True)
        assertion.is_true(async_sync(+c))
        assertion.is_true(dev2.send_pump_equal(New Int32() {1, 2, 3}))
        assertion.is_true(dev1.send_pump_equal(New Int32() {10, 20, 30, 40, 50}))
        assertion.equal(+res, 8L)

        Dim empty1 As New mock_dev_int()
        Dim empty2 As New mock_dev_int()
        empty1.receive_pump.emplace(max_int32)
        empty2.receive_pump.emplace(max_int32)
        Dim res2 As New atomic_int64()
        Dim c2 As New convector(Of Int32)(empty1, empty2, res2, False)
        assertion.is_true(async_sync(+c2))
        assertion.equal(+res2, 0L)
    End Sub

    Private NotInheritable Class stalled_counting_dev
        Implements dev_T(Of Int32)

        Public ReadOnly sense_calls As New atomic_int()
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()

        Public Function send(ByVal i As Int32) As event_comb Implements T_injector(Of Int32).send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of Int32)) As event_comb Implements T_pump(Of Int32).receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return New event_comb(Function() As Boolean
                                      sense_calls.increment()
                                      started.mark()
                                      Return waitfor(gate) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      pending.set(False)
                                      Return goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub cancel_and_timeout_stop_direct_and_buffered_convector_and_halt_polling()
        For Each buffered As Boolean In New Boolean() {False, True}
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim dev1 As New stalled_counting_dev()
                Dim dev2 As New stalled_counting_dev()
                Dim c As New convector(Of Int32)(dev1,
                                                 dev2,
                                                 sense_timeout_ms:=100,
                                                 use_buffered_flower:=buffered,
                                                 idle_timeout_ms:=npos,
                                                 treat_no_flow_as_failure:=False)
                Dim ec As event_comb = +c
                Try
                    assert_begin(ec)
                    assertion.is_true(dev1.started.wait(seconds_to_milliseconds(5)))
                    assertion.is_true(dev2.started.wait(seconds_to_milliseconds(5)))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(c.stopped())
                    Dim c1 As Int32 = +dev1.sense_calls
                    Dim c2 As Int32 = +dev2.sense_calls
                    sleep(60)
                    assertion.equal(+dev1.sense_calls, c1)
                    assertion.equal(+dev2.sense_calls, c2)
                Finally
                    dev1.gate.mark()
                    dev2.gate.mark()
                End Try
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 1000)
    End Sub

    Private Sub New()
    End Sub
End Class
