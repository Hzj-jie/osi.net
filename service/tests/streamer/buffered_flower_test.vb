
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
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

    Private Sub New()
    End Sub
End Class
