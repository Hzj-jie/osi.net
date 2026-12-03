
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class receive_end_result_test
    <type_attribute()>
    Private NotInheritable Class stub_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of stub_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Private ReadOnly payload() As Byte
        Private ReadOnly succeed As Boolean

        Public Sub New(ByVal payload() As Byte, ByVal succeed As Boolean)
            Me.payload = payload
            Me.succeed = succeed
        End Sub

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return New event_comb(Function() As Boolean
                                      eva(result, payload)
                                      Return succeed AndAlso goto_end()
                                  End Function)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  eva(pending, True)
                              End Sub)
        End Function
    End Class

    Private NotInheritable Class stub_text_pump
        Implements text_pump

        Private ReadOnly payload As String
        Private ReadOnly succeed As Boolean

        Public Sub New(ByVal payload As String, ByVal succeed As Boolean)
            Me.payload = payload
            Me.succeed = succeed
        End Sub

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return New event_comb(Function() As Boolean
                                      eva(r, payload)
                                      Return succeed AndAlso goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub block_dev_T_adapter_checks_underlying_end_result()
        Dim failing As New block_dev_T_adapter(Of Int32)(New stub_block(bytes_serializer.to_bytes(42), False))
        Dim o1 As New ref(Of Int32)(99)
        assertion.is_false(async_sync(failing.receive(o1)))
        assertion.equal(+o1, 99)

        Dim ok As New block_dev_T_adapter(Of Int32)(New stub_block(bytes_serializer.to_bytes(42), True))
        Dim o2 As New ref(Of Int32)()
        assertion.is_true(async_sync(ok.receive(o2)))
        assertion.equal(+o2, 42)
    End Sub

    <test>
    Private Shared Sub block_dev_T_adapter_roundtrips_zero_byte_payload_over_flow_block_adapter()
        Dim a As New mock_block()
        Dim b As mock_block = a.the_other_end()
        Dim sender As New block_dev_T_adapter(Of String)(New flow_block_adapter(New block_flow_adapter(a)))
        Dim receiver As New block_dev_T_adapter(Of String)(New flow_block_adapter(New block_flow_adapter(b)))

        assertion.is_true(async_sync(sender.send("")))
        Dim received As New ref(Of String)("stale")
        assertion.is_true(async_sync(receiver.receive(received)))
        assertion.equal(+received, "")

        Dim empty_str_stub As New block_dev_T_adapter(Of String)(New stub_block(Nothing, True))
        Dim stub_out As New ref(Of String)("stale")
        assertion.is_true(async_sync(empty_str_stub.receive(stub_out)))
        assertion.equal(+stub_out, "")

        Dim empty_int_stub As New block_dev_T_adapter(Of Int32)(New stub_block(Nothing, True))
        Dim int_out As New ref(Of Int32)(7)
        assertion.is_false(async_sync(empty_int_stub.receive(int_out)))
        assertion.equal(+int_out, 7)
    End Sub

    <test>
    Private Shared Sub block_piece_dev_adapter_roundtrips_blank_and_empty_piece_over_flow_block_adapter()
        Dim a As New mock_block()
        Dim b As mock_block = a.the_other_end()
        Dim sender As piece_dev = block_piece_dev_adapter.[New](New flow_block_adapter(New block_flow_adapter(a)))
        Dim receiver As piece_dev = block_piece_dev_adapter.[New](New flow_block_adapter(New block_flow_adapter(b)))

        assertion.is_true(async_sync(sender.send(piece.blank)))
        Dim p1 As New ref(Of piece)()
        assertion.is_true(async_sync(receiver.receive(p1)))
        If assertion.is_not_null(+p1) Then
            assertion.is_true((+p1).empty())
        End If

        assertion.is_true(async_sync(sender.send(New piece(New Byte() {}))))
        Dim p2 As New ref(Of piece)()
        assertion.is_true(async_sync(receiver.receive(p2)))
        If assertion.is_not_null(+p2) Then
            assertion.is_true((+p2).empty())
        End If

        assertion.is_true(async_sync(sender.send(New piece(New Byte() {1, 2, 3}))))
        Dim p3 As New ref(Of piece)()
        assertion.is_true(async_sync(receiver.receive(p3)))
        If assertion.is_not_null(+p3) Then
            assertion.array_equal((+p3).export(), New Byte() {1, 2, 3})
        End If

        Dim ok_stub As piece_dev = block_piece_dev_adapter.[New](New stub_block(Nothing, True))
        Dim p4 As New ref(Of piece)()
        assertion.is_true(async_sync(ok_stub.receive(p4)))
        If assertion.is_not_null(+p4) Then
            assertion.is_true((+p4).empty())
        End If

        Dim fail_stub As piece_dev = block_piece_dev_adapter.[New](New stub_block(Nothing, False))
        Dim p5 As New ref(Of piece)()
        assertion.is_false(async_sync(fail_stub.receive(p5)))
        assertion.is_null(+p5)
    End Sub

    <test>
    Private Shared Sub text_pump_receive_T_checks_underlying_end_result()
        Dim failing As text_pump = New stub_text_pump("42", False)
        Dim o1 As New ref(Of Int32)(99)
        assertion.is_false(async_sync(_pump.receive(Of Int32)(failing, o1)))
        assertion.equal(+o1, 99)

        Dim ok As text_pump = New stub_text_pump("42", True)
        Dim o2 As New ref(Of Int32)()
        assertion.is_true(async_sync(_pump.receive(Of Int32)(ok, o2)))
        assertion.equal(+o2, 42)
    End Sub

    Private NotInheritable Class stream_str_payload
        Public ReadOnly text As String
        Public ReadOnly should_succeed As Boolean

        Shared Sub New()
            string_serializer.register(Function(ByVal i As stream_str_payload, ByVal o As StringWriter) As Boolean
                                           If i Is Nothing OrElse Not i.should_succeed Then
                                               Return False
                                           End If
                                           o.Write(i.text)
                                           Return True
                                       End Function)
        End Sub

        Public Sub New(ByVal text As String, ByVal should_succeed As Boolean)
            Me.text = text
            Me.should_succeed = should_succeed
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_stream_text
        Implements stream_text

        Shared Sub New()
            type_attribute.of(Of stub_stream_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_calls As Int32
        Public last_stream As Stream
        Public last_text As String
        Public next_ec As Func(Of event_comb)

        Public Function send(ByVal s As Stream, ByVal len As UInt32) As event_comb Implements stream_injector.send
            send_calls += 1
            last_stream = s
            Dim buf(CInt(len) - 1) As Byte
            Dim n As Int32 = s.Read(buf, 0, CInt(len))
            last_text = default_encoding.GetString(buf, 0, n)
            Return next_ec()
        End Function

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub stream_text_dev_T_adapter_send_handles_serializer_failure_and_disposes_stream()
        Dim st As New stub_stream_text()
        st.next_ec = Function() As event_comb
                         Return event_comb.succeeded()
                     End Function
        Dim adapter As New stream_text_dev_T_adapter(Of stream_str_payload)(st)

        assertion.is_false(async_sync(adapter.send(New stream_str_payload("bad", False))))
        assertion.equal(st.send_calls, 0)

        st.next_ec = Function() As event_comb
                         Return Nothing
                     End Function
        assertion.is_false(async_sync(adapter.send(New stream_str_payload("null_ec", True))))
        assertion.equal(st.send_calls, 1)
        If assertion.is_not_null(st.last_stream) Then
            assertion.is_false(st.last_stream.CanRead())
            assertion.is_false(st.last_stream.CanWrite())
        End If

        Dim ended As event_comb = event_comb.succeeded()
        assertion.is_true(async_sync(ended))
        st.next_ec = Function() As event_comb
                         Return ended
                     End Function
        assertion.is_false(async_sync(adapter.send(New stream_str_payload("ended_ec", True))))
        assertion.equal(st.send_calls, 2)
        If assertion.is_not_null(st.last_stream) Then
            assertion.is_false(st.last_stream.CanRead())
            assertion.is_false(st.last_stream.CanWrite())
        End If

        st.next_ec = Function() As event_comb
                         Return event_comb.succeeded()
                     End Function
        assertion.is_true(async_sync(adapter.send(New stream_str_payload("ok_stream", True))))
        assertion.equal(st.send_calls, 3)
        assertion.equal(st.last_text, "ok_stream")
        If assertion.is_not_null(st.last_stream) Then
            assertion.is_false(st.last_stream.CanRead())
        End If
    End Sub

    Private NotInheritable Class text_str_payload
        Public ReadOnly text As String
        Public ReadOnly should_succeed As Boolean

        Shared Sub New()
            string_serializer.register(Function(ByVal i As text_str_payload, ByVal o As StringWriter) As Boolean
                                           If i Is Nothing OrElse Not i.should_succeed Then
                                               Return False
                                           End If
                                           o.Write(i.text)
                                           Return True
                                       End Function)
        End Sub

        Public Sub New(ByVal text As String, ByVal should_succeed As Boolean)
            Me.text = text
            Me.should_succeed = should_succeed
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class stub_text
        Implements text

        Shared Sub New()
            type_attribute.of(Of stub_text)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_calls As Int32
        Public last_text As String

        Public Function send(ByVal s As String,
                             ByVal offset As UInt32,
                             ByVal len As UInt32) As event_comb Implements text_injector.send
            send_calls += 1
            last_text = s.Substring(CInt(offset), CInt(len))
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal r As ref(Of String)) As event_comb Implements text_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub text_dev_T_adapter_send_returns_false_on_serializer_failure()
        Dim t As New stub_text()
        Dim adapter As New text_dev_T_adapter(Of text_str_payload)(t)

        assertion.is_false(async_sync(adapter.send(New text_str_payload("bad", False))))
        assertion.equal(t.send_calls, 0)

        assertion.is_true(async_sync(adapter.send(New text_str_payload("ok_text", True))))
        assertion.equal(t.send_calls, 1)
        assertion.equal(t.last_text, "ok_text")
    End Sub

    Private NotInheritable Class block_bytes_payload
        Public ReadOnly data() As Byte
        Public ReadOnly should_succeed As Boolean

        Shared Sub New()
            bytes_serializer.fixed.register(
                Function(ByVal i As block_bytes_payload, ByVal o As MemoryStream) As Boolean
                    If i Is Nothing OrElse Not i.should_succeed Then
                        Return False
                    End If
                    o.Write(i.data, 0, i.data.Length())
                    Return True
                End Function,
                Function(ByVal i As MemoryStream, ByRef o As block_bytes_payload) As Boolean
                    Return False
                End Function)
        End Sub

        Public Sub New(ByVal data() As Byte, ByVal should_succeed As Boolean)
            Me.data = data
            Me.should_succeed = should_succeed
        End Sub
    End Class

    <type_attribute()>
    Private NotInheritable Class recording_block
        Implements block

        Shared Sub New()
            type_attribute.of(Of recording_block)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_calls As Int32
        Public last_bytes() As Byte

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            send_calls += 1
            Dim copy_buf(CInt(count) - 1) As Byte
            System.Array.Copy(buff, CInt(offset), copy_buf, 0, CInt(count))
            last_bytes = copy_buf
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub block_dev_T_adapter_send_returns_false_on_serializer_failure()
        Dim b As New recording_block()
        Dim adapter As New block_dev_T_adapter(Of block_bytes_payload)(b)

        assertion.is_false(async_sync(adapter.send(New block_bytes_payload({1, 2}, False))))
        assertion.equal(b.send_calls, 0)

        assertion.is_true(async_sync(adapter.send(New block_bytes_payload({3, 4, 5}, True))))
        assertion.equal(b.send_calls, 1)
        assertion.array_equal(b.last_bytes, New Byte() {3, 4, 5})
    End Sub

    Private Sub New()
    End Sub
End Class
