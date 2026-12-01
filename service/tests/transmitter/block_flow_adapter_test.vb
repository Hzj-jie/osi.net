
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

    <test>
    Private Shared Sub receive_validates_bounds_and_short_circuits_zero_count()
        Dim m As New mock_block()
        m.receive_pump.emplace(New piece(New Byte() {1, 2, 3, 4}))
        Dim f As New block_pump_flow_pump_adapter(m)

        Dim buf(3) As Byte
        Dim n As New ref(Of UInt32)(99UI)
        assertion.is_false(async_sync(f.receive(buf, 5UI, 0UI, n)))
        assertion.is_false(async_sync(f.receive(buf, 2UI, 3UI, n)))
        assertion.is_false(async_sync(f.receive(Nothing, 0UI, 1UI, n)))
        assertion.is_false(async_sync(f.receive(buf, 1UI, max_uint32, n)))
        assertion.is_false(f.pending())

        n.set(99UI)
        assertion.is_true(async_sync(f.receive(buf, 1UI, 0UI, n)))
        assertion.equal(+n, 0UI)
        n.set(99UI)
        assertion.is_true(async_sync(f.receive(Nothing, 0UI, 0UI, n)))
        assertion.equal(+n, 0UI)
        assertion.is_false(f.pending())

        Dim head(1) As Byte
        assertion.is_true(async_sync(f.receive(head, 0UI, 2UI, n)))
        assertion.equal(+n, 2UI)
        assertion.array_equal(head, New Byte() {1, 2})
        assertion.is_true(f.pending())

        assertion.is_false(async_sync(f.receive(buf, 3UI, 2UI, n)))
        n.set(99UI)
        assertion.is_true(async_sync(f.receive(buf, 0UI, 0UI, n)))
        assertion.equal(+n, 0UI)
        assertion.is_true(f.pending())

        Dim tail(1) As Byte
        assertion.is_true(async_sync(f.receive(tail, 0UI, 2UI, n)))
        assertion.equal(+n, 2UI)
        assertion.array_equal(tail, New Byte() {3, 4})
        assertion.is_false(f.pending())

        Dim empty_block As New mock_block()
        Dim empty_adapter As New block_pump_flow_pump_adapter(empty_block)
        n.set(99UI)
        assertion.is_true(async_sync(empty_adapter.receive(buf, 0UI, 0UI, n), 1000))
        assertion.equal(+n, 0UI)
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
