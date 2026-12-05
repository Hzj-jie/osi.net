
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class flow_datagram_adapter_bounds_test
    <test>
    Private Shared Sub send_overflow_returns_false()
        Dim a As New flow_datagram_adapter(Of _1500)(New mock_flow_dev(CUInt(4), True, False))
        Dim sent As New ref(Of UInt32)()
        assertion.is_false(async_sync(a.send(New Byte() {1, 2}, uint32_1, max_uint32, sent)))
    End Sub

    <type_attribute()>
    Private NotInheritable Class staged_flow
        Implements flow

        Shared Sub New()
            type_attribute.of(Of staged_flow)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Private ReadOnly send_handler As Func(Of UInt32, ref(Of UInt32), event_comb)
        Private ReadOnly receive_handler As Func(Of Byte(), UInt32, UInt32, ref(Of UInt32), event_comb)

        Public Sub New(ByVal send_handler As Func(Of UInt32, ref(Of UInt32), event_comb),
                       Optional ByVal receive_handler As Func(Of Byte(), UInt32, UInt32, ref(Of UInt32), event_comb) = Nothing)
            Me.send_handler = send_handler
            Me.receive_handler = receive_handler
        End Sub

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32,
                             ByVal sent As ref(Of UInt32)) As event_comb Implements flow.send
            If send_handler Is Nothing Then
                Return event_comb.failed()
            End If
            Return send_handler(count, sent)
        End Function

        Public Function receive(ByVal buff() As Byte,
                                ByVal offset As UInt32,
                                ByVal count As UInt32,
                                ByVal result As ref(Of UInt32)) As event_comb Implements flow.receive
            If receive_handler Is Nothing Then
                Return event_comb.failed()
            End If
            Return receive_handler(buff, offset, count, result)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements flow.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub send_stages_count_and_preserves_sentinel_on_failure_and_timeout()
        Dim payload(1599) As Byte
        Dim seen_count As UInt32 = uint32_0
        Dim ok_adapter As New flow_datagram_adapter(Of _1500)(
            New staged_flow(Function(ByVal count As UInt32, ByVal sent As ref(Of UInt32)) As event_comb
                                Return sync_async(Function() As Boolean
                                                      seen_count = count
                                                      sent.set(count)
                                                      Return True
                                                  End Function)
                            End Function))
        Dim out_sent As New ref(Of UInt32)(77UI)
        assertion.is_true(async_sync(ok_adapter.send(payload, uint32_0, 1600UI, out_sent)))
        assertion.equal(seen_count, 1500UI)
        assertion.equal(+out_sent, 1500UI)
        assertion.is_true(async_sync(ok_adapter.send(payload, uint32_0, 1600UI, Nothing)))

        Dim fail_adapter As New flow_datagram_adapter(Of _1500)(
            New staged_flow(Function(ByVal count As UInt32, ByVal sent As ref(Of UInt32)) As event_comb
                                Return sync_async(Function() As Boolean
                                                      sent.set(123UI)
                                                      Return False
                                                  End Function)
                            End Function))
        out_sent.set(77UI)
        assertion.is_false(async_sync(fail_adapter.send(payload, uint32_0, 10UI, out_sent)))
        assertion.equal(+out_sent, 77UI)
        assertion.is_false(async_sync(fail_adapter.send(payload, uint32_0, 10UI, Nothing)))

        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' Direct inner_ec is cancelled promptly before gate is released.
            Dim started As New signal_event()
            Dim gate As New signal_event()
            Dim inner_ec As event_comb = Nothing
            Dim cancel_adapter As New flow_datagram_adapter(Of _1500)(
                New staged_flow(Function(ByVal count As UInt32, ByVal sent As ref(Of UInt32)) As event_comb
                                    inner_ec = New event_comb(Function() As Boolean
                                                                  started.mark()
                                                                  Return waitfor(gate) AndAlso goto_next()
                                                              End Function,
                                                              Function() As Boolean
                                                                  sent.set(345UI)
                                                                  Return goto_end()
                                                              End Function)
                                    Return inner_ec
                                End Function))
            Try
                out_sent.set(77UI)
                Dim ec As event_comb = cancel_adapter.send(payload, uint32_0, 10UI, out_sent)
                assert_begin(ec)
                assertion.is_true(started.wait(seconds_to_milliseconds(5)))
                assertion.is_true(sleep_wait_until(Function() inner_ec.pending(), 1, seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5))) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5))) Then
                    assertion.is_false(inner_ec.end_result())
                End If
                assertion.equal(+out_sent, 77UI)
            Finally
                gate.mark()
                If Not inner_ec Is Nothing Then
                    sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5))
                End If
            End Try

            ' Cancel-ignoring nested event_comb completing late does not clobber caller sentinel.
            Dim n_started As New signal_event()
            Dim n_gate As New signal_event()
            Dim n_done As New signal_event()
            Dim nested_ec As event_comb = Nothing
            Dim late_adapter As New flow_datagram_adapter(Of _1500)(
                New staged_flow(Function(ByVal count As UInt32, ByVal sent As ref(Of UInt32)) As event_comb
                                    Return New event_comb(Function() As Boolean
                                                              nested_ec = New event_comb(Function() As Boolean
                                                                                             n_started.mark()
                                                                                             Return waitfor(n_gate) AndAlso goto_next()
                                                                                         End Function,
                                                                                         Function() As Boolean
                                                                                             sent.set(345UI)
                                                                                             n_done.mark()
                                                                                             Return goto_end()
                                                                                         End Function)
                                                              Return waitfor(nested_ec) AndAlso goto_next()
                                                          End Function,
                                                          Function() As Boolean
                                                              Return nested_ec.end_result() AndAlso goto_end()
                                                          End Function)
                                End Function))
            Try
                out_sent.set(77UI)
                Dim ec As event_comb = late_adapter.send(payload, uint32_0, 10UI, out_sent)
                assert_begin(ec)
                assertion.is_true(n_started.wait(seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5))) Then
                    assertion.is_false(ec.end_result())
                End If
                assertion.equal(+out_sent, 77UI)
                n_gate.mark()
                assertion.is_true(n_done.wait(seconds_to_milliseconds(5)))
                assertion.is_true(sleep_wait_until(Function() nested_ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.equal(+out_sent, 77UI)
            Finally
                n_gate.mark()
                If Not nested_ec Is Nothing Then
                    sleep_wait_until(Function() nested_ec.end(), 1, seconds_to_milliseconds(5))
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub receive_forwards_cancel_and_timeout_and_preserves_sentinel()
        Dim sentinel() As Byte = {9, 8, 7}
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim started As New signal_event()
            Dim gate As New signal_event()
            Dim inner_ec As event_comb = Nothing
            Dim adapter As New flow_datagram_adapter(Of _1500)(
                New staged_flow(Nothing,
                                Function(ByVal buff() As Byte,
                                         ByVal offset As UInt32,
                                         ByVal count As UInt32,
                                         ByVal result As ref(Of UInt32)) As event_comb
                                    inner_ec = New event_comb(Function() As Boolean
                                                                  started.mark()
                                                                  Return waitfor(gate) AndAlso goto_next()
                                                              End Function,
                                                              Function() As Boolean
                                                                  buff(CInt(offset)) = 42
                                                                  result.set(1UI)
                                                                  Return goto_end()
                                                              End Function)
                                    Return inner_ec
                                End Function))
            Dim out_bytes As New ref(Of Byte())(sentinel)
            Try
                Dim ec As event_comb = adapter.receive(out_bytes)
                assert_begin(ec)
                assertion.is_true(started.wait(seconds_to_milliseconds(5)))
                assertion.is_true(sleep_wait_until(Function() inner_ec.pending(), 1, seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5))) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5))) Then
                    assertion.is_false(inner_ec.end_result())
                End If
                assertion.reference_equal(+out_bytes, sentinel)
            Finally
                gate.mark()
                If Not inner_ec Is Nothing Then
                    sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5))
                End If
            End Try

            Dim n_started As New signal_event()
            Dim n_gate As New signal_event()
            Dim n_done As New signal_event()
            Dim nested_ec As event_comb = Nothing
            Dim late_adapter As New flow_datagram_adapter(Of _1500)(
                New staged_flow(Nothing,
                                Function(ByVal buff() As Byte,
                                         ByVal offset As UInt32,
                                         ByVal count As UInt32,
                                         ByVal result As ref(Of UInt32)) As event_comb
                                    Return New event_comb(Function() As Boolean
                                                              nested_ec = New event_comb(Function() As Boolean
                                                                                             n_started.mark()
                                                                                             Return waitfor(n_gate) AndAlso goto_next()
                                                                                         End Function,
                                                                                         Function() As Boolean
                                                                                             buff(CInt(offset)) = 42
                                                                                             result.set(1UI)
                                                                                             n_done.mark()
                                                                                             Return goto_end()
                                                                                         End Function)
                                                              Return waitfor(nested_ec) AndAlso goto_next()
                                                          End Function,
                                                          Function() As Boolean
                                                              Return nested_ec.end_result() AndAlso goto_end()
                                                          End Function)
                                End Function))
            out_bytes.set(sentinel)
            Try
                Dim ec As event_comb = late_adapter.receive(out_bytes)
                assert_begin(ec)
                assertion.is_true(n_started.wait(seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5))) Then
                    assertion.is_false(ec.end_result())
                End If
                assertion.reference_equal(+out_bytes, sentinel)
                n_gate.mark()
                assertion.is_true(n_done.wait(seconds_to_milliseconds(5)))
                assertion.is_true(sleep_wait_until(Function() nested_ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.reference_equal(+out_bytes, sentinel)
            Finally
                n_gate.mark()
                If Not nested_ec Is Nothing Then
                    sleep_wait_until(Function() nested_ec.end(), 1, seconds_to_milliseconds(5))
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class flow_datagram_adapter_test
    Inherits complete_io_test(Of datagram_flow_adapter)

    Protected Overrides Function create_receive_flow(ByVal buff() As Byte) As datagram_flow_adapter
        Return New datagram_flow_adapter(New flow_datagram_adapter(Of _1500)(
                                         New mock_flow_dev(buff, uint32_0, True, False)))
    End Function

    Protected Overrides Function create_send_flow(ByVal send_size As UInt32) As datagram_flow_adapter
        Return New datagram_flow_adapter(New flow_datagram_adapter(Of _1500)(
                                         New mock_flow_dev(send_size, True, False)))
    End Function

    Protected Overrides Function receive_consistent(ByVal flow_dev As datagram_flow_adapter,
                                                    ByVal buff() As Byte) As Boolean
        Return cast(Of mock_flow_dev)(cast(Of flow_datagram_adapter(Of _1500))(
               flow_dev.underlying_device).underlying_device).receive_consistent(buff)
    End Function

    Protected Overrides Function send_consistent(ByVal flow_dev As datagram_flow_adapter,
                                                 ByVal buff() As Byte) As Boolean
        Return cast(Of mock_flow_dev)(cast(Of flow_datagram_adapter(Of _1500))(
               flow_dev.underlying_device).underlying_device).send_consistent(buff)
    End Function
End Class
