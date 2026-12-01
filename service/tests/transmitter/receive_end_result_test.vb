
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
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

    Private Sub New()
    End Sub
End Class
