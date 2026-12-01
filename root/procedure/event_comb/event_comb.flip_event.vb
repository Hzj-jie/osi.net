
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.event

Partial Public Class event_comb
    Public Function repeat_when_high(Of T As flip_event)(ByVal f As flip_event.[New](Of T)) As T
        assert(Not f Is Nothing)
        Dim sync As New Object()
        Dim active_e As event_comb = Nothing
        Dim active_c As event_comb = Nothing
        Return f(flip_event.events.of(Sub()
                                          Dim prev_e As event_comb = Nothing
                                          Dim prev_c As event_comb = Nothing
                                          Dim loop_ec As event_comb = Nothing
                                          loop_ec = New event_comb(Function() As Boolean
                                                                       Dim next_c As event_comb = Nothing
                                                                       SyncLock sync
                                                                           If Not Object.ReferenceEquals(active_e, loop_ec) Then
                                                                               Return goto_end()
                                                                           End If
                                                                           next_c = renew()
                                                                           active_c = next_c
                                                                       End SyncLock
                                                                       Return waitfor(next_c)
                                                                   End Function)
                                          SyncLock sync
                                              prev_e = active_e
                                              prev_c = active_c
                                              active_e = loop_ec
                                              active_c = Nothing
                                          End SyncLock
                                          If Not prev_e Is Nothing Then
                                              prev_e.cancel()
                                          End If
                                          If Not prev_c Is Nothing Then
                                              prev_c.cancel()
                                          End If
                                          assert_begin(loop_ec)
                                      End Sub,
                                      Sub()
                                          Dim prev_e As event_comb = Nothing
                                          Dim prev_c As event_comb = Nothing
                                          SyncLock sync
                                              prev_e = active_e
                                              prev_c = active_c
                                              active_e = Nothing
                                              active_c = Nothing
                                          End SyncLock
                                          If Not prev_e Is Nothing Then
                                              prev_e.cancel()
                                          End If
                                          If Not prev_c Is Nothing Then
                                              prev_c.cancel()
                                          End If
                                      End Sub))
    End Function
End Class
