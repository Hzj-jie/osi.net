
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.root.connector
Imports osi.service.dataprovider.constants.trigger_datawatcher

Friend NotInheritable Class datawatcher_event_comb
    Inherits event_comb

    Public Sub New(ByVal steps() As Func(Of Boolean),
                   ByVal on_suspend As Action)
        MyBase.New(steps)
        assert(Not on_suspend Is Nothing)
        attach_suspending(Sub() on_suspend())
    End Sub
End Class

Public Class trigger_datawatcher
    Implements idatawatcher

    Private ReadOnly interval_ms As Int64
    Private ReadOnly inuse As ref(Of singleentry)

    Public Sub New(Optional ByVal interval_ms As Int64 = default_interval_ms)
        If interval_ms < 0 Then
            interval_ms = default_interval_ms
        End If
        Me.interval_ms = interval_ms
        Me.inuse = New ref(Of singleentry)()
    End Sub

    Public Sub trigger()
        assert(Not inuse Is Nothing)
        inuse.mark_in_use()
    End Sub

    Protected Overridable Function run_watch() As event_comb
        Return event_comb.succeeded()
    End Function

    Public Function watch(ByVal exp As expiration_controller) As event_comb Implements idatawatcher.watch
        assert(Not exp Is Nothing)
        Dim ec As event_comb = Nothing
        Return New datawatcher_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If exp.expired() Then
                        Return False
                    End If
                    ec = run_watch()
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If exp.expired() Then
                        Return False
                    End If
                    If ec.end_result() Then
                        Return waitfor(Function() inuse.in_use() OrElse exp.expired(),
                                       interval_ms) AndAlso
                               goto_next()
                    Else
                        inuse.mark_not_in_use()
                        Return waitfor(Function() exp.expired(),
                                       interval_ms) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    If exp.expired() Then
                        Return False
                    End If
                    If Not ec.end_result() Then
                        Return False
                    End If
                    If inuse.mark_not_in_use() Then
                        Return goto_end()
                    Else
                        Return goto_begin()
                    End If
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function
End Class
