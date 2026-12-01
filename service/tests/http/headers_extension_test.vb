
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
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

    <test>
    Private Shared Sub range_series_parses_valid_and_rejects_negative_zero_suffix_and_inverted_bounds()
        Dim r As pair(Of String, vector(Of pair(Of Int64, Int64))) = Nothing

        r = "bytes=0-0".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(0L, 0L))
            End If
        End If

        r = "bytes=0-10, 20-30".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), CUInt(2)) Then
                assertion.equal(r.second(0), pair.of(0L, 10L))
                assertion.equal(r.second(1), pair.of(20L, 30L))
            End If
        End If

        r = "bytes=5-".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(5L, constants.headers.values.range.not_presented))
            End If
        End If

        r = "bytes=-5".range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(constants.headers.values.range.not_presented, 5L))
            End If
        End If

        Dim h As New WebHeaderCollection()
        h(HttpRequestHeader.Range) = "bytes=1-2"
        r = h.range_series()
        If assertion.is_not_null(r) Then
            assertion.equal(r.first, "bytes")
            If assertion.equal(r.second.size(), uint32_1) Then
                assertion.equal(r.second(0), pair.of(1L, 2L))
            End If
        End If

        Dim invalid() As String = {
            "bytes=-",
            "bytes=-0",
            "bytes=0--0",
            "bytes=0--1",
            "bytes=--5",
            "bytes=-1-5",
            "bytes=10-5",
            "bytes=0--2147483648",
            "bytes=--2147483648",
            "bytes=+0-5",
            "bytes=0-+5",
            "bytes=0-10,10-5"
        }
        For Each s As String In invalid
            assertion.is_null(s.range_series(), s)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
