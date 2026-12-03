
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.http
Imports osi.service.transmitter

Public Class http_server_test
    Inherits processor_measured_case_wrapper

    Public Sub New()
        MyBase.New(New http_server_case())
    End Sub

    Private Class http_server_case
        Inherits [case]

        Private Shared ReadOnly repeat As Int32 = 2
        Private Shared ReadOnly parallel As Int32 = 8
        Private Shared ReadOnly iteration As Int32 = 1024
        Private Shared ReadOnly enc As Encoding
        Private ReadOnly port As UInt16
        Private ReadOnly request_times As atomic_int
        Private ReadOnly response_times As atomic_int
        Private started As Boolean = False

        Shared Sub New()
            ServicePointManager.DefaultConnectionLimit() = max_int32
            'ServicePointManager.UseNagleAlgorithm() = False
            parallel <<= If(isdebugbuild(), 0, 1)
            iteration <<= If(isdebugbuild(), 0, 4)
            repeat <<= If(isdebugbuild(), 0, 1)
            enc = default_encoding
        End Sub

        Public Sub New()
            port = rnd_port()
            request_times = New atomic_int()
            response_times = New atomic_int()
        End Sub

        Private Sub handle_context(ByVal ctx As HttpListenerContext, ByRef ec As event_comb)
            ec = New event_comb(Function() As Boolean
                                    If ctx Is Nothing Then
                                        Return False
                                    Else
                                        Dim buff() As Byte = Nothing
                                        buff = enc.GetBytes(Convert.ToString(request_times.increment()))
                                        ctx.Response().StatusCode() = HttpStatusCode.OK
                                        ctx.Response().StatusDescription() = "OK"
                                        Return waitfor(ctx.Response().write_response(buff,
                                                                                     0,
                                                                                     array_size(buff),
                                                                                     link_status.null)) AndAlso
                                               goto_end()
                                    End If
                                End Function)
        End Sub

        Private Function send_request() As event_comb
            Dim i As Int32 = 0
            Dim w As WebRequest = Nothing
            Dim ec As event_comb = Nothing
            Dim resp As ref(Of WebResponse) = Nothing
            Dim buff() As Byte = Nothing
            Return New event_comb(Function() As Boolean
                                      w = WebRequest.Create(strcat("http://localhost:", port, "/"))
                                      resp = New ref(Of WebResponse)()
                                      ec = w.get_response(resp)
                                      Return waitfor(ec, seconds_to_milliseconds(5)) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      If ec.end_result() AndAlso
                                         assertion.is_not_null(+resp) Then
                                          ReDim buff(CInt((+resp).ContentLength() - 1))
                                          ec = (New stream_flow_adapter((+resp).GetResponseStream())). _
                                                   receive(buff,
                                                           0,
                                                           array_size(buff))
                                          Return waitfor(ec, seconds_to_milliseconds(5)) AndAlso
                                                 goto_next()
                                      Else
                                          Return goto_last()
                                      End If
                                  End Function,
                                  Function() As Boolean
                                      If assertion.is_true(ec.end_result()) Then
                                          Dim j As Int32 = 0
                                          If assertion.is_true(Int32.TryParse(enc.GetString(buff),
                                                                        j)) Then
                                              assertion.less_or_equal(j, +request_times)
                                              assertion.less_or_equal(response_times.increment(), +request_times)
                                          End If
                                      End If
                                      If (+resp) Is Nothing Then
                                          w.Abort()
                                      Else
                                          Dim wr As HttpWebResponse = Nothing
                                          assertion.is_true(direct_cast(+resp, wr))
                                          assertion.is_not_null(wr)
                                          wr.GetResponseStream().Close()
                                          wr.GetResponseStream().Dispose()
                                          wr.Close()
                                      End If
                                      Return If(_inc(i) = iteration, goto_end(), goto_begin())
                                  End Function)
        End Function

        Public Overrides Function prepare() As Boolean
            If MyBase.prepare() Then
                request_times.set(0)
                response_times.set(0)
                started = False
                Return True
            End If
            Return False
        End Function

        Public Overrides Function run() As Boolean
            started = True

            Dim p As UInt32 = 0
            Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(15))})
            AddHandler http_listener_context_handle.[New](s).handle_context, AddressOf handle_context
            For j As Int32 = 0 To repeat - 1
                If assertion.is_true(s.add_port(port)) AndAlso
                   assertion.is_true(s.start()) Then
                    Dim ecs() As event_comb = Nothing
                    ReDim ecs(parallel - 1)
                    For i As Int32 = 0 To parallel - 1
                        ecs(i) = send_request()
                        assert_begin(ecs(i))
                    Next
                    timeslice_sleep_wait_until(Function() As Boolean
                                                   For i As Int32 = 0 To parallel - 1
                                                       If Not ecs(i).end() Then
                                                           Return False
                                                       End If
                                                   Next
                                                   Return True
                                               End Function)
                    s.stop(CUInt(seconds_to_milliseconds(30)))
                    assertion.equal(s.connection_count(), 0)
                End If
            Next
            Return True
        End Function

        Public Overrides Function reserved_processors() As Int16
            Return CShort(Environment.ProcessorCount())
        End Function

        Private Function success_rate(ByVal i As atomic_int) As Double
            assert(Not i Is Nothing)
            Dim r As Double = (+i) / parallel / iteration / repeat
            Return r
        End Function

        Private Function request_success_rate() As Double
            Return success_rate(request_times)
        End Function

        Private Function response_success_rate() As Double
            Return success_rate(response_times)
        End Function

        Public Overrides Function finish() As Boolean
            If started Then
                assertion.more_or_equal_and_less_or_equal(request_success_rate(), 0.9999, 1)
                assertion.more_or_equal_and_less_or_equal(response_success_rate(), 0.9999, 1)
            End If
            Return MyBase.finish()
        End Function
    End Class
End Class

<test>
Public NotInheritable Class http_server_max_connection_count_test
    <test>
    Private Shared Sub over_max_connection_count_does_not_underflow()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {
            .ls = New link_status(seconds_to_milliseconds(30)),
            .max_connection_count = 1
        })
        Dim handled As New atomic_int()
        AddHandler s.context_received,
            Sub(ByVal ctx As server.context)
                procedure_handle.process_context(
                    ctx,
                    New event_comb(Function() As Boolean
                                       Return waitfor(50) AndAlso goto_next()
                                   End Function,
                                   Function() As Boolean
                                       handled.increment()
                                       Return ctx.set_status(HttpStatusCode.OK, "OK") AndAlso goto_end()
                                   End Function))
            End Sub
        If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
            Try
                Dim ecs(3) As event_comb
                For i As Int32 = 0 To ecs.Length() - 1
#Disable Warning SYSLIB0014
                    Dim w As WebRequest = WebRequest.Create(strcat("http://localhost:", port, "/"))
#Enable Warning SYSLIB0014
                    Dim resp As New ref(Of WebResponse)()
                    Dim req As event_comb = Nothing
                    ecs(i) = New event_comb(Function() As Boolean
                                                req = w.get_response(resp)
                                                Return waitfor(req, seconds_to_milliseconds(5)) AndAlso goto_next()
                                            End Function,
                                            Function() As Boolean
                                                If Not (+resp) Is Nothing Then
                                                    resp.get().Close()
                                                Else
                                                    w.Abort()
                                                End If
                                                Return goto_end()
                                            End Function)
                    assert_begin(ecs(i))
                Next
                sleep_wait_until(Function() As Boolean
                                     For i As Int32 = 0 To ecs.Length() - 1
                                         If Not ecs(i).end() Then
                                             Return False
                                         End If
                                     Next
                                     Return True
                                 End Function,
                                 1,
                                 seconds_to_milliseconds(15))
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
            assertion.more(+handled, 0)
        End If
    End Sub

    <test>
    Private Shared Sub stop_wakes_sleeping_listeners_and_allows_restart()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {
            .ls = New link_status(seconds_to_milliseconds(5)),
            .max_connection_count = 1
        })
        For i As Int32 = 0 To 1
            If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
                sleep(50)
                s.stop(CUInt(seconds_to_milliseconds(5)))
                assertion.is_false(s.alive())
                assertion.equal(s.connection_count(), 0)
            End If
        Next
    End Sub

    <test>
    Private Shared Sub unlimited_link_status_does_not_immediately_time_out_context()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {
            .ls = link_status.unlimited
        })
        AddHandler s.context_received,
            Sub(ByVal ctx As server.context)
                Dim ec As event_comb = Nothing
                procedure_handle.process_context(
                    ctx,
                    New event_comb(Function() As Boolean
                                       Return waitfor(100) AndAlso goto_next()
                                   End Function,
                                   Function() As Boolean
                                       ec = ctx.respond("hello-unlimited")
                                       Return waitfor(ec) AndAlso goto_next()
                                   End Function,
                                   Function() As Boolean
                                       Return ec.end_result() AndAlso goto_end()
                                   End Function))
            End Sub
        If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
            Try
                Dim resp As New client.string_response()
                assertion.is_true(async_sync(request_builder.[New]().
                                                 with_url(generate_url("localhost", port, "/")).
                                                 request(resp),
                                             seconds_to_milliseconds(15)))
                assertion.equal(resp.status(), HttpStatusCode.OK)
                assertion.equal(resp.result(), "hello-unlimited")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    <test>
    Private Shared Sub create_preserves_output_on_failure()
        Dim sentinel As New server()
        Dim o As server = sentinel
        For Each raw As String In {"", "--ports=notaport", "--prefixes=notaprefix"}
            assertion.is_false(server.create(New var(raw), o), raw)
            assertion.reference_equal(o, sentinel, raw)
        Next
    End Sub

    <test>
    Private Shared Sub rapid_start_stop_leaves_zero_connections()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {
            .ls = New link_status(seconds_to_milliseconds(5))
        })
        For i As Int32 = 0 To 49
            If assertion.is_true(s.add_port(port)) AndAlso assertion.is_true(s.start()) Then
                s.stop(CUInt(seconds_to_milliseconds(5)))
                assertion.is_false(s.alive())
                assertion.equal(s.connection_count(), 0)
            End If
        Next
    End Sub
End Class
