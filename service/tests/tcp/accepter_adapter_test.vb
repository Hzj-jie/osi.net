
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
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

    Private Sub New()
    End Sub
End Class
