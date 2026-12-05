
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation

Public Class dataprovider_datawatcher
    Inherits trigger_datawatcher

    Public Enum trigger_rule
        all
        one
    End Enum

    Private ReadOnly l As Object = New Object()
    Private last_trigger_time_ticks As Int64

    Public Sub New(ByVal rule As trigger_rule, ByVal ParamArray dps() As idataprovider)
        assert(Not isemptyarray(dps))
        Dim wdps() As weak_ref(Of idataprovider) = Nothing
        wdps = weak_refs.of(dps)
        For i As Int32 = 0 To dps.Length() - 1
            assert(Not dps(i) Is Nothing)
            dps(i).register_update_event(Me, Sub(x) x.rule_trigger(rule, wdps))
        Next
        If rule = trigger_rule.one OrElse dps.Length() = 1 Then
            For i As Int32 = 0 To dps.Length() - 1
                If dps(i).valid() Then
                    trigger()
                    Exit For
                End If
            Next
        Else
            rule_trigger(rule, wdps)
        End If
    End Sub

    Private Sub rule_trigger(ByVal rule As trigger_rule, ByVal dps() As weak_ref(Of idataprovider))
        assert(Not isemptyarray(dps))
        If rule = trigger_rule.one OrElse dps.Length() = 1 Then
            trigger()
        Else
            Dim should_trigger As Boolean = False
            SyncLock l
                Dim all_updated As Boolean = True
                Dim max_ticks As Int64 = last_trigger_time_ticks
                For i As Int32 = 0 To dps.Length() - 1
                    Dim p As idataprovider = (+(dps(i)))
                    If p Is Nothing OrElse
                       Not p.valid() OrElse
                       p.last_updated_ticks() <= last_trigger_time_ticks Then
                        all_updated = False
                        Exit For
                    End If
                    If p.last_updated_ticks() > max_ticks Then
                        max_ticks = p.last_updated_ticks()
                    End If
                Next
                If all_updated Then
                    last_trigger_time_ticks = max_ticks
                    should_trigger = True
                End If
            End SyncLock
            If should_trigger Then
                trigger()
            End If
        End If
    End Sub
End Class
