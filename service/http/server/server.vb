
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.threadpool
Imports osi.root.utils
Imports osi.service.argument
Imports osi.service.http.constants.interval_ms
Imports constructor = osi.service.device.constructor

<global_init(global_init_level.server_services)>
Partial Public NotInheritable Class server
    Public Event context_received(ByVal ctx As context)

    Private ReadOnly max_connection_count As Int32
    Private ReadOnly ls As link_status
    Private ReadOnly encoder As Encoding

    Private ReadOnly listener As HttpListener
    Private ReadOnly listener_lock As New Object()
    Private ReadOnly cc As atomic_int
    Private stop_signal As ref(Of singleentry)
    Private listener_ecs() As event_comb

    Public NotInheritable Class configuration
        Public max_connection_count As Int32 = constants.default_value.max_connection_count
        Public ls As link_status = Nothing
        Public encoder As Encoding = Nothing
    End Class

    Shared Sub New()
        assert(HttpListener.IsSupported())
        ServicePointManager.DefaultConnectionLimit() = max_int32
        ServicePointManager.UseNagleAlgorithm() = False
#If Not NET8_0_OR_GREATER Then
        Try
            DirectCast(Web.Configuration.WebConfigurationManager.OpenWebConfiguration(Nothing) _
                .GetSection("system.web/httpRuntime"),
                Web.Configuration.HttpRuntimeSection).EnableHeaderChecking() = False
        Catch ex As Exception
            raise_error(error_type.warning, "failed to set EnableHeaderChecking to false, ex ", ex.Message())
        End Try
#End If
    End Sub

    Public Sub New(ByVal c As configuration)
        If c Is Nothing Then
            c = New configuration()
        End If

        If c.max_connection_count <= 0 Then
            c.max_connection_count = max_int32
        End If
        max_connection_count = c.max_connection_count

        If c.ls Is Nothing Then
            c.ls = link_status.server
        End If
        ls = c.ls

        If c.encoder Is Nothing Then
            c.encoder = constants.default_value.encoder
        End If
        encoder = c.encoder

        cc = New atomic_int()
        listener = New HttpListener()
        listener.IgnoreWriteExceptions() = True
    End Sub

    Public Sub New()
        Me.New(Nothing)
    End Sub

    Public Function prefixes_count() As Int32
        Return listener.Prefixes().Count()
    End Function

    Public Function has_prefixes() As Boolean
        Return prefixes_count() > 0
    End Function

    Public Function identity() As String
        Return strcat("http_server@", strjoin(character.and_mark, listener.Prefixes()))
    End Function

    Public Function connection_count() As Int32
        Return +cc
    End Function

    Public Function add_prefix(ByVal prefix As String) As Boolean
        Try
            listener.Prefixes().Add(prefix)
            Return True
        Catch ex As Exception
            raise_error(error_type.exclamation,
                        "failed to add prefix ", prefix, " to HttpListener, ex ", ex.Message)
            Return False
        End Try
    End Function

    Public Function add_port(ByVal port As UInt16) As Boolean
        Return add_prefix(constants.protocol_address_head.http +
                          character.plus_sign +
                          constants.uri.port_mark +
                          Convert.ToString(port) +
                          constants.uri.path_separator)
    End Function

    Public Function add_port(ByVal port As String) As Boolean
        Dim p As UInt16 = 0
        Return UInt16.TryParse(port, p) AndAlso add_port(p)
    End Function

    Private Function add_several(ByVal s As String, ByVal a As Func(Of String, Boolean)) As Boolean
        assert(Not a Is Nothing)
        Dim vs As vector(Of String) = Nothing
        If Not vs.split_from(s) Then
            Return False
        End If
        assert(Not vs.null_or_empty())
        For i As UInt32 = 0 To vs.size() - uint32_1
            If Not a(vs(i)) Then
                Return False
            End If
        Next
        Return True
    End Function

    Public Function add_prefixes(ByVal prefixes As String) As Boolean
        Return add_several(prefixes, AddressOf add_prefix)
    End Function

    Public Function add_ports(ByVal ports As String) As Boolean
        Return add_several(ports, AddressOf add_port)
    End Function

    Private Sub end_context(ByVal ctx As HttpListenerContext, ByVal abort As Boolean)
        assert(Not ctx Is Nothing)
        ctx.shutdown(abort)
        assert(cc.decrement() >= 0)
    End Sub

    Private Function get_context(ByVal ctx As ref(Of HttpListenerContext),
                                 ByVal stopped As ref(Of singleentry)) As event_comb
        assert(Not ctx Is Nothing)
        assert(Not stopped Is Nothing)
        Return event_comb_async_operation.ctor(
            Function(ac As AsyncCallback) As IAsyncResult
                SyncLock listener_lock
                    If Not stopped.in_use() AndAlso listener.IsListening() Then
                        Return listener.BeginGetContext(ac, Nothing)
                    End If
                End SyncLock
                ac(Nothing)
                Return Nothing
            End Function,
            Function(ar As IAsyncResult) As HttpListenerContext
                If ar Is Nothing Then
                    Return Nothing
                End If
                Return listener.EndGetContext(ar)
            End Function,
            ctx)
    End Function

    Private Function create_listener_ecs(ByVal stopped As ref(Of singleentry)) As event_comb()
        Dim count As Int32 = min(CInt(thread_pool.thread_count()), Environment.ProcessorCount())
        Dim ecs(count - 1) As event_comb
        For i As Int32 = 0 To count - 1
            Dim ctx As ref(Of HttpListenerContext) = Nothing
            Dim ec As event_comb = Nothing
            ecs(i) = New event_comb(Function() As Boolean
                                        If listener.IsListening() AndAlso Not stopped.in_use() Then
                                            ec = Nothing
                                            ctx.renew()
                                            If cc.increment() <= max_connection_count Then
                                                ec = get_context(ctx, stopped)
                                                Return waitfor(ec) AndAlso
                                                       goto_next()
                                            Else
                                                assert(cc.decrement() >= 0)
                                                Return waitfor(stopped, over_max_connection_count_wait_time)
                                            End If
                                        Else
                                            Return goto_end()
                                        End If
                                    End Function,
                                    Function() As Boolean
                                        If Not ec Is Nothing AndAlso
                                           ec.end_result() AndAlso
                                           Not +ctx Is Nothing Then
                                            RaiseEvent context_received(New context(Me, +ctx, ls, encoder))
                                        Else
                                            assert(cc.decrement() >= 0)
                                        End If
                                        Return goto_prev()
                                    End Function)
        Next
        Return ecs
    End Function

    Public Function start() As Boolean
        Dim ecs() As event_comb = Nothing
        SyncLock listener_lock
            If listener.IsListening() OrElse Not has_prefixes() Then
                Return False
            End If
            Try
                listener.Start()
            Catch ex As Exception
                raise_error(error_type.exclamation, "cannot start HttpListener, ex ", ex.Message())
                Return False
            End Try
            Dim stopped As New ref(Of singleentry)()
            stop_signal = stopped
            ecs = create_listener_ecs(stopped)
            listener_ecs = ecs
        End SyncLock
        For i As Int32 = 0 To ecs.Length() - 1
            assert_begin(ecs(i))
        Next
        Return True
    End Function

    Public Sub [stop](Optional ByVal wait_connections_ms As UInt32 = 0)
        Dim stopped As ref(Of singleentry) = Nothing
        Dim ecs() As event_comb = Nothing
        SyncLock listener_lock
            If Not listener.IsListening() Then
                Return
            End If
            stopped = stop_signal
            ecs = listener_ecs
            stop_signal = Nothing
            listener_ecs = Nothing
            If Not stopped Is Nothing Then
                stopped.mark_in_use()
            End If
            listener.Stop()
            listener.Prefixes().Clear()
        End SyncLock
        queue_runner.trigger()
        sleep_wait_until(Function() As Boolean
                             If connection_count() <> 0 Then
                                 Return False
                             End If
                             If Not ecs Is Nothing Then
                                 For i As Int32 = 0 To ecs.Length() - 1
                                     If Not ecs(i).end() Then
                                         Return False
                                     End If
                                 Next
                             End If
                             Return True
                         End Function,
                         1,
                         wait_connections_ms)
    End Sub

    Public Function alive() As Boolean
        Return listener.IsListening()
    End Function

    Protected Overrides Sub Finalize()
        listener.Close()
        MyBase.Finalize()
    End Sub

    Public Shared Function create(ByVal v As var, ByRef o As server) As Boolean
        If v Is Nothing Then
            Return False
        Else
            Const p_ports As String = "ports"
            Const p_prefixes As String = "prefixes"
            Const p_max_connection_count As String = "max-connection-count"
            Const p_encoder As String = "encoder"
            v.bind(p_ports,
                   p_prefixes,
                   p_max_connection_count,
                   p_encoder)
            Dim c As New configuration()
            c.max_connection_count = v(p_max_connection_count).to(Of Int32)(c.max_connection_count)
            c.ls = link_status.create_server_link_status(v)
            If Not try_get_encoding(v(p_encoder), c.encoder) Then
                raise_error(error_type.warning, "Cannot get encoder from ", v(p_encoder))
            End If
            Dim r As New server(c)
            Dim s As String = Nothing
            If v.value(p_ports, s) Then
                If Not r.add_ports(s) Then
                    Return False
                End If
            End If
            If v.value(p_prefixes, s) Then
                If Not r.add_prefixes(s) Then
                    Return False
                End If
            End If
            If Not r.start() Then
                Return False
            End If
            o = r
            Return True
        End If
    End Function

    Private Shared Sub init()
        assert(constructor.register(Function(v As var, ByRef o As server) As Boolean
                                        Return create(v, o)
                                    End Function))
    End Sub
End Class
