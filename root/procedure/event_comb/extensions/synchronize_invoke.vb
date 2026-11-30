
Option Explicit On
Option Infer Off
Option Strict On

Imports System.ComponentModel
Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.utils

Public Module _synchronize_invoke
    <Extension()> Public Function invoke(ByVal si As ISynchronizeInvoke,
                                         ByVal method As [Delegate],
                                         ByVal args() As Object,
                                         ByVal o As ref(Of Object)) As event_comb
        If si Is Nothing Then
            Return event_comb.failed()
        End If

        Dim ar As IAsyncResult = Nothing
        Return New event_comb(Function() As Boolean
                                  Try
                                      ar = si.BeginInvoke(method, args)
                                  Catch ex As Exception
                                      If event_comb_trace Then
                                          raise_error(error_type.warning,
                                                      "failed to begin ISynchronizeInvoke.BeginInvoke, ex ",
                                                      ex.Message)
                                      End If
                                      Return False
                                  End Try
                                  If ar Is Nothing Then
                                      Return False
                                  End If
                                  If ar.IsCompleted() Then
                                      Return goto_next()
                                  End If
                                  Return waitfor(ar.AsyncWaitHandle()) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Try
                                      Return eva(o, si.EndInvoke(ar)) AndAlso
                                             goto_end()
                                  Catch ex As Exception
                                      If event_comb_trace Then
                                          raise_error(error_type.warning,
                                                      "failed to end ISynchronizeInvoke.EndInvoke, ex ",
                                                      ex.Message)
                                      End If
                                      Return False
                                  End Try
                              End Function)
    End Function
End Module
