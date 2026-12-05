
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Reflection
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.device
Imports osi.service.tcp

<test>
Public NotInheritable Class accepter_adapter_test
    <test>
    Private Shared Sub accept_shuts_down_client_when_no_powerpoint_attached()
        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        Dim client As TcpClient = Nothing
        Dim server As TcpClient = Nothing
        Dim p As powerpoint = Nothing
        Try
            listener.Start()
            Dim port As Int32 = DirectCast(listener.LocalEndpoint, IPEndPoint).Port
            client = New TcpClient()
            client.Connect(IPAddress.Loopback, port)
            server = listener.AcceptTcpClient()

            assertion.is_true(powerpoint.create(New var(strcat("--port=", rnd_port())), p))
            Dim adapter_type As Type = GetType(accepter).GetNestedType("adapter", BindingFlags.NonPublic)
            assert(Not adapter_type Is Nothing)
            Dim adapter As Object = Activator.CreateInstance(adapter_type,
                                                             BindingFlags.Instance Or BindingFlags.Public Or BindingFlags.NonPublic,
                                                             Nothing,
                                                             New Object() {p},
                                                             Nothing)
            assert(Not adapter Is Nothing)
            Dim accept_method As MethodInfo = adapter_type.GetMethod("accept",
                                                                     BindingFlags.Instance Or BindingFlags.NonPublic)
            assert(Not accept_method Is Nothing)
            accept_method.Invoke(adapter, New Object() {server})

            assertion.is_true(timeslice_sleep_wait_until(Function() Not server.alive(), seconds_to_milliseconds(2)))
            assertion.is_true(client.Client.Poll(2000000, SelectMode.SelectRead))
            Dim buf(0) As Byte
            assertion.equal(client.Client.Receive(buf, 0, 1, SocketFlags.None), 0)
        Finally
            If Not p Is Nothing Then
                p.close()
            End If
            If Not client Is Nothing Then
                client.Close()
            End If
            If Not server Is Nothing Then
                server.Close()
            End If
            listener.Stop()
        End Try
    End Sub

    <test>
    Private Shared Sub after_start_attaches_defender_before_binding_listeners()
        Dim port As UInt16 = rnd_port()
        Dim p As powerpoint = Nothing
        Dim client As TcpClient = Nothing
        Dim exported_dev As idevice(Of ref_client) = Nothing
        Dim v4 As reference_count_event_comb_1 = Nothing
        Dim v6 As reference_count_event_comb_1 = Nothing
        Dim v4_handler As reference_count_event_comb_1.before_initEventHandler = Nothing
        Dim v6_handler As reference_count_event_comb_1.before_initEventHandler = Nothing
        Using exported As New ManualResetEventSlim(False)
            Try
                assertion.is_true(powerpoint.creator.[New]().
                                      with_port(port).
                                      with_tokener(osi.service.tcp.constants.bypass_tokener).
                                      create(p))
                Dim adapters_field As FieldInfo =
                    GetType(accepter).GetField("adapters", BindingFlags.Static Or BindingFlags.NonPublic)
                Dim adapter_type As Type = GetType(accepter).GetNestedType("adapter", BindingFlags.NonPublic)
                assert(Not adapters_field Is Nothing AndAlso Not adapter_type Is Nothing)
                Dim adapters As Object = adapters_field.GetValue(Nothing)
                assert(Not adapters Is Nothing)
                Dim get_args() As Object = {CUInt(port), Nothing}
                Dim get_method As MethodInfo = adapters.GetType().GetMethod(
                    "get",
                    New Type() {GetType(UInt32), adapter_type.MakeByRefType()})
                assert(Not get_method Is Nothing)
                assertion.is_true(DirectCast(get_method.Invoke(adapters, get_args), Boolean))
                Dim adapter As Object = get_args(1)
                assert(Not adapter Is Nothing)

                Dim v4_field As FieldInfo = adapter_type.GetField("v4", BindingFlags.Instance Or BindingFlags.NonPublic)
                Dim v6_field As FieldInfo = adapter_type.GetField("v6", BindingFlags.Instance Or BindingFlags.NonPublic)
                Dim count_method As MethodInfo = adapter_type.GetMethod(
                    "attached_powerpoint_count",
                    BindingFlags.Instance Or BindingFlags.Public Or BindingFlags.NonPublic)
                assert(Not v4_field Is Nothing AndAlso Not v6_field Is Nothing AndAlso Not count_method Is Nothing)

                v4 = DirectCast(v4_field.GetValue(adapter), reference_count_event_comb_1)
                v6 = DirectCast(v6_field.GetValue(adapter), reference_count_event_comb_1)
                Dim v4_before_init_count As Int32 = 0
                Dim v6_before_init_count As Int32 = 0
                Dim v4_attached_at_bind As UInt32 = uint32_0
                Dim v6_attached_at_bind As UInt32 = uint32_0
                v4_handler = Sub()
                                 v4_attached_at_bind = DirectCast(count_method.Invoke(adapter, Nothing), UInt32)
                                 Interlocked.Increment(v4_before_init_count)
                             End Sub
                v6_handler = Sub()
                                 v6_attached_at_bind = DirectCast(count_method.Invoke(adapter, Nothing), UInt32)
                                 Interlocked.Increment(v6_before_init_count)
                             End Sub
                AddHandler v4.before_init, v4_handler
                AddHandler v6.before_init, v6_handler

                AddHandler p.ref_client_manual_device_exporter().new_device_exported,
                    Sub(ByVal dev As idevice(Of ref_client), ByRef export_result As Boolean)
                        exported_dev = dev
                        export_result = True
                        exported.Set()
                    End Sub

                assertion.is_true(p.ref_client_manual_device_exporter().start())
                assertion.equal(v4_before_init_count, 1)
                assertion.equal(v4_attached_at_bind, uint32_1)
                assertion.equal(v6_before_init_count, 1)
                assertion.equal(v6_attached_at_bind, uint32_1)

                client = New TcpClient()
                Dim connected As Boolean = sleep_wait_until(
                    Function() As Boolean
                        Try
                            client.Connect(IPAddress.Loopback, port)
                            Return True
                        Catch ex As SocketException
                            client.Close()
                            client = New TcpClient()
                            Return False
                        End Try
                    End Function,
                    5,
                    seconds_to_milliseconds(5))
                assertion.is_true(connected)
                assertion.is_true(exported.Wait(5000))
                assertion.is_not_null(exported_dev)
            Finally
                If Not v4 Is Nothing AndAlso Not v4_handler Is Nothing Then
                    RemoveHandler v4.before_init, v4_handler
                End If
                If Not v6 Is Nothing AndAlso Not v6_handler Is Nothing Then
                    RemoveHandler v6.before_init, v6_handler
                End If
                If Not exported_dev Is Nothing Then
                    exported_dev.close()
                End If
                If Not client Is Nothing Then
                    client.Close()
                End If
                If Not p Is Nothing Then
                    p.ref_client_manual_device_exporter().stop()
                    p.close()
                End If
                If Not v4 Is Nothing Then
                    v4.wait_for_stop(seconds_to_milliseconds(5))
                End If
                If Not v6 Is Nothing Then
                    v6.wait_for_stop(seconds_to_milliseconds(5))
                End If
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub listener_release_cancels_in_flight_work()
        Dim listener_type As Type = GetType(accepter).GetNestedType("listener", BindingFlags.NonPublic)
        assert(Not listener_type Is Nothing)
        Dim l_obj As Object = Activator.CreateInstance(listener_type,
                                                       BindingFlags.Instance Or BindingFlags.Public Or BindingFlags.NonPublic,
                                                       Nothing,
                                                       New Object() {IPAddress.Loopback, CUShort(0)},
                                                       Nothing)
        assert(Not l_obj Is Nothing)
        Dim valid_field As FieldInfo = listener_type.GetField("valid", BindingFlags.Instance Or BindingFlags.Public)
        assert(Not valid_field Is Nothing)
        assertion.is_true(DirectCast(valid_field.GetValue(l_obj), Boolean))
        Dim l As reference_count_event_comb_1 = DirectCast(l_obj, reference_count_event_comb_1)
        Dim bound As Boolean = False
        Try
            l.bind()
            bound = True
            assertion.is_true(sleep_wait_until(Function() l.running(), 1, 2000))
            sleep(30)
            Using assertion.timelimited_operation(0, 2000)
                l.release()
                bound = False
                assertion.is_true(l.wait_for_stop(2000))
                assertion.is_true(l.stopped())
            End Using
        Finally
            If bound Then
                l.release()
                l.wait_for_stop(2000)
            End If
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub connector_cancel_and_timeout_shut_down_socket_without_leaking()
        Dim connect_ip_m As MethodInfo =
            GetType(connector).GetMethod("connect",
                                         BindingFlags.Instance Or BindingFlags.NonPublic,
                                         Nothing,
                                         New Type() {GetType(IPAddress), GetType(ref(Of TcpClient))},
                                         Nothing)
        Dim connect_tcp_m As MethodInfo =
            GetType(connector).GetMethod("connect",
                                         BindingFlags.Instance Or BindingFlags.NonPublic,
                                         Nothing,
                                         New Type() {GetType(ref(Of TcpClient))},
                                         Nothing)
        Dim connect_rc_m As MethodInfo =
            GetType(connector).GetMethod("connect",
                                         BindingFlags.Instance Or BindingFlags.NonPublic,
                                         Nothing,
                                         New Type() {GetType(ref(Of ref_client))},
                                         Nothing)
        assert(Not connect_ip_m Is Nothing AndAlso Not connect_tcp_m Is Nothing AndAlso Not connect_rc_m Is Nothing)

        Dim listener As New TcpListener(IPAddress.Loopback, 0)
        listener.Start()
        Dim port As UInt16 = CUShort(DirectCast(listener.LocalEndpoint, IPEndPoint).Port)
        Dim p As powerpoint = Nothing
        Try
            assertion.is_true(powerpoint.creator.[New]().
                                  with_host_or_ip("127.0.0.1").
                                  with_port(port).
                                  with_connecting_timeout_ms(5000).
                                  with_response_timeout_ms(5000).
                                  create(p))
            Dim conn As New connector(p)
            For mode As Int32 = 0 To 2
                For Each use_timeout As Boolean In New Boolean() {False, True}
                    Dim accepted_client As TcpClient = Nothing
                    Dim accept_task As Tasks.Task(Of TcpClient) = listener.AcceptTcpClientAsync()
                    Dim sentinel_tcp As New TcpClient()
                    Dim tcp_ref As New ref(Of TcpClient)(sentinel_tcp)
                    Dim rc_ref As New ref(Of ref_client)()
                    Dim ec As event_comb = Nothing
                    Try
                        If mode = 0 Then
                            ec = DirectCast(connect_ip_m.Invoke(conn, New Object() {IPAddress.Loopback, tcp_ref}), event_comb)
                        ElseIf mode = 1 Then
                            ec = DirectCast(connect_tcp_m.Invoke(conn, New Object() {tcp_ref}), event_comb)
                        Else
                            ec = DirectCast(connect_rc_m.Invoke(conn, New Object() {rc_ref}), event_comb)
                        End If
                        Using assertion.timelimited_operation(0, 3000)
                            assert_begin(ec)
                            assertion.is_true(accept_task.Wait(2000))
                            accepted_client = accept_task.GetAwaiter().GetResult()
                            assertion.is_true(sleep_wait_until(Function() ec.pending(), 1, 2000))
                            If use_timeout Then
                                ec.cancellation_control.timeout(30)
                            Else
                                ec.cancel()
                            End If
                            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                            assertion.is_false(ec.end_result())
                            Dim closed As Boolean = sleep_wait_until(
                                Function() As Boolean
                                    Try
                                        If Not accepted_client.Client.Poll(0, SelectMode.SelectRead) Then
                                            Return False
                                        End If
                                        Dim buf(63) As Byte
                                        Return accepted_client.Client.Receive(buf, 0, buf.Length, SocketFlags.None) <= 0
                                    Catch
                                        Return True
                                    End Try
                                End Function,
                                5,
                                2000)
                            assertion.is_true(closed)
                        End Using
                        If mode < 2 Then
                            assertion.reference_equal(+tcp_ref, sentinel_tcp)
                        Else
                            assertion.is_true(rc_ref.empty())
                        End If
                    Finally
                        sentinel_tcp.Close()
                        If Not accepted_client Is Nothing Then
                            accepted_client.Close()
                        End If
                    End Try
                Next
            Next
        Finally
            If Not p Is Nothing Then
                p.close()
            End If
            listener.Stop()
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
