
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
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

    Private Sub New()
    End Sub
End Class
