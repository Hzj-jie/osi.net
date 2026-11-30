
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.http

<test>
Public NotInheritable Class headers_extension_test
    Private Shared Sub verify_request(ByVal listener As HttpListener,
                                      ByVal port As UInt16,
                                      ByVal raw As String,
                                      ByVal check As Action(Of HttpListenerContext))
        Dim ctx_task As Threading.Tasks.Task(Of HttpListenerContext) = listener.GetContextAsync()
        Using client As New TcpClient("127.0.0.1", port)
            Dim b() As Byte = Encoding.ASCII.GetBytes(raw)
            client.GetStream().Write(b, 0, b.Length)
            client.GetStream().Flush()
            Dim ctx As HttpListenerContext = ctx_task.GetAwaiter().GetResult()
            check(ctx)
            ctx.Response().Close()
        End Using
    End Sub

    <test>
    Private Shared Sub referer_returns_nothing_when_header_missing()
        Dim port As UInt16 = rnd_port()
        Using listener As New HttpListener()
            listener.Prefixes.Add(strcat("http://127.0.0.1:", port, "/"))
            listener.Start()

            verify_request(listener,
                           port,
                           "GET / HTTP/1.1" & vbCrLf & "Host: 127.0.0.1" & vbCrLf & "Connection: close" & vbCrLf & vbCrLf,
                           Sub(ctx As HttpListenerContext)
                               assertion.is_null(ctx.Request().referer())
                               assertion.is_null(ctx.referer())
                           End Sub)

            verify_request(listener,
                           port,
                           "GET / HTTP/1.1" & vbCrLf & "Host: 127.0.0.1" & vbCrLf & "Referer: http://example.com/a" & vbCrLf & "Connection: close" & vbCrLf & vbCrLf,
                           Sub(ctx As HttpListenerContext)
                               assertion.equal(ctx.Request().referer(), "http://example.com/a")
                               assertion.equal(ctx.referer(), "http://example.com/a")
                           End Sub)

            listener.Stop()
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
