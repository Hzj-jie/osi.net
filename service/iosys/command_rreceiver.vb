
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.procedure
Imports osi.service.commander

Public MustInherit Class command_rreceiver(Of CASE_T)
    Implements ireceiver(Of CASE_T)

    Protected MustOverride Function receive(ByVal i As command) As event_comb

    Public Function receive(ByVal c As CASE_T) As event_comb Implements ireceiver(Of CASE_T).receive
        Dim ec As event_comb = Nothing
        Return New iosys_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim r As command = Nothing
                    If cast(c, r) AndAlso Not r Is Nothing Then
                        r.attach(constants.remote.action.push)
                        ec = receive(r)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        Return False
                    End If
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
End Class
