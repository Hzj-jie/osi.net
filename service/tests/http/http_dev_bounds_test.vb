
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Reflection
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.commander
Imports osi.service.device
Imports osi.service.http
Imports osi.service.transmitter

<test>
Public NotInheritable Class http_dev_bounds_test
    Private NotInheritable Class test_client_block_dev
        Inherits client_block_dev

        Public Sub New()
            MyBase.New("localhost", CUShort(80))
        End Sub

        Protected Overrides Function store_request(ByVal buff() As Byte,
                                                   ByVal offset As UInt32,
                                                   ByVal count As UInt32) As Boolean
            Return True
        End Function

        Protected Overrides Function issue_request(ByVal r As client.memory_stream_response) As event_comb
            Return Nothing
        End Function
    End Class

    Private NotInheritable Class test_client_text_dev
        Inherits client_text_dev

        Public Sub New()
            MyBase.New("localhost", CUShort(80))
        End Sub

        Protected Overrides Function store_request(ByVal s As String,
                                                   ByVal offset As UInt32,
                                                   ByVal len As UInt32) As Boolean
            Return True
        End Function

        Protected Overrides Function issue_request(ByVal r As client.string_response) As event_comb
            Return Nothing
        End Function
    End Class

    <test>
    Private Shared Sub server_dev_null_context_and_client_dev_overflow_bounds()
        Dim sd As New server_dev(Nothing)
        assertion.is_false(async_sync(sd.send("abc", uint32_0, CUInt(3))))

        Dim cbd As New test_client_block_dev()
        assertion.is_false(async_sync(cbd.send(New Byte() {1, 2}, uint32_1, max_uint32)))
        assertion.is_true(async_sync(cbd.send(New Byte() {1, 2}, uint32_1, uint32_1)))

        Dim ctd As New test_client_text_dev()
        assertion.is_false(async_sync(ctd.send("ab", uint32_1, max_uint32)))
        assertion.is_true(async_sync(ctd.send("ab", uint32_1, uint32_1)))
    End Sub

    Private Shared Sub verify_server_dev_get(ByVal listener As HttpListener,
                                             ByVal port As UInt16,
                                             ByVal path_and_query As String,
                                             ByVal expect_ok As Boolean,
                                             Optional ByVal expected As String = Nothing)
        Dim ctx_task As Threading.Tasks.Task(Of HttpListenerContext) = listener.GetContextAsync()
        Using client As New TcpClient("127.0.0.1", port)
            Dim raw As String = strcat("GET ", path_and_query, " HTTP/1.1", vbCrLf,
                                       "Host: 127.0.0.1", vbCrLf,
                                       "Connection: close", vbCrLf, vbCrLf)
            Dim b() As Byte = Encoding.ASCII.GetBytes(raw)
            client.GetStream().Write(b, 0, b.Length())
            client.GetStream().Flush()
            Dim ctx As HttpListenerContext = ctx_task.GetAwaiter().GetResult()
            Try
                Dim sd As New server_dev(ctx)
                Dim r As New ref(Of String)()
                If expect_ok Then
                    assertion.is_true(async_sync(sd.receive(r)), path_and_query)
                    assertion.equal(+r, expected, path_and_query)
                Else
                    assertion.is_false(async_sync(sd.receive(r)), path_and_query)
                End If
            Finally
                ctx.Response().Close()
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub server_dev_receive_validates_get_prefix_and_base64()
        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            verify_server_dev_get(listener, port, "/", True, "")
            verify_server_dev_get(listener, port, "/?", True, "")
            Dim encoded As String = Convert.ToBase64String(osi.service.http.constants.dev_enc.GetBytes("hello world"))
            verify_server_dev_get(listener, port, strcat("/?", encoded), True, "hello world")

            verify_server_dev_get(listener, port, "/x", False)
            verify_server_dev_get(listener, port, "/favicon.ico", False)
            verify_server_dev_get(listener, port, "/?!!!", False)

            listener.Stop()
        End Using
    End Sub

    <test>
    Private Shared Sub http_responder_rejects_null_server_or_executor()
        Dim s As New server()
        Dim e As New osi.service.commander.dispatcher()
        assertion.is_false(osi.service.http.responder.respond(Nothing, e))
        assertion.is_false(osi.service.http.responder.respond(s, Nothing))
        assertion.is_false(osi.service.http.responder.respond(Nothing, Nothing))
        assertion.is_true(osi.service.http.responder.respond(s, e))
    End Sub

    <test>
    Private Shared Sub herald_device_pool_accepts_uint16_port()
        Dim port As UInt16 = CUShort(8080)
        Dim uint16_params() As Type = {GetType(String),
                                       GetType(UInt16),
                                       GetType(link_status),
                                       GetType(link_status),
                                       GetType(UInt32)}
        Dim uint32_params() As Type = {GetType(String),
                                       GetType(UInt32),
                                       GetType(link_status),
                                       GetType(link_status),
                                       GetType(UInt32)}
        Dim flags As BindingFlags = BindingFlags.Public Or BindingFlags.Static Or BindingFlags.FlattenHierarchy
        assertion.is_not_null(GetType(client_get_dev).GetMethod("herald_device_pool", flags, Nothing, uint16_params, Nothing))
        assertion.is_null(GetType(client_get_dev).GetMethod("herald_device_pool", flags, Nothing, uint32_params, Nothing))
        assertion.is_not_null(GetType(client_post_dev).GetMethod("herald_device_pool", flags, Nothing, uint16_params, Nothing))
        assertion.is_null(GetType(client_post_dev).GetMethod("herald_device_pool", flags, Nothing, uint32_params, Nothing))

        Dim get_pool As idevice_pool(Of herald) = client_get_dev.herald_device_pool("127.0.0.1", port)
        assertion.is_not_null(get_pool)
        assertion.is_true(get_pool.identity().StartsWith("http-get@127.0.0.1:8080"))
        get_pool.close()

        Dim post_pool As idevice_pool(Of herald) = client_post_dev.herald_device_pool("127.0.0.1", port)
        assertion.is_not_null(post_pool)
        assertion.is_true(post_pool.identity().StartsWith("http-post@127.0.0.1:8080"))
        post_pool.close()
    End Sub

    <test>
    Private Shared Sub registry_http_post_and_http_get_creators_match_modes()
        Dim post_creator As idevice_creator(Of text) = Nothing
        assertion.is_true(osi.service.device.constructor.resolve(
                              New var("--type=http-post --host=127.0.0.1 --port=8080 --mode=get"),
                              post_creator))
        If assertion.is_not_null(post_creator) Then
            Dim d As idevice(Of text) = Nothing
            assertion.is_true(post_creator.create(d))
            If assertion.is_not_null(d) Then
                Try
                    assertion.is_true(TypeOf d.get() Is client_post_dev)
                Finally
                    d.close()
                End Try
            End If
        End If

        Dim get_creator As idevice_creator(Of text) = Nothing
        assertion.is_true(osi.service.device.constructor.resolve(
                              New var("--type=http-get --host=127.0.0.1 --port=8080 --mode=post"),
                              get_creator))
        If assertion.is_not_null(get_creator) Then
            Dim d As idevice(Of text) = Nothing
            assertion.is_true(get_creator.create(d))
            If assertion.is_not_null(d) Then
                Try
                    assertion.is_true(TypeOf d.get() Is client_get_dev)
                Finally
                    d.close()
                End Try
            End If
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
