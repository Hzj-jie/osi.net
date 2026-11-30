
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.streamer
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

    Private Sub New()
    End Sub
End Class
