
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

Public NotInheritable Class buffered_flower_test
    Inherits flower_test

    Protected Overrides Function create_flower(ByVal first As T_receiver(Of Int32),
                                               ByVal last As T_sender(Of Int32)) As flower(Of Int32)
        Return New buffered_flower(Of Int32)(first, last)
    End Function
End Class

<test>
Public NotInheritable Class buffered_flower_behavior_test
    Private NotInheritable Class delayed_break_receiver
        Implements T_receiver(Of Int32)

        Private ReadOnly items() As Int32
        Private ReadOnly broken_pipe As ref(Of singleentry)
        Private index As Int32

        Public Sub New(ByVal items() As Int32, ByVal broken_pipe As ref(Of singleentry))
            Me.items = items
            Me.broken_pipe = broken_pipe
        End Sub

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements T_receiver(Of Int32).sense
            Return sync_async(Function() As Boolean
                                  pending.set(index < items.Length())
                                  Return True
                              End Function)
        End Function

        Public Function receive(ByVal o As ref(Of Int32)) As event_comb Implements T_receiver(Of Int32).receive
            Dim cur As Int32 = index
            index += 1
            If cur = 1 Then
                Return New event_comb(Function() As Boolean
                                          broken_pipe.mark_in_use()
                                          Return waitfor(50) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          o.set(items(cur))
                                          Return goto_end()
                                      End Function)
            End If
            Return sync_async(Function() As Boolean
                                  o.set(items(cur))
                                  Return True
                              End Function)
        End Function
    End Class

    Private NotInheritable Class failing_sender
        Implements T_sender(Of Int32)

        Public Function send(ByVal i As Int32) As event_comb Implements T_sender(Of Int32).send
            Return event_comb.failed()
        End Function
    End Class

    Private NotInheritable Class delayed_failing_sender
        Implements T_sender(Of Int32)

        Public Function send(ByVal i As Int32) As event_comb Implements T_sender(Of Int32).send
            Return New event_comb(Function() As Boolean
                                      Return waitfor(50) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return False
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub stop_returns_true_once_then_false()
        Dim first As New mock_dev_int()
        Dim last As New mock_dev_int()
        Dim f As New buffered_flower(Of Int32)(first, last)
        assertion.is_true(f.stop())
        assertion.is_false(f.stop())
    End Sub

    <test>
    Private Shared Sub treat_no_flow_as_failure_false_succeeds_on_zero_items()
        Dim first As New mock_dev_int()
        Dim last As New mock_dev_int()
        first.receive_pump.emplace(max_int32)
        Dim res As New atomic_int64()
        Dim f As New buffered_flower(Of Int32)(first,
                                               last,
                                               sense_timeout_ms:=10,
                                               broken_pipe:=Nothing,
                                               idle_timeout_ms:=30,
                                               result:=res,
                                               treat_no_flow_as_failure:=False)
        assertion.is_true(async_sync(+f))
        assertion.equal(+res, 0L)
    End Sub

    <test>
    Private Shared Sub external_broken_pipe_drains_all_input_items_before_stopping_output()
        Dim broken_pipe As New ref(Of singleentry)()
        Dim first As New delayed_break_receiver(New Int32() {10, 20, 30, 40, 50, max_int32}, broken_pipe)
        Dim last As New mock_dev_int()
        Dim res As New atomic_int64()
        Dim f As New buffered_flower(Of Int32)(first,
                                               last,
                                               sense_timeout_ms:=10,
                                               broken_pipe:=broken_pipe,
                                               idle_timeout_ms:=npos,
                                               result:=res,
                                               treat_no_flow_as_failure:=True)
        assertion.is_true(async_sync(+f))
        assertion.is_true(last.send_pump_equal(New Int32() {10, 20, 30, 40, 50}))
        assertion.equal(+res, 5L)
    End Sub

    <test>
    Private Shared Sub output_failure_marks_external_broken_pipe_and_stops_input()
        Dim broken_pipe As New ref(Of singleentry)()
        Dim first As New mock_dev_int()
        first.receive_pump.emplace(1)
        Dim f As New buffered_flower(Of Int32)(first,
                                               New failing_sender(),
                                               sense_timeout_ms:=10,
                                               broken_pipe:=broken_pipe,
                                               idle_timeout_ms:=npos,
                                               treat_no_flow_as_failure:=True)
        assertion.is_false(async_sync(+f))
        assertion.is_true(broken_pipe.in_use())
    End Sub

    <test>
    Private Shared Sub output_failure_unblocks_full_bounded_pipe_and_stops_input()
        For Each enable_punishment As Boolean In {False, True}
            Dim broken_pipe As New ref(Of singleentry)()
            Dim first As New mock_dev_int()
            For i As Int32 = 1 To 8
                first.receive_pump.emplace(i)
            Next
            Dim p As New pipe(Of Int32)(max_size:=uint32_1,
                                        retries:=npos,
                                        enable_io_pending_punishment:=enable_punishment)
            Dim f As New buffered_flower(Of Int32)(first,
                                                   New delayed_failing_sender(),
                                                   sense_timeout_ms:=10,
                                                   broken_pipe:=broken_pipe,
                                                   pipe:=p,
                                                   treat_no_flow_as_failure:=True)
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_false(async_sync(+f))
            End Using
            assertion.is_true(broken_pipe.in_use())
        Next
    End Sub

    Private NotInheritable Class stalled_counting_receiver
        Implements T_receiver(Of Int32)

        Public ReadOnly sense_calls As New atomic_int()
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements T_receiver(Of Int32).sense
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

        Public Function receive(ByVal o As ref(Of Int32)) As event_comb Implements T_receiver(Of Int32).receive
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub cancel_and_timeout_stop_buffered_flower_and_halt_polling()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim recv As New stalled_counting_receiver()
            Dim f As New buffered_flower(Of Int32)(recv,
                                                   New mock_dev_int(),
                                                   sense_timeout_ms:=100,
                                                   broken_pipe:=Nothing,
                                                   idle_timeout_ms:=npos,
                                                   treat_no_flow_as_failure:=False)
            Dim ec As event_comb = +f
            Try
                assert_begin(ec)
                assertion.is_true(recv.started.wait(seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false(ec.end_result())
                assertion.is_true(f.stopped())
                assertion.is_true(f.input_flower.stopped())
                assertion.is_true(f.output_flower.stopped())
                Dim calls_at_stop As Int32 = +recv.sense_calls
                sleep(60)
                assertion.equal(+recv.sense_calls, calls_at_stop)
            Finally
                recv.gate.mark()
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 1000)
    End Sub

    Private Sub New()
    End Sub
End Class
