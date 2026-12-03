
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

    Private NotInheritable Class failing_or_slow_read_stream
        Inherits Stream

        Private ReadOnly fail_read As Boolean
        Private ReadOnly unblock As Threading.ManualResetEvent
        Private ReadOnly done As Threading.ManualResetEvent
        Public entered As Int32

        Public Sub New(ByVal fail_read As Boolean,
                       Optional ByVal unblock As Threading.ManualResetEvent = Nothing,
                       Optional ByVal done As Threading.ManualResetEvent = Nothing)
            Me.fail_read = fail_read
            Me.unblock = unblock
            Me.done = done
        End Sub

        Public Overrides ReadOnly Property CanRead() As Boolean
            Get
                Return True
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property Length() As Int64
            Get
                Return 4
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                Return 0
            End Get
            Set(ByVal value As Int64)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            Threading.Interlocked.Increment(entered)
            Try
                If fail_read Then
                    Throw New IOException("boom")
                End If
                If Not unblock Is Nothing Then
                    unblock.WaitOne(5000)
                End If
                If count > 0 Then
                    buffer(offset) = 1
                    Return 1
                End If
                Return 0
            Finally
                If Not done Is Nothing Then
                    done.Set()
                End If
            End Try
        End Function

        Public Overrides Function Seek(ByVal offset As Int64, ByVal origin As SeekOrigin) As Int64
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Int64)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            Throw New NotSupportedException()
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Throw New InvalidOperationException("dispose failed")
        End Sub
    End Class

    <test>
    Private Shared Sub stream_receive_swallows_dispose_failure_and_preserves_result_on_timeout()
        Dim buf(3) As Byte
        Dim res As New ref(Of UInt32)(77UI)
        Dim failing As New failing_or_slow_read_stream(True)
        assertion.is_false(async_sync(failing.receive(buf, 0UI, 4UI, res, close_when_fail:=True)))
        assertion.equal(+res, 77UI)

        Using unblock As New Threading.ManualResetEvent(False),
              done As New Threading.ManualResetEvent(False)
            Dim slow As New failing_or_slow_read_stream(False, unblock, done)
            res.set(88UI)
            Try
                assertion.is_false(async_sync(slow.receive(buf, 0UI, 4UI, res, rate_sec:=max_uint32, close_when_fail:=True)))
            Finally
                unblock.Set()
                If Threading.Interlocked.CompareExchange(slow.entered, 0, 0) > 0 Then
                    assertion.is_true(done.WaitOne(5000))
                End If
            End Try
            sleep(30)
            assertion.equal(+res, 88UI)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
