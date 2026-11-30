
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Net
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

Public Class client_rr_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.equal(generate_url("abc", 80, ""), "http://abc")
        assertion.equal(generate_url("abc", 80, Nothing), "http://abc")
        assertion.equal(generate_url("abc", 81, ""), "http://abc:81")
        assertion.equal(generate_url("abc", 81, Nothing), "http://abc:81")
        assertion.equal(generate_url("abc", 80, "abc"), "http://abc/abc")
        assertion.equal(generate_url("abc", 81, "abc"), "http://abc:81/abc")
        Return True
    End Function
End Class

<test>
Public NotInheritable Class client_rr_behavior_test
    Private NotInheritable Class slow_read_stream
        Inherits Stream

        Private ReadOnly data() As Byte
        Private ReadOnly unblock As ManualResetEvent
        Private ReadOnly done As ManualResetEvent
        Public ReadOnly entered As New atomic_int()
        Private pos As Int32

        Public Sub New(ByVal data() As Byte, ByVal unblock As ManualResetEvent, ByVal done As ManualResetEvent)
            Me.data = data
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
                Return data.Length()
            End Get
        End Property

        Public Overrides Property Position() As Int64
            Get
                Return pos
            End Get
            Set(ByVal value As Int64)
                Throw New NotSupportedException()
            End Set
        End Property

        Public Overrides Sub Flush()
        End Sub

        Public Overrides Function Read(ByVal buffer() As Byte, ByVal offset As Int32, ByVal count As Int32) As Int32
            entered.increment()
            Try
                unblock.WaitOne(CInt(seconds_to_milliseconds(5)))
                Dim n As Int32 = Math.Min(count, data.Length() - pos)
                If n > 0 Then
                    System.Array.Copy(data, pos, buffer, offset, n)
                    pos += n
                End If
                Return n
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
            Throw New NotSupportedException()
        End Sub
    End Class

    <test>
    Private Shared Sub write_request_body_counted_respects_receive_rate_sec()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(5))})
        Dim received_body() As Byte = Nothing
        AddHandler http_listener_context_handle.[New](s).handle_context,
            Sub(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
                Dim body_ref As New ref(Of Byte())()
                Dim rec As event_comb = Nothing
                ec = New event_comb(Function() As Boolean
                                        rec = ctx.Request().read_request_body(body_ref, link_status.null)
                                        Return waitfor(rec, seconds_to_milliseconds(5)) AndAlso goto_next()
                                    End Function,
                                    Function() As Boolean
                                        received_body = +body_ref
                                        ctx.Response().StatusCode() = HttpStatusCode.OK
                                        ctx.Response().StatusDescription() = "OK"
                                        Return goto_end()
                                    End Function)
            End Sub

        If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
            Dim unblock As New ManualResetEvent(False)
            Dim done As New ManualResetEvent(False)
            Try
                Dim payload() As Byte = {10, 20, 30, 40, 50, 60, 70, 80}
#Disable Warning SYSLIB0014
                Dim slow_req As HttpWebRequest = CType(WebRequest.Create(strcat("http://localhost:", port, "/")), HttpWebRequest)
#Enable Warning SYSLIB0014
                slow_req.Method() = "POST"
                Dim slow As New slow_read_stream(payload, unblock, done)
                Try
                    assertion.is_false(async_sync(slow_req.write_request_body(slow,
                                                                              CULng(payload.Length()),
                                                                              CUInt(payload.Length()),
                                                                              uint32_0,
                                                                              max_uint32,
                                                                              True)))
                Finally
                    unblock.Set()
                    If +slow.entered > 0 Then
                        done.WaitOne(CInt(seconds_to_milliseconds(5)))
                    End If
                    slow.Dispose()
                End Try

#Disable Warning SYSLIB0014
                Dim fast_req As HttpWebRequest = CType(WebRequest.Create(strcat("http://localhost:", port, "/")), HttpWebRequest)
#Enable Warning SYSLIB0014
                fast_req.Method() = "POST"
                Dim fast As New MemoryStream(payload)
                assertion.is_true(async_sync(fast_req.write_request_body(fast,
                                                                         CULng(payload.Length()),
                                                                         CUInt(payload.Length()),
                                                                         uint32_0,
                                                                         uint32_0,
                                                                         True)))
                Dim resp As New ref(Of WebResponse)()
                If assertion.is_true(async_sync(fast_req.get_response(resp), seconds_to_milliseconds(5))) AndAlso
                   assertion.is_not_null(+resp) Then
                    resp.get().Close()
                    assertion.array_equal(received_body, payload)
                End If
            Finally
                unblock.Set()
                s.stop(CUInt(seconds_to_milliseconds(30)))
                unblock.Close()
                done.Close()
            End Try
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
