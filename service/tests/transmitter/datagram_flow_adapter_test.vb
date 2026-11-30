
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class datagram_flow_adapter_sense_buffered_test
    <test>
    Private Shared Sub sense_reports_pending_while_buffered_remainder_exists()
        Dim m As New mock_dev_T(Of piece)()
        m.receive_pump.emplace(New piece(New Byte() {10, 20, 30, 40, 50, 60}))
        Dim f As New datagram_flow_adapter(New dev_piece_datagram_adapter(m))

        Dim p1 As New ref(Of Boolean)()
        assertion.is_true(async_sync(f.sense(p1, 50)))
        assertion.is_true(+p1)

        Dim buf1(1) As Byte
        Dim n1 As New ref(Of UInt32)()
        assertion.is_true(async_sync(f.receive(buf1, 0UI, 2UI, n1)))
        assertion.equal(+n1, 2UI)
        assertion.array_equal(buf1, New Byte() {10, 20})

        Dim p2 As New ref(Of Boolean)()
        assertion.is_true(async_sync(f.sense(p2, 50)))
        assertion.is_true(+p2)

        Dim buf2(3) As Byte
        Dim n2 As New ref(Of UInt32)()
        assertion.is_true(async_sync(f.receive(buf2, 0UI, 4UI, n2)))
        assertion.equal(+n2, 4UI)
        assertion.array_equal(buf2, New Byte() {30, 40, 50, 60})

        Dim p3 As New ref(Of Boolean)()
        assertion.is_true(async_sync(f.sense(p3, 10)))
        assertion.is_false(+p3)
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class datagram_flow_adapter_test
    Inherits complete_io_test2(Of datagram_flow_adapter)

    Private ReadOnly m As mock_block

    Public Sub New()
        MyBase.New()
        m = New mock_block()
    End Sub

    Protected Overrides Function create_receive_flow() As datagram_flow_adapter
        Return New datagram_flow_adapter(New flow_datagram_adapter(New block_flow_adapter(m)))
    End Function

    Protected Overrides Function create_send_flow() As datagram_flow_adapter
        Return New datagram_flow_adapter(New flow_datagram_adapter(New block_flow_adapter(m.the_other_end())))
    End Function
End Class
