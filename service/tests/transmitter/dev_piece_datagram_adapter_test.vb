
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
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

    <test>
    Private Shared Sub dev_piece_block_adapter_send_validates_bounds_for_zero_count()
        Dim d As New mock_dev_T(Of piece)()
        Dim sender As New dev_piece_block_adapter(d)
        Dim receiver As New dev_piece_block_adapter(d.the_other_end())
        Dim payload() As Byte = {1, 2, 3, 4}

        assertion.is_false(async_sync(sender.send(payload, 5UI, 0UI)))
        assertion.is_false(async_sync(sender.send(Nothing, 1UI, 0UI)))
        assertion.is_false(async_sync(sender.send(payload, 3UI, 2UI)))
        assertion.is_false(async_sync(sender.send(payload, 1UI, max_uint32)))
        assertion.is_false(async_sync(sender.send(Nothing, 0UI, 1UI)))

        assertion.is_true(async_sync(sender.send(payload, 2UI, 0UI)))
        assertion.is_true(async_sync(sender.send(payload, 4UI, 0UI)))
        assertion.is_true(async_sync(sender.send(Nothing, 0UI, 0UI)))
        assertion.is_true(d.send_pump_empty())

        assertion.is_true(async_sync(sender.send(payload, 1UI, 2UI)))
        Dim received As New ref(Of Byte())()
        assertion.is_true(async_sync(receiver.receive(received)))
        assertion.array_equal(+received, New Byte() {2, 3})
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class dev_piece_block_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_piece_dev_T
        Implements dev_T(Of piece)

        Shared Sub New()
            type_attribute.of(Of blocking_piece_dev_T)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal i As piece) As event_comb Implements T_injector(Of piece).send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal o As ref(Of piece)) As event_comb Implements T_pump(Of piece).receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(o, New piece(New Byte() {7, 8}))
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim d_send As New blocking_piece_dev_T()
            Dim ec_send As event_comb = (New dev_piece_block_adapter(d_send)).send(New Byte() {1, 2, 3, 4}, 0UI, 4UI)
            Try
                assert_begin(ec_send)
                assertion.is_true(d_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+d_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+d_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+d_send.inner_ec).end_result())
                End If
            Finally
                d_send.gate.mark()
                If Not (+d_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+d_send.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim d_recv As New blocking_piece_dev_T()
            Dim sentinel() As Byte = {9, 9}
            Dim res As New ref(Of Byte())(sentinel)
            Dim ec_recv As event_comb = (New dev_piece_block_adapter(d_recv)).receive(res)
            Try
                assert_begin(ec_recv)
                assertion.is_true(d_recv.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+d_recv.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_recv.cancellation_control.timeout(30)
                Else
                    ec_recv.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_recv.end(), 1, 2000)) Then
                    assertion.is_false(ec_recv.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+d_recv.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+d_recv.inner_ec).end_result())
                End If
                assertion.reference_equal(+res, sentinel)
            Finally
                d_recv.gate.mark()
                If Not (+d_recv.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+d_recv.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class dev_piece_datagram_adapter_cancel_test
    <type_attribute()>
    Private NotInheritable Class blocking_piece_dev_T
        Implements dev_T(Of piece)

        Shared Sub New()
            type_attribute.of(Of blocking_piece_dev_T)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function send(ByVal i As piece) As event_comb Implements T_injector(Of piece).send
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function receive(ByVal o As ref(Of piece)) As event_comb Implements T_pump(Of piece).receive
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(o, New piece(New Byte() {7, 8}))
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim d_send As New blocking_piece_dev_T()
            Dim sent As New ref(Of UInt32)(77UI)
            Dim ec_send As event_comb = (New dev_piece_datagram_adapter(Of _4)(d_send)).send(New Byte() {1, 2, 3, 4, 5}, 0UI, 5UI, sent)
            Try
                assert_begin(ec_send)
                assertion.is_true(d_send.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+d_send.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_send.cancellation_control.timeout(30)
                Else
                    ec_send.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_send.end(), 1, 2000)) Then
                    assertion.is_false(ec_send.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+d_send.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+d_send.inner_ec).end_result())
                End If
                assertion.equal(+sent, 77UI)
            Finally
                d_send.gate.mark()
                If Not (+d_send.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+d_send.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim d_recv As New blocking_piece_dev_T()
            Dim sentinel() As Byte = {9, 9}
            Dim res As New ref(Of Byte())(sentinel)
            Dim ec_recv As event_comb = (New dev_piece_datagram_adapter(Of _4)(d_recv)).receive(res)
            Try
                assert_begin(ec_recv)
                assertion.is_true(d_recv.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+d_recv.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_recv.cancellation_control.timeout(30)
                Else
                    ec_recv.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_recv.end(), 1, 2000)) Then
                    assertion.is_false(ec_recv.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+d_recv.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+d_recv.inner_ec).end_result())
                End If
                assertion.reference_equal(+res, sentinel)
            Finally
                d_recv.gate.mark()
                If Not (+d_recv.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+d_recv.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
