
Imports System.Runtime.CompilerServices
Imports osi.root.template
Imports osi.root.formation
Imports osi.root.connector
Imports osi.root.envs

Public Module _qless2_stream
    <Extension()> Public Function push(Of T, MAX_COUNT As _int64)(ByVal i As qless2_stream(Of T, MAX_COUNT),
                                                                  ByVal d() As T,
                                                                  ByVal timeout_ms As Int64) As event_comb
        Return push(i, d, timeout_ms, timeslice_length_ms)
    End Function

    <Extension()> Public Function push(Of T, MAX_COUNT As _int64)(ByVal i As qless2_stream(Of T, MAX_COUNT),
                                                                  ByVal d() As T,
                                                                  ByVal timeout_ms As Int64,
                                                                  ByVal interval_ms As Int64) As event_comb
        Dim start_ms As Int64 = 0
        Return New event_comb(Function() As Boolean
                                  If i Is Nothing OrElse
                                     isemptyarray(d) OrElse
                                     array_size(d) >= qless2_stream(Of T, MAX_COUNT).max_size OrElse
                                     timeout_ms < 0 Then
                                      Return False
                                  End If
                                  start_ms = nowadays.milliseconds()
                                  Return goto_next()
                              End Function,
                              Function() As Boolean
                                  If i.push(d) Then
                                      Return goto_end()
                                  End If
                                  Dim elapsed_ms As Int64 = nowadays.milliseconds() - start_ms
                                  If elapsed_ms >= timeout_ms Then
                                      Return False
                                  End If
                                  Return waitfor(min(interval_ms, timeout_ms - elapsed_ms))
                              End Function)
    End Function
End Module
