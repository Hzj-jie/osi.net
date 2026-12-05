
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.http
Imports counter = osi.root.utils.counter

<test>
<flaky>
Public NotInheritable Class module_handles_test
    Private Const concurrent_connection_count As UInt32 = 100
    Private Const repeat_count As UInt32 = 100
    Private Const question_path As String = "question"
    Private Const async_question_path As String = "aquestion"
    Private Const ask_path As String = "ask"
    Private Const async_ask_path As String = "aask"

    Private ReadOnly port As UInt16
    Private ReadOnly request_count As atomic_int
    Private ReadOnly response_count As atomic_int

    Private Shared Function create_answer(ByVal path As String) As String
        Return strcat(path, "-answer")
    End Function

    Private NotInheritable Class instance_async_exec_question
        Private value As Int32 = 0

        <request_path("/" + async_question_path)>
        <request_method(constants.request_method.POST)>
        Private Function filtered_async_exec_question(ByVal ctx As server.context) As event_comb
            assertion.equal(value, 0)
            value += 1
            assertion.is_not_null(ctx)
            assertion.equal(ctx.parse_method(), constants.request_method.POST)
            Dim path As vector(Of String) = ctx.parse_path()
            assertion.is_false(path.empty())
            assertion.is_true(strsame(path(0), async_question_path, False))
            Return ctx.respond(create_answer(async_question_path))
        End Function
    End Class

    <request_path("/" + question_path)>
    <request_method(constants.request_method.GET)>
    Private Shared Function filtered_sync_exec_question(ByVal ctx As server.context) As event_comb
        assertion.is_not_null(ctx)
        assertion.equal(ctx.parse_method(), constants.request_method.GET)
        Dim path As vector(Of String) = ctx.parse_path()
        assertion.is_false(path.empty())
        assertion.is_true(strsame(path(0), question_path, False))
        ctx.set_status(Net.HttpStatusCode.OK, create_answer(question_path))
        Return Nothing
    End Function

    Private Shared Function sync_exec_question(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        assertion.is_not_null(ctx)
        assertion.is_null(ec)
        If ctx.parse_method() <> constants.request_method.POST Then
            Return False
        End If

        Dim path As vector(Of String) = ctx.parse_path()
        If Not path.empty() AndAlso strsame(path(0), question_path, False) Then
            ctx.set_status(Net.HttpStatusCode.OK, create_answer(question_path))
            Return True
        Else
            Return False
        End If
    End Function

    Private Shared Function async_exec_question(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        assertion.is_not_null(ctx)
        assertion.is_null(ec)
        If ctx.parse_method() <> constants.request_method.GET Then
            Return False
        End If

        Dim path As vector(Of String) = ctx.parse_path()
        If Not path.empty() AndAlso strsame(path(0), async_question_path, False) Then
            ec = ctx.respond(create_answer(async_question_path))
            Return True
        Else
            Return False
        End If
    End Function

    Private Shared Function sync_exec_ask(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        assertion.is_not_null(ctx)
        assertion.is_null(ec)
        Dim path As vector(Of String) = ctx.parse_path()
        If Not path.empty() AndAlso strsame(path(0), ask_path, False) Then
            ctx.set_status(Net.HttpStatusCode.OK, create_answer(ask_path))
            Return True
        Else
            Return False
        End If
    End Function

    Private Shared Function async_exec_ask(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        assertion.is_not_null(ctx)
        assertion.is_null(ec)
        Dim path As vector(Of String) = ctx.parse_path()
        If Not path.empty() AndAlso strsame(path(0), async_ask_path, False) Then
            ec = ctx.respond(create_answer(async_ask_path))
            Return True
        Else
            Return False
        End If
    End Function

    Private Function should_not_be_called(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        assertion.not_reach()
        Return False
    End Function

    <request_path("")>
    Private Shared Function filtered_should_not_be_called(ByVal ctx As server.context) As event_comb
        assertion.not_reach()
        Return Nothing
    End Function

    <prepare>
    Private Sub initialize()
        request_count.set(0)
        response_count.set(0)
    End Sub

    Private Function send_requests() As event_comb
        Dim i As Int32 = 0
        Dim ec As event_comb = Nothing
        Dim r As client.string_response = Nothing
        Dim path As String = Nothing
        Return New event_comb(Function() As Boolean
                                  If i = repeat_count Then
                                      Return goto_end()
                                  End If
                                  i += 1

                                  Dim rnd As Int32 = rnd_int(0, 5)
                                  Select Case rnd
                                      Case 0
                                          path = question_path
                                      Case 1
                                          path = async_question_path
                                      Case 2
                                          path = ask_path
                                      Case 3
                                          path = async_ask_path
                                      Case 4
                                          path = guid_str()
                                  End Select

                                  request_count.increment()
                                  r = New client.string_response()
                                  Dim request As request_builder = request_builder.
                                                  [New]().
                                                  with_url(generate_url("localhost", port, path)).
                                                  with_method(If(rnd_bool(),
                                                                 constants.request_method.POST,
                                                                 constants.request_method.GET))
                                  ec = request.request(r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      Select Case path
                                          Case question_path, ask_path
                                              If r.status() = Net.HttpStatusCode.OK AndAlso
                                                 strsame(r.status_description(), create_answer(path)) Then
                                                  response_count.increment()
                                              Else
                                                  raise_error(path)
                                              End If
                                          Case async_question_path, async_ask_path
                                              If r.status() = Net.HttpStatusCode.OK AndAlso
                                                 strsame(r.result(), create_answer(path)) Then
                                                  response_count.increment()
                                              Else
                                                  raise_error(path)
                                              End If
                                          Case Else
                                              If r.status() = Net.HttpStatusCode.NotImplemented Then
                                                  response_count.increment()
                                              Else
                                                  raise_error(path)
                                              End If
                                      End Select
                                  End If
                                  Return goto_begin()
                              End Function)
    End Function

    <test>
    Private Sub run()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(15))})
        Dim m As New module_handle(s)

        assertion.is_true(m.add("osi.tests.service.http.module_handles_test",
                          default_str,
                          binding_flags.static_private_method,
                          "sync_exec_question"))
        assertion.is_true(m.add("osi.tests.service.http.module_handles_test",
                          default_str,
                          binding_flags.static_private_method,
                          "async_exec_question"))
        assertion.is_true(m.add("osi.tests.service.http.module_handles_test",
                          default_str,
                          binding_flags.static_private_method,
                          "filtered_sync_exec_question"))
        assertion.is_true(m.add(New var(strcat("--type=osi.tests.service.http.",
                                                "module_handles_test+instance_async_exec_question ",
                                         "--function=filtered_async_exec_question ",
                                         "--binding-flags=private,instance"))))
        assertion.is_true(m.add(New var(strcat("--type=osi.tests.service.http.module_handles_test ",
                                         "--function=sync_exec_ask ",
                                         "--binding-flags=static,private"))))
        assertion.is_true(m.add(New var(strcat("--type=osi.tests.service.http.module_handles_test ",
                                         "--function=async_exec_ask ",
                                         "--binding-flags=static|private"))))
        assertion.is_false(m.add(New var(strcat("--type=osi.tests.service.http.module_handles_test ",
                                          "--function=aasync_exec_ask ",
                                          "--binding-flags=static|private"))))
        assertion.is_false(m.add(New var(strcat("--type=osi.tests.service.http.module_handles_test ",
                                          "--function=should_not_be_called ",
                                          "--binding-flags=private"))))
        assertion.is_true(m.add(New var(strcat("--type=osi.tests.service.http.module_handles_test ",
                                         "--function=filtered_should_not_be_called ",
                                         "--binding-flags=static|private"))))

        assertion.equal(m.module_count(), CUInt(7))

        If Not assertion.is_true(s.add_port(port)) Then
            Return
        End If

        If Not assertion.is_true(s.start()) Then
            Return
        End If

        Dim ecs As New vector(Of event_comb)()
        For i As UInt32 = 0 To concurrent_connection_count - uint32_1
            ecs.emplace_back(send_requests())
        Next
        assertion.is_true(async_sync(New event_comb(Function() As Boolean
                                                        Return waitfor(+ecs) AndAlso
                                                               goto_end()
                                                    End Function)))
        s.stop(CUInt(seconds_to_milliseconds(30)))
        assertion.equal(s.connection_count(), 0)
        assertion.more_or_equal_and_less_or_equal(+response_count, (+request_count) * 0.999, (+request_count))
        For i As UInt32 = 0 To m.module_count() - uint32_1
            Dim snapshot As counter.snapshot = m.module_counter_snapshot(i)
            assertion.is_not_null(snapshot)
            assertion.is_not_null(snapshot.count)
            If strcontains(snapshot.name, "should_not_be_called") Then
                assertion.equal(+snapshot.count, 0, snapshot.name)
            Else
                assertion.more(+snapshot.count, 0, snapshot.name)
            End If
        Next
    End Sub

    Private Sub New()
        port = rnd_port()
        request_count = New atomic_int()
        response_count = New atomic_int()
    End Sub
End Class

<test>
Public NotInheritable Class module_handle_factory_test
    Private Shared pre_ended_ec As event_comb
    Private Shared handled_ctx As server.context
    Private Shared failed_ctx As server.context

    Private Shared Function handle_ping(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        ec = ctx.respond("pong")
        Return True
    End Function

    Private Shared Function handle_ended(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        handled_ctx = ctx
        ec = pre_ended_ec
        Return True
    End Function

    Private Shared Function handle_failed(ByVal ctx As server.context, ByRef ec As event_comb) As Boolean
        failed_ctx = ctx
        ec = event_comb.failed()
        Return True
    End Function

    Private Shared Function send_keepalive_expect_closed(ByVal port As UInt16, ByVal path As String) As Boolean
        Using tcp As New Net.Sockets.TcpClient("127.0.0.1", port)
            tcp.ReceiveTimeout = 2000
            Dim ns As Net.Sockets.NetworkStream = tcp.GetStream()
            Dim req() As Byte = Text.Encoding.ASCII.GetBytes(
                strcat("GET ", path, " HTTP/1.1", vbCrLf,
                       "Host: 127.0.0.1:", port, vbCrLf,
                       vbCrLf))
            ns.Write(req, 0, req.Length)
            Dim buf(4095) As Byte
            Try
                While ns.Read(buf, 0, buf.Length) > 0
                End While
                Return True
            Catch ex As IO.IOException
                Dim se As Net.Sockets.SocketException = TryCast(ex.InnerException, Net.Sockets.SocketException)
                Return Not se Is Nothing AndAlso se.SocketErrorCode <> Net.Sockets.SocketError.TimedOut
            End Try
        End Using
    End Function

    <test>
    Private Shared Sub new_factory_returns_attached_module_handle()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(seconds_to_milliseconds(15))})
        Dim h As module_handle = module_handle.[New](s)
        assertion.is_not_null(h)
        assertion.is_true(h.add("osi.tests.service.http.module_handle_factory_test",
                                default_str,
                                binding_flags.static_private_method,
                                "handle_ping"))
        assertion.equal(h.module_count(), CUInt(1))
        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Dim resp As New client.string_response()
                assertion.is_true(async_sync(request_builder.[New]().
                                                 with_url(generate_url("localhost", port, "/ping")).
                                                 request(resp)))
                assertion.equal(resp.status(), Net.HttpStatusCode.OK)
                assertion.equal(resp.result(), "pong")
            Finally
                s.stop(CUInt(seconds_to_milliseconds(30)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    <test>
    Private Shared Sub unwaitable_event_comb_finishes_context_and_releases_connection()
        Dim ended As New event_comb(Function() As Boolean
                                        Return goto_end()
                                    End Function)
        assertion.is_true(async_sync(ended))
        pre_ended_ec = ended
        handled_ctx = Nothing

        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = link_status.unlimited})
        Dim h As module_handle = module_handle.[New](s)
        assertion.is_true(h.add("osi.tests.service.http.module_handle_factory_test",
                                default_str,
                                binding_flags.static_private_method,
                                "handle_ended"))
        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Using assertion.timelimited_operation(0, 5000)
                    assertion.is_true(send_keepalive_expect_closed(port, "/ended"))
                End Using
                assertion.is_not_null(handled_ctx)
                assertion.is_true(handled_ctx.abort)
            Finally
                Using assertion.timelimited_operation(0, 5000)
                    s.stop(CUInt(seconds_to_milliseconds(5)))
                End Using
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    <test>
    Private Shared Sub failed_handler_aborts_context_and_closes_connection()
        failed_ctx = Nothing
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = link_status.unlimited})
        Dim h As module_handle = module_handle.[New](s)
        assertion.is_true(h.add("osi.tests.service.http.module_handle_factory_test",
                                default_str,
                                binding_flags.static_private_method,
                                "handle_failed"))
        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Using assertion.timelimited_operation(0, 5000)
                    assertion.is_true(send_keepalive_expect_closed(port, "/fail"))
                End Using
                assertion.is_not_null(failed_ctx)
                assertion.is_true(failed_ctx.abort)
            Finally
                Using assertion.timelimited_operation(0, 5000)
                    s.stop(CUInt(seconds_to_milliseconds(5)))
                End Using
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class procedure_handle_timeout_test
    <test>
    Private Shared Sub process_context_cancels_handler_event_comb_on_timeout()
        Dim port As UInt16 = rnd_port()
        Dim s As New server(New server.configuration() With {.ls = New link_status(80)})
        Dim started As New osi.root.event.signal_event()
        Dim gate As New osi.root.event.signal_event()
        Dim handler_ec As event_comb = Nothing
        Dim captured_ctx As server.context = Nothing
        AddHandler s.context_received,
            Sub(ByVal ctx As server.context)
                captured_ctx = ctx
                handler_ec = New event_comb(Function() As Boolean
                                                started.mark()
                                                Return waitfor(gate) AndAlso goto_next()
                                            End Function,
                                            Function() As Boolean
                                                Return goto_end()
                                            End Function)
                procedure_handle.process_context(ctx, handler_ec)
            End Sub
        If assertion.is_true(s.add_port(port)) AndAlso
           assertion.is_true(s.start()) Then
            Try
                Using assertion.timelimited_operation(0, 5000)
                    Using tcp As New Net.Sockets.TcpClient("127.0.0.1", port)
                        tcp.ReceiveTimeout = 2000
                        Dim ns As Net.Sockets.NetworkStream = tcp.GetStream()
                        Dim req() As Byte = Text.Encoding.ASCII.GetBytes(
                            strcat("GET /slow HTTP/1.1", vbCrLf,
                                   "Host: 127.0.0.1:", port, vbCrLf,
                                   vbCrLf))
                        ns.Write(req, 0, req.Length)
                        ns.Flush()
                        assertion.is_true(started.wait(2000))
                        assertion.is_true(sleep_wait_until(Function() handler_ec.end(), 1, 2000))
                        assertion.is_false(handler_ec.end_result())
                        Dim buf(255) As Byte
                        Dim closed As Boolean = False
                        Try
                            While ns.Read(buf, 0, buf.Length) > 0
                            End While
                            closed = True
                        Catch ex As IO.IOException
                            Dim se As Net.Sockets.SocketException = TryCast(ex.InnerException, Net.Sockets.SocketException)
                            closed = Not se Is Nothing AndAlso se.SocketErrorCode <> Net.Sockets.SocketError.TimedOut
                        End Try
                        assertion.is_true(closed)
                    End Using
                End Using
                assertion.is_not_null(captured_ctx)
                assertion.is_true(captured_ctx.abort)
            Finally
                gate.mark()
                If Not handler_ec Is Nothing Then
                    sleep_wait_until(Function() handler_ec.end(), 1, 2000)
                End If
                s.stop(CUInt(seconds_to_milliseconds(5)))
            End Try
            assertion.equal(s.connection_count(), 0)
        End If
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
