
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

<type_attribute()>
Public Class text_dev_T_adapter(Of T)
    Inherits T_adapter(Of text)
    Implements dev_T(Of T)

    Public Sub New(ByVal t As text)
        MyBase.New(t)
    End Sub

    Public Function sense(ByVal pending As ref(Of Boolean),
                          ByVal timeout_ms As Int64) As event_comb Implements dev_T(Of T).sense
        Return underlying_device.sense(pending, timeout_ms)
    End Function

    Public Function send(ByVal i As T) As event_comb Implements dev_T(Of T).send
        Dim ec As event_comb = Nothing
        Return New transmitter_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim s As String = Nothing
                    If Not string_serializer.to_str(i, s) Then
                        Return False
                    End If
                    ec = underlying_device.send(s)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function receive(ByVal o As ref(Of T)) As event_comb Implements dev_T(Of T).receive
        Return underlying_device.receive(o)
    End Function
End Class
