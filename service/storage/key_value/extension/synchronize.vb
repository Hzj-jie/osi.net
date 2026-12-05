
Imports System.Runtime.CompilerServices
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

Public Module _synchronize
    Private ReadOnly empty_array() As Byte
    Private Const lock_failure_interval_ms As Int64 = 1 * second_milli

    Private NotInheritable Class locked_sync_event_comb
        Inherits event_comb

        Public Sub New(ByVal inner As event_comb,
                       ByVal cancelled As signal_event,
                       ByVal on_complete As Action)
            MyBase.New(Function() As Boolean
                           Return waitfor(inner) AndAlso
                                  goto_next()
                       End Function,
                       Function() As Boolean
                           If cancelled.marked() Then
                               Return False
                           End If
                           on_complete()
                           Return inner.end_result() AndAlso
                                  goto_end()
                       End Function)
            attach_suspending(Sub() cancelled.mark())
        End Sub
    End Class

    Sub New()
        empty_array = {byte_0}
    End Sub

    <Extension()> Public Function locked(ByVal i As istrkeyvt,
                                         ByVal key As String,
                                         ByVal d As Func(Of event_comb),
                                         Optional ByVal result As ref(Of Boolean) = Nothing,
                                         Optional ByVal wait_ms As Int64 = npos) As event_comb
        Dim cancelled As New signal_event()
        Dim acquired As New ref(Of Boolean)()
        Dim lock_completed As Boolean = False
        Dim r As Boolean = False
        Dim ec As event_comb = Nothing
        Dim inner As New event_comb(Function() As Boolean
                                        If d Is Nothing OrElse cancelled.marked() Then
                                            Return False
                                        End If
                                        ec = lock(i, key, acquired, wait_ms, cancelled)
                                        Return waitfor(ec) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        lock_completed = True
                                        If ec.end_result() Then
                                            If (+acquired) Then
                                                If cancelled.marked() Then
                                                    ec = Nothing
                                                    Return goto_next()
                                                End If
                                                Try
                                                    ec = d()
                                                Catch ex As Exception
                                                    log_unhandled_exception(ex)
                                                    ec = Nothing
                                                    Return goto_next()
                                                End Try
                                                If Not waitfor(ec) Then
                                                    ec = Nothing
                                                End If
                                                Return goto_next()
                                            Else
                                                Return goto_end()
                                            End If
                                        Else
                                            Return False
                                        End If
                                    End Function,
                                    Function() As Boolean
                                        r = Not ec Is Nothing AndAlso ec.end_result()
                                        ec = release(i, key, New ref(Of Boolean)())
                                        Return waitfor(ec) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        Return ec.end_result() AndAlso
                                               r AndAlso
                                               goto_end()
                                    End Function)
        Return New locked_sync_event_comb(inner,
                                          cancelled,
                                          Sub()
                                              If lock_completed Then
                                                  eva(result, +acquired)
                                              End If
                                          End Sub)
    End Function

    Private Function lock(ByVal i As istrkeyvt,
                          ByVal key As String,
                          ByVal result As ref(Of Boolean),
                          ByVal wait_ms As Int64,
                          ByVal cancelled As signal_event) As event_comb
        Dim start_ms As Int64 = 0
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  If i Is Nothing Then
                                      Return False
                                  End If
                                  If wait_ms >= 0 Then
                                      start_ms = nowadays.milliseconds()
                                  End If
                                  Return goto_next()
                              End Function,
                              Function() As Boolean
                                  If Not cancelled Is Nothing AndAlso cancelled.marked() Then
                                      Return False
                                  End If
                                  local_r = New ref(Of Boolean)()
                                  ec = i.unique_write(key, empty_array, local_r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() AndAlso (+local_r) Then
                                      Return eva(result, True) AndAlso
                                             goto_end()
                                  End If
                                  If Not cancelled Is Nothing AndAlso cancelled.marked() Then
                                      Return False
                                  End If
                                  Dim sleep_ms As Int64 = lock_failure_interval_ms
                                  If wait_ms >= 0 Then
                                      Dim remaining_ms As Int64 = wait_ms - (nowadays.milliseconds() - start_ms)
                                      If remaining_ms <= 0 Then
                                          eva(result, False)
                                          If Not ec.end_result() Then
                                              Return False
                                          End If
                                          Return goto_end()
                                      End If
                                      sleep_ms = min(lock_failure_interval_ms, remaining_ms)
                                  End If
                                  Return If(cancelled Is Nothing,
                                            waitfor(sleep_ms),
                                            waitfor(cancelled, sleep_ms)) AndAlso
                                         goto_prev()
                              End Function)
    End Function

    <Extension()> Public Function lock(ByVal i As istrkeyvt,
                                       ByVal key As String,
                                       Optional ByVal result As ref(Of Boolean) = Nothing,
                                       Optional ByVal wait_ms As Int64 = npos) As event_comb
        Return lock(i, key, result, wait_ms, Nothing)
    End Function

    <Extension()> Public Function release(ByVal i As istrkeyvt,
                                          ByVal key As String,
                                          Optional ByVal result As ref(Of Boolean) = Nothing) As event_comb
        result.renew()
        Return event_comb.chain_before(Function() As Boolean
                                           Return Not i Is Nothing
                                       End Function,
                                       Function() As event_comb
                                           Return i.delete(key, result)
                                       End Function)
    End Function
End Module
