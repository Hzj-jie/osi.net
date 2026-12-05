
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.root.utils
Imports Encoding = System.Text.Encoding

<type_attribute()>
Public Class stream_text_dev_T_adapter(Of T)
    Inherits T_adapter(Of stream_text)
    Implements dev_T(Of T)

    Private ReadOnly enc As Encoding

    Public Sub New(ByVal st As stream_text, Optional ByVal enc As Encoding = Nothing)
        MyBase.New(st)
        Me.enc = If(enc Is Nothing, default_encoding, enc)
    End Sub

    Public Function sense(ByVal pending As ref(Of Boolean),
                          ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
        Return underlying_device.sense(pending, timeout_ms)
    End Function

    Public Function send(ByVal i As T) As event_comb Implements dev_T(Of T).send
        Dim ec As event_comb = Nothing
        Dim ms As MemoryStream = Nothing
        Dim close_ms_once As New ref(Of singleentry)()
        Dim close_ms As Action = Sub()
                                     If Not ms Is Nothing AndAlso close_ms_once.p.mark_in_use() Then
                                         ms.Close()
                                         ms.Dispose()
                                     End If
                                 End Sub
        Return New transmitter_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim s As String = Nothing
                    If Not string_serializer.to_str(i, s) OrElse Not memory_stream.[New](s, enc, ms) Then
                        Return False
                    End If
                    assert(Not ms Is Nothing)
                    Try
                        ec = underlying_device.send(ms)
                    Catch
                        close_ms()
                        Throw
                    End Try
                    If Not waitfor(ec) Then
                        close_ms()
                        Return False
                    End If
                    Return goto_next()
                End Function,
                Function() As Boolean
                    assert(Not ms Is Nothing)
                    close_ms()
                    Return ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_ms()
            End Sub)
    End Function

    Public Function receive(ByVal o As ref(Of T)) As event_comb Implements dev_T(Of T).receive
        Return underlying_device.receive(o)
    End Function
End Class
