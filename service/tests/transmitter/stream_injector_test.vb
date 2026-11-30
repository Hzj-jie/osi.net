
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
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
