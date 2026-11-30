
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.convertor
Imports osi.service.transmitter

<test>
Public NotInheritable Class block_flow_adapter_sense_buffered_test
    <test>
    Private Shared Sub sense_reports_pending_while_buffered_remainder_exists()
        Dim m As New mock_block()
        m.receive_pump.emplace(New piece(New Byte() {1, 2, 3, 4, 5, 6, 7, 8}))
        Dim f As New block_flow_adapter(m)

        Dim p1 As New ref(Of Boolean)()
        assertion.is_true(async_sync(f.sense(p1, 50)))
        assertion.is_true(+p1)

        Dim buf1(2) As Byte
        Dim n1 As New ref(Of UInt32)()
        assertion.is_true(async_sync(f.receive(buf1, 0UI, 3UI, n1)))
        assertion.equal(+n1, 3UI)
        assertion.array_equal(buf1, New Byte() {1, 2, 3})

        Dim p2 As New ref(Of Boolean)()
        assertion.is_true(async_sync(f.sense(p2, 50)))
        assertion.is_true(+p2)

        Dim buf2(4) As Byte
        Dim n2 As New ref(Of UInt32)()
        assertion.is_true(async_sync(f.receive(buf2, 0UI, 5UI, n2)))
        assertion.equal(+n2, 5UI)
        assertion.array_equal(buf2, New Byte() {4, 5, 6, 7, 8})

        Dim p3 As New ref(Of Boolean)()
        assertion.is_true(async_sync(f.sense(p3, 10)))
        assertion.is_false(+p3)
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class block_flow_adapter_test
    Inherits complete_io_test(Of block_flow_adapter)

    Protected Overrides Function create_receive_flow(ByVal buff() As Byte) As block_flow_adapter
        Dim b As New mock_block()
        b.push_receive_pump(buff)
        Return New block_flow_adapter(b)
    End Function

    Protected Overrides Function create_send_flow(ByVal send_size As UInt32) As block_flow_adapter
        Return New block_flow_adapter(New mock_block())
    End Function

    Protected Overrides Function receive_consistent(ByVal flow_dev As block_flow_adapter,
                                                    ByVal buff() As Byte) As Boolean
        ' The data has been received (popped from receive_q already). So following assert should fail as expected.
        ' Return cast(Of mock_block_dev)(flow_dev.underlying_device).receive_q_consistent(buff)
        Return cast(Of mock_block)(flow_dev.underlying_device).receive_pump_empty()
    End Function

    Protected Overrides Function send_consistent(ByVal flow_dev As block_flow_adapter, ByVal buff() As Byte) As Boolean
        Return cast(Of mock_block)(flow_dev.underlying_device).send_pump_equal(buff)
    End Function
End Class
