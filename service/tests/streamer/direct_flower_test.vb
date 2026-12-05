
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

Public NotInheritable Class direct_flower_test
    Inherits flower_test

    Protected Overrides Function create_flower(ByVal first As T_receiver(Of Int32),
                                               ByVal last As T_sender(Of Int32)) As flower(Of Int32)
        Return New direct_flower(Of Int32)(first, last)
    End Function
End Class

<test>
Public NotInheritable Class direct_flower_behavior_test
    Private NotInheritable Class fail_on_second_sender
        Implements T_sender(Of Int32)

        Private count As Int32

        Public Function send(ByVal i As Int32) As event_comb Implements T_sender(Of Int32).send
            count += 1
            Return If(count = 1, event_comb.succeeded(), event_comb.failed())
        End Function
    End Class

    Private NotInheritable Class immediate_empty_receiver
        Implements T_receiver(Of Int32)

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements T_receiver(Of Int32).sense
            Return sync_async(Function() As Boolean
                                  pending.set(False)
                                  Return True
                              End Function)
        End Function

        Public Function receive(ByVal o As ref(Of Int32)) As event_comb Implements T_receiver(Of Int32).receive
            Return event_comb.failed()
        End Function
    End Class

    Private NotInheritable Class stop_on_first_sender
        Implements T_sender(Of Int32)

        Private ReadOnly broken_pipe As ref(Of singleentry)

        Public Sub New(ByVal broken_pipe As ref(Of singleentry))
            assert(Not broken_pipe Is Nothing)
            Me.broken_pipe = broken_pipe
        End Sub

        Public Function send(ByVal i As Int32) As event_comb Implements T_sender(Of Int32).send
            broken_pipe.mark_in_use()
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class slow_first_sender
        Implements T_sender(Of Int32)

        Private ReadOnly delay_ms As Int64
        Private count As Int32

        Public Sub New(ByVal delay_ms As Int64)
            Me.delay_ms = delay_ms
        End Sub

        Public Function send(ByVal i As Int32) As event_comb Implements T_sender(Of Int32).send
            count += 1
            If count = 1 Then
                Return New event_comb(Function() As Boolean
                                          Return waitfor(delay_ms) AndAlso
                                                 goto_end()
                                      End Function)
            End If
            Return event_comb.succeeded()
        End Function
    End Class

    <test>
    Private Shared Sub failed_send_does_not_increment_result()
        Dim input As New mock_dev_int()
        input.receive_pump.emplace(1)
        input.receive_pump.emplace(2)
        input.receive_pump.emplace(max_int32)
        Dim res As New atomic_int64()
        Dim f As New direct_flower(Of Int32)(input, New fail_on_second_sender(), result:=res)
        assertion.is_false(async_sync(+f))
        assertion.equal(+res, 1L)
    End Sub

    <test>
    Private Shared Sub idle_timeout_clamped_against_default_sense_timeout_when_sense_is_npos()
        Dim res As New atomic_int64()
        Dim f As New direct_flower(Of Int32)(New immediate_empty_receiver(),
                                             New mock_dev_int(),
                                             sense_timeout_ms:=npos,
                                             broken_pipe:=Nothing,
                                             idle_timeout_ms:=1,
                                             result:=res,
                                             treat_no_flow_as_failure:=False)
        Dim start_ms As Int64 = nowadays.milliseconds()
        assertion.is_true(async_sync(+f))
        Dim elapsed_ms As Int64 = nowadays.milliseconds() - start_ms
        assertion.more_or_equal(elapsed_ms, osi.service.streamer.constants.default_sense_timeout_ms * 2 - 4)
        assertion.equal(+res, 0L)
    End Sub

    <test>
    Private Shared Sub stop_during_first_transfer_counts_transfer_and_succeeds()
        Dim input As New mock_dev_int()
        input.receive_pump.emplace(1)
        Dim bp As New ref(Of singleentry)()
        Dim res As New atomic_int64()
        Dim f As New direct_flower(Of Int32)(input,
                                             New stop_on_first_sender(bp),
                                             sense_timeout_ms:=10,
                                             broken_pipe:=bp,
                                             idle_timeout_ms:=1000,
                                             result:=res,
                                             treat_no_flow_as_failure:=True)
        assertion.is_true(async_sync(+f))
        assertion.equal(+res, 1L)
    End Sub

    <test>
    Private Shared Sub slow_transfer_exceeding_idle_timeout_counts_transfer_and_refreshes_idle_timer()
        Dim input As New mock_dev_int()
        input.receive_pump.emplace(1)
        input.receive_pump.emplace(2)
        input.receive_pump.emplace(max_int32)
        Dim res As New atomic_int64()
        Dim f As New direct_flower(Of Int32)(input,
                                             New slow_first_sender(180),
                                             sense_timeout_ms:=10,
                                             broken_pipe:=Nothing,
                                             idle_timeout_ms:=100,
                                             result:=res,
                                             treat_no_flow_as_failure:=True)
        assertion.is_true(async_sync(+f))
        assertion.equal(+res, 2L)
    End Sub

    <test>
    Private Shared Sub large_sense_timeout_does_not_overflow_idle_timeout_floor()
        For Each sense_timeout_ms As Int64 In {max_int64, 1L << 62}
            Dim f As New direct_flower(Of Int32)(New immediate_empty_receiver(),
                                                 New mock_dev_int(),
                                                 sense_timeout_ms:=sense_timeout_ms,
                                                 broken_pipe:=Nothing,
                                                 idle_timeout_ms:=1,
                                                 treat_no_flow_as_failure:=False)
            Dim ec As event_comb = +f
            assert_begin(ec)
            Try
                sleep(50)
                assertion.is_false(ec.end())
            Finally
                f.stop()
            End Try
            If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000)) Then
                assertion.is_true(ec.end_result())
            End If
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
    Private Shared Sub cancel_and_timeout_stop_direct_flower_and_halt_polling()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim recv As New stalled_counting_receiver()
            Dim f As New direct_flower(Of Int32)(recv,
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
                Dim calls_at_stop As Int32 = +recv.sense_calls
                sleep(60)
                assertion.equal(+recv.sense_calls, calls_at_stop)
            Finally
                recv.gate.mark()
            End Try
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
