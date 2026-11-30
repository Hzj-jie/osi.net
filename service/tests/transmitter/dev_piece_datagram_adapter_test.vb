
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class dev_piece_datagram_adapter_test
    <test>
    Private Shared Sub instantiate_send_receive_and_bounds()
        Dim d As New mock_dev_T(Of piece)()
        Dim sender As New dev_piece_datagram_adapter(d)
        Dim receiver As New dev_piece_datagram_adapter(d.the_other_end())
        assertion.equal(sender.attribute().get(Of datagram_trait)().packet_size(), 1000UI)

        Dim small As New dev_piece_datagram_adapter(Of _4)(d)
        assertion.equal(small.attribute().get(Of datagram_trait)().packet_size(), 4UI)

        Dim payload() As Byte = {1, 2, 3, 4, 5, 6}
        Dim sent As New ref(Of UInt32)()
        assertion.is_true(async_sync(small.send(payload, 0UI, array_size(payload), sent)))
        assertion.equal(+sent, 4UI)

        Dim received As New ref(Of Byte())()
        assertion.is_true(async_sync(receiver.receive(received)))
        assertion.array_equal(+received, New Byte() {1, 2, 3, 4})

        sent.set(99UI)
        assertion.is_true(async_sync(sender.send(payload, 2UI, 0UI, sent)))
        assertion.equal(+sent, 0UI)

        assertion.is_false(async_sync(sender.send(payload, 7UI, 0UI, sent)))
        assertion.is_false(async_sync(sender.send(payload, 1UI, max_uint32, sent)))
    End Sub

    Private Sub New()
    End Sub
End Class
