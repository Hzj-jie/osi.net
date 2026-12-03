
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class event_comb_predefined_test
    <test>
    Private Shared Sub suppress_error()
        assertion.is_false(async_sync(New event_comb(Function() As Boolean
                                                         Return False
                                                     End Function)))
        assertion.is_true(async_sync(New event_comb(Function() As Boolean
                                                        Return False
                                                    End Function).suppress_error()))
        assertion.is_false(async_sync(New event_comb(Function() As Boolean
                                                         Return waitfor_yield() AndAlso
                                                                goto_next()
                                                     End Function,
                                               Function() As Boolean
                                                   Return False
                                               End Function)))
        assertion.is_true(async_sync(New event_comb(Function() As Boolean
                                                        Return waitfor_yield() AndAlso
                                                               goto_next()
                                                    End Function,
                                              Function() As Boolean
                                                  Return False
                                              End Function).suppress_error()))
        Dim ec As event_comb = event_comb.failed()
        For i As Int32 = 0 To 10
            assertion.is_true(async_sync(ec.suppress_error()))
        Next
    End Sub

    <test>
    Private Shared Sub qless2_stream_push_rejects_max_size_immediately()
        Dim s As New qless2_stream(Of Byte, _8)()
        Using assertion.timelimited_operation(0, 500)
            assertion.is_false(async_sync(s.push(New Byte(7) {}, 10000)))
        End Using
        assertion.is_true(async_sync(s.push(New Byte(6) {}, 1000)))
        assertion.equal(s.size(), CULng(7))
    End Sub

    <test>
    Private Shared Sub qless2_stream_push_respects_short_and_negative_timeout()
        Dim s As New qless2_stream(Of Byte, _8)()
        Using assertion.timelimited_operation(0, 500)
            assertion.is_false(async_sync(s.push(New Byte() {1}, -1, 60000)))
        End Using
        assertion.equal(s.size(), CULng(0))

        Using assertion.timelimited_operation(0, 500)
            assertion.is_true(async_sync(s.push(New Byte(6) {}, 0, 60000)))
        End Using
        assertion.equal(s.size(), CULng(7))

        Using assertion.timelimited_operation(0, 500)
            assertion.is_false(async_sync(s.push(New Byte() {1}, 0, 60000)))
        End Using
        assertion.equal(s.size(), CULng(7))

        Using assertion.timelimited_operation(0, 2000)
            assertion.is_false(async_sync(s.push(New Byte() {1}, 50, 60000)))
        End Using
        assertion.equal(s.size(), CULng(7))
    End Sub

    <test>
    Private Shared Sub stream_send_and_receive_reject_null_and_overflow_bounds()
        Using ms As New MemoryStream()
            Dim b() As Byte = {1, 2}
            Dim r As New ref(Of UInt32)()
            assertion.is_false(async_sync(ms.send(Nothing, uint32_0, uint32_0, close_when_fail:=False)))
            assertion.is_false(async_sync(ms.send(b, uint32_1, max_uint32, close_when_fail:=False)))
            assertion.is_false(async_sync(ms.receive(Nothing, uint32_0, uint32_0, r, close_when_fail:=False)))
            assertion.is_false(async_sync(ms.receive(b, uint32_1, max_uint32, r, close_when_fail:=False)))
        End Using
    End Sub

    <test>
    Private Shared Sub udpclient_receive_timeout_preserves_caller_refs()
        Dim sentinel_bytes() As Byte = {9, 8, 7}
        Dim sentinel_ep As New Net.IPEndPoint(Net.IPAddress.Loopback, 1)
        Dim r As New ref(Of Byte())(sentinel_bytes)
        Dim ep As New ref(Of Net.IPEndPoint)(sentinel_ep)

        assertion.is_false(async_sync(DirectCast(Nothing, Net.Sockets.UdpClient).receive(r, ep)))
        assertion.reference_equal(+r, sentinel_bytes)
        assertion.reference_equal(+ep, sentinel_ep)

        Dim port1 As UInt16 = rnd_port()
        Dim port2 As UInt16 = rnd_port()
        Dim c1 As New Net.Sockets.UdpClient(port1)
        Dim c2 As New Net.Sockets.UdpClient(port2)
        Try
            Dim target As New Net.IPEndPoint(Net.IPAddress.Loopback, port1)
            assertion.is_false(async_sync(c1.receive(r, ep), 30))
            assertion.reference_equal(+r, sentinel_bytes)
            assertion.reference_equal(+ep, sentinel_ep)

            c2.Send(New Byte() {1, 2, 3, 4}, 4, target)
            sleep(80)
            assertion.reference_equal(+r, sentinel_bytes)
            assertion.reference_equal(+ep, sentinel_ep)

            c2.Send(New Byte() {5, 6, 7}, 3, target)
            assertion.is_true(async_sync(c1.receive(r, ep), 2000))
            assertion.array_equal(+r, New Byte() {5, 6, 7})
            assertion.is_not_null(+ep)
            assertion.equal((+ep).Port(), CInt(port2))

            c2.Send(New Byte() {42}, 1, target)
            assertion.is_true(async_sync(c1.receive(Nothing, Nothing), 2000))
        Finally
            c1.Close()
            c2.Close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
