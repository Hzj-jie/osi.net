
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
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

    Private Sub New()
    End Sub
End Class
