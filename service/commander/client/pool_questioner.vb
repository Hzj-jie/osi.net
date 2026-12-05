
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.template
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.utils
Imports osi.service.device

Public NotInheritable Class pool_questioner
    Inherits pool_questioner(Of _true)

    Public Sub New(ByVal p As idevice_pool(Of herald), ByVal timeout_ms As Int64)
        MyBase.New(p, timeout_ms)
    End Sub
End Class

Public Class pool_questioner(Of _ENABLE_AUTO_PING As _boolean)
    Inherits iexecutable_questioner(Of _ENABLE_AUTO_PING)

    Private ReadOnly p As idevice_pool(Of herald)

    Public Sub New(ByVal p As idevice_pool(Of herald), ByVal timeout_ms As Int64)
        MyBase.New(timeout_ms)
        assert(Not p Is Nothing)
        Me.p = p
    End Sub

    Protected NotOverridable Overrides Function communicate(ByVal request As command,
                                                            ByVal response As ref(Of command)) As event_comb
        Dim inner As event_comb = Nothing
        Dim local_response As ref(Of command) = Nothing
        Return New event_comb(Function() As Boolean
                                  Dim d As idevice(Of herald) = Nothing
                                  Dim ec As event_comb = Nothing
                                  local_response = New ref(Of command)()
                                  inner = New event_comb(Function() As Boolean
                                                             If Not p.get(d) Then
                                                                 Return False
                                                             End If
                                                             Try
                                                                 ec = create(d)(request, local_response)
                                                             Catch
                                                                 p.release(d)
                                                                 Throw
                                                             End Try
                                                             If waitfor(ec) Then
                                                                 Return goto_next()
                                                             End If
                                                             p.release(d)
                                                             Return False
                                                         End Function,
                                                         Function() As Boolean
                                                             p.release(d)
                                                             Return ec.end_result() AndAlso
                                                                    goto_end()
                                                         End Function)
                                  Return waitfor(inner) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return inner.end_result() AndAlso
                                         eva(response, +local_response) AndAlso
                                         goto_end()
                              End Function)
    End Function
End Class
