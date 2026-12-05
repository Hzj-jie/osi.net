
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

<test>
Public NotInheritable Class stream_injector_test
    Private NotInheritable Class recording_stream_injector
        Implements stream_injector

        Public last_stream As Stream
        Public last_len As UInt32

        Public Function send(ByVal s As Stream, ByVal len As UInt32) As event_comb Implements stream_injector.send
            last_stream = s
            last_len = len
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class fake_stream
        Inherits Stream

        Private ReadOnly seekable As Boolean
        Private ReadOnly total_len As Int64
        Private pos As Int64

        Public Sub New(ByVal seekable As Boolean, ByVal total_len As Int64, ByVal pos As Int64)
            Me.seekable = seekable
            Me.total_len = total_len
            Me.pos = pos
        End Sub

        Public Overrides ReadOnly Property CanRead() As Boolean
            Get
                Return True
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek() As Boolean
            Get
                Return seekable
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property Length() As Int64
            Get
                If Not seekable Then
                    Throw New NotSupportedException()
                End If
                Return total_len
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                If Not seekable Then
                    Throw New NotSupportedException()
                End If
                Return pos
            End Get
            Set(ByVal value As Int64)
                If Not seekable Then
                    Throw New NotSupportedException()
                End If
                pos = value
            End Set
        End Property

        Public Overrides Sub Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            Return 0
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
    End Class

    <test>
    Private Shared Sub send_stream_respects_position_seekability_and_uint32_cap()
        Dim inj As New recording_stream_injector()

        assertion.is_true(async_sync(inj.send(DirectCast(Nothing, Stream))))
        assertion.is_null(inj.last_stream)
        assertion.equal(inj.last_len, uint32_0)

        Using ms As New MemoryStream(New Byte(9) {})
            assertion.is_true(async_sync(inj.send(ms)))
            assertion.reference_equal(inj.last_stream, ms)
            assertion.equal(inj.last_len, CUInt(10))

            ms.Position = 4
            assertion.is_true(async_sync(inj.send(ms)))
            assertion.equal(inj.last_len, CUInt(6))

            ms.Position = 10
            assertion.is_true(async_sync(inj.send(ms)))
            assertion.equal(inj.last_len, uint32_0)
        End Using

        Using non_seekable As New fake_stream(False, 0, 0)
            assertion.is_true(async_sync(inj.send(non_seekable)))
            assertion.reference_equal(inj.last_stream, non_seekable)
            assertion.equal(inj.last_len, max_uint32)
        End Using

        Dim large_len As Int64 = CLng(max_uint32) + 100L
        Using huge As New fake_stream(True, large_len, 0)
            assertion.is_true(async_sync(inj.send(huge)))
            assertion.equal(inj.last_len, max_uint32)

            huge.Position = 50L
            assertion.is_true(async_sync(inj.send(huge)))
            assertion.equal(inj.last_len, max_uint32)

            huge.Position = large_len - 10L
            assertion.is_true(async_sync(inj.send(huge)))
            assertion.equal(inj.last_len, CUInt(10))

            huge.Position = large_len + 20L
            assertion.is_true(async_sync(inj.send(huge)))
            assertion.equal(inj.last_len, uint32_0)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class stream_flow_adapter_test
    Private NotInheritable Class configurable_stream
        Inherits Stream

        Private ReadOnly can_read As Boolean
        Private ReadOnly can_write As Boolean
        Private ReadOnly can_seek As Boolean
        Private ReadOnly throw_on_flush As Exception
        Private ReadOnly throw_on_read As Exception
        Private ReadOnly throw_on_write As Exception
        Public flush_called As Boolean
        Public closed As Boolean
        Public disposed As Boolean

        Public Sub New(ByVal can_read As Boolean,
                       ByVal can_write As Boolean,
                       ByVal can_seek As Boolean,
                       Optional ByVal throw_on_flush As Exception = Nothing,
                       Optional ByVal throw_on_read As Exception = Nothing,
                       Optional ByVal throw_on_write As Exception = Nothing)
            Me.can_read = can_read
            Me.can_write = can_write
            Me.can_seek = can_seek
            Me.throw_on_flush = throw_on_flush
            Me.throw_on_read = throw_on_read
            Me.throw_on_write = throw_on_write
        End Sub

        Public Overrides ReadOnly Property CanRead() As Boolean
            Get
                Return can_read
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek() As Boolean
            Get
                Return can_seek
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return can_write
            End Get
        End Property

        Public Overrides ReadOnly Property Length() As Int64
            Get
                Throw New NotSupportedException()
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                Throw New NotSupportedException()
            End Get
            Set(ByVal value As Int64)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
            flush_called = True
            If Not throw_on_flush Is Nothing Then
                Throw throw_on_flush
            End If
        End Sub

        Public Overrides Sub Close()
            closed = True
            MyBase.Close()
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            disposed = True
            MyBase.Dispose(disposing)
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            If Not throw_on_read Is Nothing Then
                Throw throw_on_read
            End If
            Return 0
        End Function

        Public Overrides Function Seek(ByVal offset As Int64, ByVal origin As SeekOrigin) As Int64
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Int64)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            If Not throw_on_write Is Nothing Then
                Throw throw_on_write
            End If
        End Sub
    End Class

    <test>
    Private Shared Sub stream_indicator_rejects_closed_and_write_only_streams()
        Dim pending As Boolean = False

        Dim null_ind As New stream_flow_adapter.stream_indicator(Nothing)
        assertion.is_false(null_ind.indicate(pending))

        Dim ms As New MemoryStream(New Byte() {1, 2, 3})
        Dim ms_ind As New stream_flow_adapter.stream_indicator(ms)
        assertion.is_true(ms_ind.indicate(pending))
        assertion.is_true(pending)

        ms.Position = 3
        assertion.is_true(ms_ind.indicate(pending))
        assertion.is_false(pending)

        ms.Dispose()
        pending = False
        assertion.is_false(ms_ind.indicate(pending))
        assertion.is_false(pending)

        Using write_only As New configurable_stream(False, True, False)
            Dim wo_ind As New stream_flow_adapter.stream_indicator(write_only)
            pending = False
            assertion.is_false(wo_ind.indicate(pending))
            assertion.is_false(pending)
        End Using

        Using non_seekable_readable As New configurable_stream(True, False, False)
            Dim ns_ind As New stream_flow_adapter.stream_indicator(non_seekable_readable)
            pending = False
            assertion.is_true(ns_ind.indicate(pending))
            assertion.is_true(pending)
        End Using
    End Sub

    <test>
    Private Shared Sub disposer_skips_flush_on_readonly_and_closes_on_flush_exception()
        Dim ro As New configurable_stream(True, False, False, New NotSupportedException())
        Dim ro_ex As Exception = Nothing
        Dim ro_adapter As New stream_flow_adapter(ro, close_stream_when_finish:=True)
        AddHandler ro_adapter.dispose_exception,
                   Sub(ex As Exception)
                       ro_ex = ex
                   End Sub
        ro_adapter.Dispose()
        assertion.is_null(ro_ex)
        assertion.is_false(ro.flush_called)
        assertion.is_true(ro.closed)
        assertion.is_true(ro.disposed)

        Dim rw As New configurable_stream(False, True, False, New IOException("flush failed"))
        Dim rw_ex As Exception = Nothing
        Dim rw_adapter As New stream_flow_adapter(rw, close_stream_when_finish:=True)
        AddHandler rw_adapter.dispose_exception,
                   Sub(ex As Exception)
                       rw_ex = ex
                   End Sub
        rw_adapter.Dispose()
        assertion.is_true(TypeOf rw_ex Is IOException)
        assertion.is_true(rw.flush_called)
        assertion.is_true(rw.closed)
        assertion.is_true(rw.disposed)
    End Sub

    <test>
    Private Shared Sub send_and_receive_failure_respect_close_stream_when_finish()
        Dim send_keep As New configurable_stream(True, True, False, throw_on_write:=New IOException("write failed"))
        Dim send_keep_adapter As New stream_flow_adapter(send_keep, close_stream_when_finish:=False)
        assertion.is_false(async_sync(send_keep_adapter.send(New Byte() {1, 2, 3}, uint32_0, CUInt(3))))
        assertion.is_false(send_keep.closed)
        assertion.is_false(send_keep.disposed)
        send_keep_adapter.Dispose()
        assertion.is_false(send_keep.closed)
        assertion.is_false(send_keep.disposed)

        Dim recv_keep As New configurable_stream(True, True, False, throw_on_read:=New IOException("read failed"))
        Dim recv_keep_adapter As New stream_flow_adapter(recv_keep, close_stream_when_finish:=False)
        Dim r1 As New ref(Of UInt32)()
        assertion.is_false(async_sync(recv_keep_adapter.receive(New Byte(3) {}, uint32_0, CUInt(4), r1)))
        assertion.is_false(recv_keep.closed)
        assertion.is_false(recv_keep.disposed)
        recv_keep_adapter.Dispose()
        assertion.is_false(recv_keep.closed)
        assertion.is_false(recv_keep.disposed)

        Dim send_close As New configurable_stream(True, True, False, throw_on_write:=New IOException("write failed"))
        Dim send_close_adapter As New stream_flow_adapter(send_close, close_stream_when_finish:=True)
        assertion.is_false(async_sync(send_close_adapter.send(New Byte() {1, 2, 3}, uint32_0, CUInt(3))))
        assertion.is_true(send_close.closed)
        assertion.is_true(send_close.disposed)
        send_close_adapter.Dispose()

        Dim recv_close As New configurable_stream(True, True, False, throw_on_read:=New IOException("read failed"))
        Dim recv_close_adapter As New stream_flow_adapter(recv_close, close_stream_when_finish:=True)
        Dim r2 As New ref(Of UInt32)()
        assertion.is_false(async_sync(recv_close_adapter.receive(New Byte(3) {}, uint32_0, CUInt(4), r2)))
        assertion.is_true(recv_close.closed)
        assertion.is_true(recv_close.disposed)
        recv_close_adapter.Dispose()
    End Sub

    Private NotInheritable Class blocking_trackable_stream
        Inherits Stream

        Private ReadOnly can_read_flag As Boolean
        Private ReadOnly can_write_flag As Boolean
        Private ReadOnly payload() As Byte
        Public ReadOnly started As New ManualResetEvent(False)
        Public ReadOnly gate As New ManualResetEvent(False)
        Public ReadOnly done As New ManualResetEvent(False)
        Public ReadOnly flush_count As New atomic_int()
        Public ReadOnly close_count As New atomic_int()
        Public ReadOnly dispose_count As New atomic_int()

        Public Sub New(ByVal can_read_flag As Boolean,
                       ByVal can_write_flag As Boolean,
                       Optional ByVal payload() As Byte = Nothing)
            Me.can_read_flag = can_read_flag
            Me.can_write_flag = can_write_flag
            Me.payload = payload
        End Sub

        Public Overrides ReadOnly Property CanRead() As Boolean
            Get
                Return can_read_flag
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek() As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite() As Boolean
            Get
                Return can_write_flag
            End Get
        End Property

        Public Overrides ReadOnly Property Length() As Int64
            Get
                Throw New NotSupportedException()
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                Throw New NotSupportedException()
            End Get
            Set(ByVal value As Int64)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
            flush_count.increment()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            started.Set()
            gate.WaitOne(10000)
            Dim n As Int32 = 0
            If Not payload Is Nothing Then
                n = Math.Min(count, payload.Length)
                Array.Copy(payload, 0, buffer, offset, n)
            End If
            done.Set()
            Return n
        End Function

        Public Overrides Function Seek(ByVal offset As Int64, ByVal origin As SeekOrigin) As Int64
            Throw New NotSupportedException()
        End Function

        Public Overrides Sub SetLength(ByVal value As Int64)
            Throw New NotSupportedException()
        End Sub

        Public Overrides Sub Write(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32)
            started.Set()
            gate.WaitOne(10000)
            done.Set()
        End Sub

        Public Overrides Sub Close()
            close_count.increment()
            MyBase.Close()
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            dispose_count.increment()
            MyBase.Dispose(disposing)
        End Sub

        Public Sub release_events()
            started.Close()
            gate.Close()
            done.Close()
        End Sub
    End Class

    <test>
    Private Shared Sub extension_methods_dispose_on_cancel_and_stage_receive_result()
        For Each close_flag As Boolean In New Boolean() {False, True}
            ' 1. copy_to with explicit count.
            Dim src1 As New blocking_trackable_stream(True, False, New Byte() {1, 2, 3, 4})
            Dim dst1 As New blocking_trackable_stream(False, True)
            Try
                Dim ec As event_comb = _stream_flow_adapter.copy_to(src1,
                                                                    dst1,
                                                                    CULng(4),
                                                                    close_input_stream:=close_flag,
                                                                    close_output_stream:=close_flag)
                assert_begin(ec)
                assertion.is_true(src1.started.WaitOne(5000))
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                assertion.is_false(ec.end_result())
                If close_flag Then
                    assertion.more(+src1.close_count, 0)
                    assertion.more(+src1.dispose_count, 0)
                    assertion.equal(+dst1.flush_count, 1)
                    assertion.more(+dst1.close_count, 0)
                    assertion.more(+dst1.dispose_count, 0)
                Else
                    assertion.equal(+src1.close_count, 0)
                    assertion.equal(+src1.dispose_count, 0)
                    assertion.equal(+dst1.flush_count, 0)
                    assertion.equal(+dst1.close_count, 0)
                    assertion.equal(+dst1.dispose_count, 0)
                End If
            Finally
                src1.gate.Set()
                dst1.gate.Set()
                If src1.started.WaitOne(0) Then
                    assertion.is_true(src1.done.WaitOne(5000))
                End If
                sleep(30)
                If Not close_flag Then
                    assertion.equal(+src1.close_count, 0)
                    assertion.equal(+dst1.close_count, 0)
                Else
                    assertion.equal(+dst1.flush_count, 1)
                End If
                src1.release_events()
                dst1.release_events()
            End Try

            ' 2. copy_to without explicit count (timeout).
            Dim src2 As New blocking_trackable_stream(True, False, New Byte() {1, 2, 3, 4})
            Dim dst2 As New blocking_trackable_stream(False, True)
            Try
                Dim ec As event_comb = _stream_flow_adapter.copy_to(src2,
                                                                    dst2,
                                                                    buff_size:=CUInt(16),
                                                                    close_input_stream:=close_flag,
                                                                    close_output_stream:=close_flag)
                assert_begin(ec)
                assertion.is_true(src2.started.WaitOne(5000))
                ec.cancellation_control.timeout(30)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                assertion.is_false(ec.end_result())
                If close_flag Then
                    assertion.more(+src2.close_count, 0)
                    assertion.equal(+dst2.flush_count, 1)
                    assertion.more(+dst2.close_count, 0)
                Else
                    assertion.equal(+src2.close_count, 0)
                    assertion.equal(+dst2.flush_count, 0)
                    assertion.equal(+dst2.close_count, 0)
                End If
            Finally
                src2.gate.Set()
                dst2.gate.Set()
                If src2.started.WaitOne(0) Then
                    assertion.is_true(src2.done.WaitOne(5000))
                End If
                sleep(30)
                If Not close_flag Then
                    assertion.equal(+src2.close_count, 0)
                    assertion.equal(+dst2.close_count, 0)
                End If
                src2.release_events()
                dst2.release_events()
            End Try

            ' 3. send extension.
            Dim dst3 As New blocking_trackable_stream(False, True)
            Try
                Dim ec As event_comb = _stream_flow_adapter.send(dst3,
                                                                 New Byte() {1, 2, 3, 4},
                                                                 uint32_0,
                                                                 CUInt(4),
                                                                 close_stream:=close_flag)
                assert_begin(ec)
                assertion.is_true(dst3.started.WaitOne(5000))
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                assertion.is_false(ec.end_result())
                If close_flag Then
                    assertion.equal(+dst3.flush_count, 1)
                    assertion.more(+dst3.close_count, 0)
                    assertion.more(+dst3.dispose_count, 0)
                Else
                    assertion.equal(+dst3.flush_count, 0)
                    assertion.equal(+dst3.close_count, 0)
                    assertion.equal(+dst3.dispose_count, 0)
                End If
            Finally
                dst3.gate.Set()
                If dst3.started.WaitOne(0) Then
                    assertion.is_true(dst3.done.WaitOne(5000))
                End If
                sleep(30)
                If Not close_flag Then
                    assertion.equal(+dst3.flush_count, 0)
                    assertion.equal(+dst3.close_count, 0)
                End If
                dst3.release_events()
            End Try

            ' 4. 5-arg receive extension.
            Dim src4 As New blocking_trackable_stream(True, False, New Byte() {1, 2, 3, 4})
            Try
                Dim ec As event_comb = _stream_flow_adapter.receive(src4,
                                                                    New Byte(3) {},
                                                                    uint32_0,
                                                                    CUInt(4),
                                                                    close_stream:=close_flag)
                assert_begin(ec)
                assertion.is_true(src4.started.WaitOne(5000))
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                assertion.is_false(ec.end_result())
                If close_flag Then
                    assertion.more(+src4.close_count, 0)
                    assertion.more(+src4.dispose_count, 0)
                Else
                    assertion.equal(+src4.close_count, 0)
                    assertion.equal(+src4.dispose_count, 0)
                End If
            Finally
                src4.gate.Set()
                If src4.started.WaitOne(0) Then
                    assertion.is_true(src4.done.WaitOne(5000))
                End If
                sleep(30)
                If Not close_flag Then
                    assertion.equal(+src4.close_count, 0)
                End If
                src4.release_events()
            End Try

            ' 5. 6-arg receive extension preserves caller result sentinel on cancel.
            Dim src5 As New blocking_trackable_stream(True, False, New Byte() {1, 2, 3, 4})
            Dim res5 As New ref(Of UInt32)(77UI)
            Try
                Dim ec As event_comb = _stream_flow_adapter.receive(src5,
                                                                    New Byte(3) {},
                                                                    uint32_0,
                                                                    CUInt(4),
                                                                    res5,
                                                                    close_stream:=close_flag)
                assert_begin(ec)
                assertion.is_true(src5.started.WaitOne(5000))
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                assertion.is_false(ec.end_result())
                assertion.equal(+res5, 77UI)
                If close_flag Then
                    assertion.more(+src5.close_count, 0)
                    assertion.more(+src5.dispose_count, 0)
                Else
                    assertion.equal(+src5.close_count, 0)
                    assertion.equal(+src5.dispose_count, 0)
                End If
            Finally
                src5.gate.Set()
                If src5.started.WaitOne(0) Then
                    assertion.is_true(src5.done.WaitOne(5000))
                End If
                sleep(30)
                assertion.equal(+res5, 77UI)
                If Not close_flag Then
                    assertion.equal(+src5.close_count, 0)
                End If
                src5.release_events()
            End Try
        Next

        ' Normal 6-arg receive commits byte count.
        Using ms As New MemoryStream(New Byte() {10, 20, 30, 40})
            Dim out_buf(3) As Byte
            Dim got As New ref(Of UInt32)(77UI)
            assertion.is_true(async_sync(_stream_flow_adapter.receive(ms, out_buf, uint32_0, CUInt(4), got)))
            assertion.equal(+got, CUInt(4))
            assertion.array_equal(out_buf, New Byte() {10, 20, 30, 40})
        End Using
    End Sub

    Private NotInheritable Class tracking_memory_stream
        Inherits MemoryStream

        Public ReadOnly close_count As New atomic_int()

        Public Sub New(ByVal data() As Byte)
            MyBase.New(data)
        End Sub

        Public Overrides Sub Close()
            close_count.increment()
            MyBase.Close()
        End Sub
    End Class

    <test>
    Private Shared Sub premature_eof_fails_flow_and_counted_operations_while_uncounted_succeeds()
        Using assertion.timelimited_operation(0, 2000)
            For Each close_flag As Boolean In New Boolean() {False, True}
                Using ms As New tracking_memory_stream(New Byte() {1, 2})
                    Using adapter As New stream_flow_adapter(ms, close_stream_when_finish:=close_flag)
                        Dim buf(3) As Byte
                        Dim got As New ref(Of UInt32)(77UI)
                        assertion.is_true(async_sync(adapter.receive(buf, uint32_0, 4UI, got)))
                        assertion.equal(+got, 2UI)
                        assertion.equal(buf(0), CByte(1))
                        assertion.equal(buf(1), CByte(2))

                        got.set(77UI)
                        assertion.is_false(async_sync(adapter.receive(buf, uint32_0, 4UI, got)))
                        assertion.equal(+got, 77UI)
                        If close_flag Then
                            assertion.more(+ms.close_count, 0)
                        Else
                            assertion.equal(+ms.close_count, 0)
                        End If
                    End Using
                End Using

                Using empty_ms As New tracking_memory_stream(New Byte() {})
                    Using adapter As New stream_flow_adapter(empty_ms, close_stream_when_finish:=close_flag)
                        Dim got As New ref(Of UInt32)(77UI)
                        assertion.is_true(async_sync(adapter.receive(New Byte(0) {}, uint32_0, uint32_0, got)))
                        assertion.equal(+got, uint32_0)
                        assertion.equal(+empty_ms.close_count, 0)
                    End Using
                End Using

                Using src As New tracking_memory_stream(New Byte() {1, 2})
                    Using dst As New MemoryStream()
                        assertion.is_false(async_sync(_stream_flow_adapter.copy_to(src,
                                                                                   dst,
                                                                                   5UL,
                                                                                   close_input_stream:=close_flag)))
                        If close_flag Then
                            assertion.more(+src.close_count, 0)
                        Else
                            assertion.equal(+src.close_count, 0)
                        End If
                    End Using
                End Using

                Using src As New tracking_memory_stream(New Byte() {1, 2})
                    assertion.is_false(async_sync(_stream_flow_adapter.receive(src,
                                                                               New Byte(4) {},
                                                                               uint32_0,
                                                                               5UI,
                                                                               close_stream:=close_flag)))
                    If close_flag Then
                        assertion.more(+src.close_count, 0)
                    Else
                        assertion.equal(+src.close_count, 0)
                    End If
                End Using
            Next

            For Each payload As Byte() In New Byte()() {New Byte() {5, 6}, New Byte() {}}
                Using src As New MemoryStream(payload)
                    Using dst As New MemoryStream()
                        Dim copied As New ref(Of UInt64)(uint64_0)
                        assertion.is_true(async_sync(_stream_flow_adapter.copy_to(src, dst, result:=copied)))
                        assertion.equal(+copied, CULng(payload.Length))
                        assertion.array_equal(dst.ToArray(), payload)
                    End Using
                End Using
            Next

            Using empty_src As New MemoryStream(New Byte() {})
                Dim got As New ref(Of UInt32)(77UI)
                assertion.is_true(async_sync(_stream_flow_adapter.receive(empty_src, New Byte(3) {}, uint32_0, 4UI, got)))
                assertion.equal(+got, uint32_0)
            End Using
        End Using
    End Sub

    <test>
    Private Shared Sub adapter_send_and_receive_forward_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each close_flag As Boolean In New Boolean() {False, True}
                Dim dst As New blocking_trackable_stream(False, True)
                Dim sent As New ref(Of UInt32)(88UI)
                Try
                    Using adapter As New stream_flow_adapter(dst, close_stream_when_finish:=close_flag)
                        Dim ec As event_comb = adapter.send(New Byte() {1, 2, 3, 4}, uint32_0, 4UI, sent)
                        assert_begin(ec)
                        assertion.is_true(dst.started.WaitOne(2000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                        assertion.is_false(ec.end_result())
                        assertion.equal(+sent, 88UI)
                        If close_flag Then
                            assertion.more(+dst.close_count, 0)
                        Else
                            assertion.equal(+dst.close_count, 0)
                        End If
                    End Using
                Finally
                    dst.gate.Set()
                    If dst.started.WaitOne(0) Then
                        assertion.is_true(dst.done.WaitOne(5000))
                    End If
                    sleep(30)
                    assertion.equal(+sent, 88UI)
                    If Not close_flag Then
                        assertion.equal(+dst.close_count, 0)
                    End If
                    dst.release_events()
                End Try

                Dim src As New blocking_trackable_stream(True, False, New Byte() {1, 2, 3, 4})
                Dim got As New ref(Of UInt32)(99UI)
                Try
                    Using adapter As New stream_flow_adapter(src, close_stream_when_finish:=close_flag)
                        Dim ec As event_comb = adapter.receive(New Byte(3) {}, uint32_0, 4UI, got)
                        assert_begin(ec)
                        assertion.is_true(src.started.WaitOne(2000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                        assertion.is_false(ec.end_result())
                        assertion.equal(+got, 99UI)
                        If close_flag Then
                            assertion.more(+src.close_count, 0)
                        Else
                            assertion.equal(+src.close_count, 0)
                        End If
                    End Using
                Finally
                    src.gate.Set()
                    If src.started.WaitOne(0) Then
                        assertion.is_true(src.done.WaitOne(5000))
                    End If
                    sleep(30)
                    assertion.equal(+got, 99UI)
                    If Not close_flag Then
                        assertion.equal(+src.close_count, 0)
                    End If
                    src.release_events()
                End Try
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
