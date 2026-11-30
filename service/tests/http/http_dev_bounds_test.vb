
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class http_dev_bounds_test
    Private NotInheritable Class test_client_block_dev
        Inherits client_block_dev

        Public Sub New()
            MyBase.New("localhost", CUShort(80))
        End Sub

        Protected Overrides Function store_request(ByVal buff() As Byte,
                                                   ByVal offset As UInt32,
                                                   ByVal count As UInt32) As Boolean
            Return True
        End Function

        Protected Overrides Function issue_request(ByVal r As client.memory_stream_response) As event_comb
            Return Nothing
        End Function
    End Class

    Private NotInheritable Class test_client_text_dev
        Inherits client_text_dev

        Public Sub New()
            MyBase.New("localhost", CUShort(80))
        End Sub

        Protected Overrides Function store_request(ByVal s As String,
                                                   ByVal offset As UInt32,
                                                   ByVal len As UInt32) As Boolean
            Return True
        End Function

        Protected Overrides Function issue_request(ByVal r As client.string_response) As event_comb
            Return Nothing
        End Function
    End Class

    <test>
    Private Shared Sub server_dev_null_context_and_client_dev_overflow_bounds()
        Dim sd As New server_dev(Nothing)
        assertion.is_false(async_sync(sd.send("abc", uint32_0, CUInt(3))))

        Dim cbd As New test_client_block_dev()
        assertion.is_false(async_sync(cbd.send(New Byte() {1, 2}, uint32_1, max_uint32)))
        assertion.is_true(async_sync(cbd.send(New Byte() {1, 2}, uint32_1, uint32_1)))

        Dim ctd As New test_client_text_dev()
        assertion.is_false(async_sync(ctd.send("ab", uint32_1, max_uint32)))
        assertion.is_true(async_sync(ctd.send("ab", uint32_1, uint32_1)))
    End Sub

    Private Sub New()
    End Sub
End Class
