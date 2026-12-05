
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.procedure

Friend NotInheritable Class streamer_event_comb
    Inherits event_comb

    Public Sub New(ByVal steps() As Func(Of Boolean),
                   ByVal on_suspend As Action)
        MyBase.New(steps)
        assert(Not on_suspend Is Nothing)
        attach_suspending(Sub() on_suspend())
    End Sub
End Class

Public MustInherit Class flower(Of T)
    Private ReadOnly s As ref(Of singleentry)

    Public Sub New()
        s = New ref(Of singleentry)()
    End Sub

    Protected MustOverride Function flow() As event_comb

    Public MustOverride Function [stop]() As Boolean

    Public Function stopped() As Boolean
        Return s.in_use()
    End Function

    Public Shared Operator +(ByVal this As flower(Of T)) As event_comb
        Dim ec As event_comb = Nothing
        Return New streamer_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If this Is Nothing Then
                        Return False
                    Else
                        ec = this.flow()
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    Return assert(this.s.mark_in_use()) AndAlso
                           ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not this Is Nothing Then
                    this.stop()
                    If Not ec Is Nothing Then
                        ec.cancel()
                    End If
                    this.s.mark_in_use()
                End If
            End Sub)
    End Operator

    Public Shared Sub register_is_eos(ByVal f As Func(Of T, Boolean))
        global_resolver(Of Func(Of T, Boolean), flower(Of T)).register(f)
    End Sub

    Protected Shared Function is_eos(ByVal i As T) As Boolean
        If i Is Nothing Then
            Return True
        End If
        Dim f As Func(Of T, Boolean) = global_resolver(Of Func(Of T, Boolean), flower(Of T)).resolve_or_null()
        Return Not f Is Nothing AndAlso f(i)
    End Function
End Class
