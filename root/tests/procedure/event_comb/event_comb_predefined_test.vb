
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

    Private NotInheritable Class blocking_trackable_stream
        Inherits Stream

        Private ReadOnly started As Threading.ManualResetEvent
        Private ReadOnly unblock As Threading.ManualResetEvent
        Private ReadOnly done As Threading.ManualResetEvent
        Public flush_count As Int32
        Public dispose_count As Int32
        Public entered As Int32

        Public Sub New(ByVal started As Threading.ManualResetEvent,
                       ByVal unblock As Threading.ManualResetEvent,
                       ByVal done As Threading.ManualResetEvent)
            Me.started = started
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
                Return True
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
            Threading.Interlocked.Increment(flush_count)
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            Threading.Interlocked.Increment(entered)
            started.Set()
            Try
                unblock.WaitOne(5000)
                Return If(count > 0, 1, 0)
            Finally
                done.Set()
            End Try
        End Function

        Public Overrides Function Seek(ByVal offset As Int64, ByVal origin As SeekOrigin) As Int64
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Int64)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            Threading.Interlocked.Increment(entered)
            started.Set()
            Try
                unblock.WaitOne(5000)
            Finally
                done.Set()
            End Try
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Threading.Interlocked.Increment(dispose_count)
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Private Shared Sub verify_stream_cancel_dispose(ByVal is_receive As Boolean,
                                                    ByVal use_timeout As Boolean,
                                                    ByVal close_when_finish As Boolean,
                                                    ByVal close_when_fail As Boolean,
                                                    ByVal expected_disposes As Int32)
        Using started As New Threading.ManualResetEvent(False),
              unblock As New Threading.ManualResetEvent(False),
              done As New Threading.ManualResetEvent(False)
            Dim s As New blocking_trackable_stream(started, unblock, done)
            Dim buf(3) As Byte
            Dim res As New ref(Of UInt32)(55UI)
            Dim ec As event_comb = If(is_receive,
                                      s.receive(buf, 0UI, 4UI, res,
                                                close_when_finish:=close_when_finish,
                                                close_when_fail:=close_when_fail),
                                      s.send(buf, 0UI, 4UI,
                                             close_when_finish:=close_when_finish,
                                             close_when_fail:=close_when_fail))
            Try
                If use_timeout Then
                    assertion.is_false(async_sync(ec, 30))
                Else
                    assert_begin(ec)
                    assertion.is_true(started.WaitOne(5000))
                    ec.cancel()
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                    assertion.is_false(ec.end_result())
                End If
                assertion.equal(Threading.Interlocked.CompareExchange(s.flush_count, 0, 0), expected_disposes)
                assertion.equal(Threading.Interlocked.CompareExchange(s.dispose_count, 0, 0), expected_disposes * 2)
            Finally
                unblock.Set()
                If Threading.Interlocked.CompareExchange(s.entered, 0, 0) > 0 Then
                    assertion.is_true(done.WaitOne(5000))
                End If
                sleep(30)
            End Try
            assertion.equal(Threading.Interlocked.CompareExchange(s.flush_count, 0, 0), expected_disposes)
            assertion.equal(Threading.Interlocked.CompareExchange(s.dispose_count, 0, 0), expected_disposes * 2)
            If is_receive Then
                assertion.equal(+res, 55UI)
            End If
        End Using
    End Sub

    <test>
    Private Shared Sub stream_send_and_receive_dispose_at_most_once_on_external_cancel_and_timeout()
        For Each is_receive As Boolean In {False, True}
            For Each use_timeout As Boolean In {False, True}
                verify_stream_cancel_dispose(is_receive, use_timeout, True, False, 1)
                verify_stream_cancel_dispose(is_receive, use_timeout, False, True, 1)
                verify_stream_cancel_dispose(is_receive, use_timeout, False, False, 0)
            Next
        Next
    End Sub

    <test>
    Private Shared Sub predefined_extensions_stage_output_refs_on_null_and_timeout()
        Dim resp_ref As New ref(Of Net.WebResponse)()
        assertion.is_false(async_sync(DirectCast(Nothing, Net.WebRequest).get_response(resp_ref)))
        assertion.is_null(+resp_ref)

        Dim req_stream_sentinel As New MemoryStream()
        Try
            Dim stream_ref As New ref(Of Stream)(req_stream_sentinel)
            assertion.is_false(async_sync(DirectCast(Nothing, Net.WebRequest).get_request_stream(stream_ref)))
            assertion.reference_equal(+stream_ref, req_stream_sentinel)
        Finally
            req_stream_sentinel.Dispose()
        End Try

        Dim ctx_ref As New ref(Of Net.HttpListenerContext)()
        assertion.is_false(async_sync(DirectCast(Nothing, Net.HttpListener).get_context(ctx_ref)))
        assertion.is_null(+ctx_ref)

        Dim sent_ref As New ref(Of UInt32)(77UI)
        assertion.is_false(async_sync(DirectCast(Nothing, Net.Sockets.UdpClient).send(New Byte() {1, 2, 3}, sent_ref)))
        assertion.equal(+sent_ref, 77UI)

        Using sentinel_client As New Net.Sockets.TcpClient(),
              sentinel_socket As New Net.Sockets.Socket(Net.Sockets.AddressFamily.InterNetwork,
                                                        Net.Sockets.SocketType.Stream,
                                                        Net.Sockets.ProtocolType.Tcp)
            Dim client_ref As New ref(Of Net.Sockets.TcpClient)(sentinel_client)
            Dim socket_ref As New ref(Of Net.Sockets.Socket)(sentinel_socket)
            assertion.is_false(async_sync(DirectCast(Nothing, Net.Sockets.TcpListener).accept_tcp_client(client_ref)))
            assertion.reference_equal(+client_ref, sentinel_client)
            assertion.is_false(async_sync(DirectCast(Nothing, Net.Sockets.TcpListener).accept_socket(socket_ref)))
            assertion.reference_equal(+socket_ref, sentinel_socket)

            Dim port1 As UInt16 = rnd_port()
            Dim listener1 As New Net.Sockets.TcpListener(Net.IPAddress.Loopback, CInt(port1))
            listener1.Start()
            Try
                assertion.is_false(async_sync(listener1.accept_tcp_client(client_ref), 30))
                assertion.reference_equal(+client_ref, sentinel_client)
                Using trigger_client As New Net.Sockets.TcpClient()
                    trigger_client.Connect(Net.IPAddress.Loopback, CInt(port1))
                    sleep(80)
                End Using
                assertion.reference_equal(+client_ref, sentinel_client)

                Dim accepted_ref As New ref(Of Net.Sockets.TcpClient)()
                Dim accept_ec As event_comb = listener1.accept_tcp_client(accepted_ref)
                assert_begin(accept_ec)
                Using ok_client As New Net.Sockets.TcpClient()
                    ok_client.Connect(Net.IPAddress.Loopback, CInt(port1))
                    assertion.is_true(sleep_wait_until(Function() accept_ec.end(), 1, 5000))
                    assertion.is_true(accept_ec.end_result())
                    If assertion.is_not_null(+accepted_ref) Then
                        accepted_ref.get().Close()
                    End If
                End Using
            Finally
                listener1.Stop()
            End Try

            Dim port2 As UInt16 = rnd_port()
            Dim listener2 As New Net.Sockets.TcpListener(Net.IPAddress.Loopback, CInt(port2))
            listener2.Start()
            Try
                assertion.is_false(async_sync(listener2.accept_socket(socket_ref), 30))
                assertion.reference_equal(+socket_ref, sentinel_socket)
                Using trigger_client As New Net.Sockets.TcpClient()
                    trigger_client.Connect(Net.IPAddress.Loopback, CInt(port2))
                    sleep(80)
                End Using
                assertion.reference_equal(+socket_ref, sentinel_socket)

                Dim accepted_sock_ref As New ref(Of Net.Sockets.Socket)()
                Dim accept_sock_ec As event_comb = listener2.accept_socket(accepted_sock_ref)
                assert_begin(accept_sock_ec)
                Using ok_client As New Net.Sockets.TcpClient()
                    ok_client.Connect(Net.IPAddress.Loopback, CInt(port2))
                    assertion.is_true(sleep_wait_until(Function() accept_sock_ec.end(), 1, 5000))
                    assertion.is_true(accept_sock_ec.end_result())
                    If assertion.is_not_null(+accepted_sock_ref) Then
                        accepted_sock_ref.get().Close()
                    End If
                End Using
            Finally
                listener2.Stop()
            End Try
        End Using

        Dim udp_recv_port As UInt16 = rnd_port()
        Dim udp_send_port As UInt16 = rnd_port()
        Dim u_recv As New Net.Sockets.UdpClient(CInt(udp_recv_port))
        Dim u_send As New Net.Sockets.UdpClient(CInt(udp_send_port))
        Try
            Dim ep As New Net.IPEndPoint(Net.IPAddress.Loopback, CInt(udp_recv_port))
            assertion.is_true(async_sync(u_send.send(New Byte() {1, 2, 3}, 3UI, ep, sent_ref), 2000))
            assertion.equal(+sent_ref, 3UI)
            assertion.is_true(async_sync(u_send.send(New Byte() {4, 5}, 2UI, "127.0.0.1", udp_recv_port, Nothing), 2000))
        Finally
            u_send.Close()
            u_recv.Close()
        End Try
    End Sub

    <test>
    Private Shared Sub suppress_error_forwards_cancel_and_timeout()
        For Each use_timeout As Boolean In {False, True}
            Dim gate1 As New osi.root.event.signal_event()
            Dim inner1 As New event_comb(Function() As Boolean
                                             Return waitfor(gate1) AndAlso goto_end()
                                         End Function)
            Dim outer1 As event_comb = inner1.suppress_error()
            Try
                assert_begin(outer1)
                assertion.is_true(sleep_wait_until(Function() inner1.pending(), 1, 2000))
                If use_timeout Then
                    outer1.cancellation_control.timeout(30)
                Else
                    outer1.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() outer1.end(), 1, 2000))
                assertion.is_false(outer1.end_result())
                assertion.is_true(sleep_wait_until(Function() inner1.end(), 1, 2000))
                assertion.is_false(inner1.end_result())
            Finally
                gate1.mark()
            End Try

            Dim gate2 As New osi.root.event.signal_event()
            Dim inner2 As New event_comb(Function() As Boolean
                                             Return waitfor(gate2) AndAlso goto_end()
                                         End Function)
            Dim outer2 As event_comb = inner2.suppress_error().renew()
            Try
                assert_begin(outer2)
                assertion.is_true(sleep_wait_until(Function() inner2.pending(), 1, 2000))
                If use_timeout Then
                    outer2.cancellation_control.timeout(30)
                Else
                    outer2.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() outer2.end(), 1, 2000))
                assertion.is_false(outer2.end_result())
                assertion.is_true(sleep_wait_until(Function() inner2.end(), 1, 2000))
                assertion.is_false(inner2.end_result())
            Finally
                gate2.mark()
            End Try
        Next

        Dim already_failed As event_comb = event_comb.failed()
        Dim wrapped_failed As event_comb = already_failed.suppress_error()
        assertion.is_true(async_sync(wrapped_failed))
        assertion.is_true(async_sync(wrapped_failed.renew()))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class event_comb_of_cancel_test
    Private Shared Function blocking_ec(ByVal started As osi.root.event.signal_event,
                                        ByVal gate As osi.root.event.signal_event) As event_comb
        Return New event_comb(Function() As Boolean
                                  started.mark()
                                  Return waitfor(gate) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Sub trigger_and_assert(ByVal outer As event_comb,
                                          ByVal started As osi.root.event.signal_event,
                                          ByVal inner As ref(Of event_comb),
                                          ByVal use_timeout As Boolean)
        assert_begin(outer)
        assertion.is_true(started.wait(2000))
        assertion.is_true(sleep_wait_until(Function() Not (+inner) Is Nothing AndAlso (+inner).pending(), 1, 2000))
        If use_timeout Then
            outer.cancellation_control.timeout(30)
        Else
            outer.cancel()
        End If
        assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
        assertion.is_false(outer.end_result())
        assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
        assertion.is_false((+inner).end_result())
    End Sub

    <test>
    Private Shared Sub of_and_renew_propagate_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim gate1 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.of(
                    Function() As event_comb
                        calls.increment()
                        Dim ec As event_comb = blocking_ec(started, gate1)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+calls, 1)
            Finally
                gate1.mark()
            End Try

            Dim gate2 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim calls As New osi.root.lock.atomic_int()
                Dim template_ec As event_comb = event_comb.of(
                    Function() As event_comb
                        calls.increment()
                        Dim ec As event_comb = blocking_ec(started, gate2)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(template_ec.renew(), started, inner, use_timeout)
                assertion.equal(+calls, 1)
            Finally
                gate2.mark()
            End Try

            Dim gate3 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.of(
                    Function() As event_comb
                        If calls.increment() = 1 Then
                            Return event_comb.succeeded()
                        End If
                        Dim ec As event_comb = blocking_ec(started, gate3)
                        inner.set(ec)
                        Return ec
                    End Function).repeat(10UI)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+calls, 2)
            Finally
                gate3.mark()
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class event_comb_chain_cancel_test
    Private Shared Function blocking_ec(ByVal started As osi.root.event.signal_event,
                                        ByVal gate As osi.root.event.signal_event) As event_comb
        Return New event_comb(Function() As Boolean
                                  started.mark()
                                  Return waitfor(gate) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Sub trigger_and_assert(ByVal outer As event_comb,
                                          ByVal started As osi.root.event.signal_event,
                                          ByVal inner As ref(Of event_comb),
                                          ByVal use_timeout As Boolean)
        assert_begin(outer)
        assertion.is_true(started.wait(2000))
        assertion.is_true(sleep_wait_until(Function() Not (+inner) Is Nothing AndAlso (+inner).pending(), 1, 2000))
        If use_timeout Then
            outer.cancellation_control.timeout(30)
        Else
            outer.cancel()
        End If
        assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
        assertion.is_false(outer.end_result())
        assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
        assertion.is_false((+inner).end_result())
    End Sub

    <test>
    Private Shared Sub chain_factories_propagate_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim gate1 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim d_calls As New osi.root.lock.atomic_int()
                Dim c_calls As New osi.root.lock.atomic_int()
                Dim outer As event_comb = event_comb.chain_before(
                    Function() As Boolean
                        d_calls.increment()
                        Return True
                    End Function,
                    Function() As event_comb
                        c_calls.increment()
                        Dim ec As event_comb = blocking_ec(started, gate1)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+d_calls, 1)
                assertion.equal(+c_calls, 1)
            Finally
                gate1.mark()
            End Try

            Dim gate2 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim before_called As Boolean = False
                Dim after_called As Boolean = False
                Dim outer As event_comb = event_comb.chain_after(
                    Function() As event_comb
                        Dim ec As event_comb = blocking_ec(started, gate2)
                        inner.set(ec)
                        Return ec
                    End Function,
                    Function() As Boolean
                        before_called = True
                        Return True
                    End Function,
                    Function() As Boolean
                        after_called = True
                        Return True
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.is_false(before_called)
                assertion.is_false(after_called)
            Finally
                gate2.mark()
            End Try

            Dim gate3 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim stage2_called As Boolean = False
                Dim outer As event_comb = event_comb.chain(
                    event_comb.as_event_comb(Function() As event_comb
                                                 Return event_comb.succeeded()
                                             End Function),
                    event_comb.as_event_comb(Function() As event_comb
                                                 Dim ec As event_comb = blocking_ec(started, gate3)
                                                 inner.set(ec)
                                                 Return ec
                                             End Function),
                    event_comb.as_event_comb(Function() As event_comb
                                                 stage2_called = True
                                                 Return event_comb.succeeded()
                                             End Function))
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.is_false(stage2_called)
            Finally
                gate3.mark()
            End Try

            Dim gate4 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim max_i As Int32 = -1
                Dim after_called As Boolean = False
                Dim outer As event_comb = event_comb.chain(
                    Function() As Boolean
                        Return True
                    End Function,
                    Function(ByRef i As Int32, ByRef ec As event_comb, ByRef accept_null_ec As Boolean) As Boolean
                        max_i = i
                        accept_null_ec = False
                        If i = 0 Then
                            ec = event_comb.succeeded()
                            Return True
                        ElseIf i = 1 Then
                            ec = blocking_ec(started, gate4)
                            inner.set(ec)
                            Return True
                        End If
                        Return False
                    End Function,
                    Function() As Boolean
                        after_called = True
                        Return True
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(max_i, 1)
                assertion.is_false(after_called)
            Finally
                gate4.mark()
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class resource_export_cancel_test
    Private Shared Function can_open_exclusive(ByVal p As String) As Boolean
        Try
            Using fs As FileStream = File.Open(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
                GC.KeepAlive(fs)
            End Using
            Return True
        Catch ex As IOException
            Return False
        End Try
    End Function

    <test>
    Private Shared Sub export_and_export_exec_round_trip_and_release_handle_on_cancel_or_timeout()
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, strcat("res_export_", guid_str()))
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim ok_file As String = Path.Combine(tmp_dir, "ok.bin")
            Dim small() As Byte = {1, 2, 3, 4, 5}
            assertion.is_false(async_sync((New Byte() {}).export(ok_file, True)))
            assertion.is_true(async_sync(small.export(ok_file, True)))
            assertion.array_equal(File.ReadAllBytes(ok_file), small)
            Using fs As FileStream = File.Open(ok_file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
                assertion.equal(fs.Length, CLng(small.Length))
            End Using

            Dim exec_file As String = Path.Combine(tmp_dir, "ok_exec.bin")
            assertion.is_true(async_sync(small.export_exec(exec_file, True)))
            assertion.array_equal(File.ReadAllBytes(exec_file), small)

            Dim big(1024 * 1024 - 1) As Byte
            big(0) = 7
            big(big.Length - 1) = 9
            For Each use_exec As Boolean In New Boolean() {False, True}
                For Each use_timeout As Boolean In New Boolean() {False, True}
                    For i As Int32 = 0 To 3
                        Dim target As String = Path.Combine(tmp_dir, strcat("c_", use_exec, "_", use_timeout, "_", i, ".bin"))
                        Dim ec As event_comb = If(use_exec, big.export_exec(target, True), big.export(target, True))
                        assert_begin(ec)
                        If use_timeout Then
                            ec.cancellation_control.timeout(1)
                        Else
                            ec.cancel()
                        End If
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                        If File.Exists(target) Then
                            assertion.is_true(sleep_wait_until(Function() can_open_exclusive(target), 5, 2000))
                            File.Delete(target)
                        End If
                    Next
                Next
            Next
        Finally
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class network_extension_cancel_test
    Private Shared Sub cancel_or_timeout(ByVal ec As event_comb, ByVal use_timeout As Boolean)
        If use_timeout Then
            ec.cancellation_control.timeout(30)
        Else
            ec.cancel()
        End If
    End Sub

    <test>
    Private Shared Sub create_helpers_and_network_extensions_forward_cancel_and_timeout()
        Dim ext_type As Type = GetType(_event_comb_extensions)
        Dim create_2 As Reflection.MethodInfo = Nothing
        Dim create_3_gen As Reflection.MethodInfo = Nothing
        For Each m As Reflection.MethodInfo In ext_type.GetMethods(Reflection.BindingFlags.Static Or Reflection.BindingFlags.NonPublic)
            If m.Name = "create" Then
                If m.IsGenericMethodDefinition Then
                    create_3_gen = m
                Else
                    create_2 = m
                End If
            End If
        Next
        assertion.is_not_null(create_2)
        assertion.is_not_null(create_3_gen)
        Dim create_3 As Reflection.MethodInfo = create_3_gen.MakeGenericMethod(GetType(Int32))

        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' 1. _event_comb_extensions.create (2-arg).
            Dim g1 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = DirectCast(
                    create_2.Invoke(Nothing,
                                    New Object() {
                                        New Func(Of Boolean)(Function() True),
                                        New Func(Of event_comb)(
                                            Function() As event_comb
                                                Dim ie As New event_comb(Function() As Boolean
                                                                             started.mark()
                                                                             Return waitfor(g1) AndAlso goto_next()
                                                                         End Function,
                                                                         Function() As Boolean
                                                                             Return goto_end()
                                                                         End Function)
                                                inner.set(ie)
                                                Return ie
                                            End Function)}),
                    event_comb)
                assert_begin(outer)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner).pending(), 1, 2000))
                cancel_or_timeout(outer, use_timeout)
                assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
                assertion.is_false(outer.end_result())
                assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
                assertion.is_false((+inner).end_result())
            Finally
                g1.mark()
            End Try

            ' 2. _event_comb_extensions.create(Of T) (3-arg) preserves caller ref sentinel.
            Dim g2 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim out_ref As New ref(Of Int32)(55)
                Dim outer As event_comb = DirectCast(
                    create_3.Invoke(Nothing,
                                    New Object() {
                                        New Func(Of Boolean)(Function() True),
                                        New Func(Of ref(Of Int32), event_comb)(
                                            Function(ByVal p As ref(Of Int32)) As event_comb
                                                Dim ie As New event_comb(Function() As Boolean
                                                                             started.mark()
                                                                             Return waitfor(g2) AndAlso goto_next()
                                                                         End Function,
                                                                         Function() As Boolean
                                                                             p.set(99)
                                                                             Return goto_end()
                                                                         End Function)
                                                inner.set(ie)
                                                Return ie
                                            End Function),
                                        out_ref}),
                    event_comb)
                assert_begin(outer)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner).pending(), 1, 2000))
                cancel_or_timeout(outer, use_timeout)
                assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
                assertion.is_false(outer.end_result())
                assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
                assertion.is_false((+inner).end_result())
                assertion.equal(+out_ref, 55)
            Finally
                g2.mark()
            End Try

            ' 3. _udpclient.receive ends promptly before UdpClient.Close and preserves sentinels.
            Dim udp As New Net.Sockets.UdpClient(CInt(rnd_port()))
            Try
                Dim data_sentinel() As Byte = {7}
                Dim ep_sentinel As New Net.IPEndPoint(Net.IPAddress.Loopback, 1)
                Dim data_ref As New ref(Of Byte())(data_sentinel)
                Dim ep_ref As New ref(Of Net.IPEndPoint)(ep_sentinel)
                Dim recv_ec As event_comb = udp.receive(data_ref, ep_ref)
                assert_begin(recv_ec)
                assertion.is_true(sleep_wait_until(Function() recv_ec.pending(), 1, 2000))
                cancel_or_timeout(recv_ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() recv_ec.end(), 1, 2000))
                assertion.is_false(recv_ec.end_result())
                assertion.reference_equal(+data_ref, data_sentinel)
                assertion.reference_equal(+ep_ref, ep_sentinel)
            Finally
                udp.Close()
            End Try

            ' 4. _tcplistener.accept_tcp_client (via create(Of T)) ends before Stop and preserves sentinel.
            Dim listener As New Net.Sockets.TcpListener(Net.IPAddress.Loopback, 0)
            listener.Start()
            Try
                Dim client_ref As New ref(Of Net.Sockets.TcpClient)()
                Dim acc_ec As event_comb = listener.accept_tcp_client(client_ref)
                assert_begin(acc_ec)
                assertion.is_true(sleep_wait_until(Function() acc_ec.pending(), 1, 2000))
                cancel_or_timeout(acc_ec, use_timeout)
                assertion.is_true(sleep_wait_until(Function() acc_ec.end(), 1, 2000))
                assertion.is_false(acc_ec.end_result())
                assertion.is_true(client_ref.empty())
            Finally
                listener.Stop()
            End Try

            ' 5. _webrequest.get_response(HttpWebRequest, ref(Of HttpWebResponse)).
            Dim http_listener As New Net.Sockets.TcpListener(Net.IPAddress.Loopback, 0)
            http_listener.Start()
            Dim port As Int32 = DirectCast(http_listener.LocalEndpoint, Net.IPEndPoint).Port
            Using accepted As New Threading.ManualResetEvent(False), release As New Threading.ManualResetEvent(False)
                Dim srv As Threading.Tasks.Task = Threading.Tasks.Task.Run(
                    Sub()
                        Try
                            Using tc As Net.Sockets.TcpClient = http_listener.AcceptTcpClient()
                                accepted.Set()
                                release.WaitOne(5000)
                            End Using
                        Catch
                        End Try
                    End Sub)
#Disable Warning SYSLIB0014
                Dim req As Net.HttpWebRequest = DirectCast(Net.WebRequest.Create(strcat("http://127.0.0.1:", port, "/")),
                                                           Net.HttpWebRequest)
#Enable Warning SYSLIB0014
                Try
                    Dim resp_ref As New ref(Of Net.HttpWebResponse)()
                    Dim resp_ec As event_comb = req.get_response(resp_ref)
                    assert_begin(resp_ec)
                    assertion.is_true(accepted.WaitOne(2000))
                    assertion.is_true(sleep_wait_until(Function() resp_ec.pending(), 1, 2000))
                    cancel_or_timeout(resp_ec, use_timeout)
                    assertion.is_true(sleep_wait_until(Function() resp_ec.end(), 1, 2000))
                    assertion.is_false(resp_ec.end_result())
                    assertion.is_true(resp_ref.empty())
                Finally
                    req.Abort()
                    release.Set()
                    http_listener.Stop()
                    Try
                        srv.Wait(5000)
                    Catch
                    End Try
                End Try
            End Using
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
