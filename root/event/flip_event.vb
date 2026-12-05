
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.lock

' A signal to notice to_high and to_low events. One instance may trigger either event for multiple times.
Public Class flip_event
    Private to_high As Action
    Private to_low As Action
    Private cancelled_flag As singleentry

    Public NotInheritable Class events
        Public to_high As Action
        Public to_low As Action

        Public Function with_to_high(ByVal v As Action) As events
            to_high = v
            Return Me
        End Function

        Public Function with_to_low(ByVal v As Action) As events
            to_low = v
            Return Me
        End Function

        Public Shared Function [of](ByVal to_high As Action, ByVal to_low As Action) As events
            Return New events() With {.to_high = to_high, .to_low = to_low}
        End Function

        Public Shared Function of_to_low(ByVal to_low As Action) As events
            Return New events() With {.to_low = to_low}
        End Function
    End Class

    Public Delegate Function [New](Of T As flip_event)(ByVal e As events) As T
    <Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1009:DeclareEventHandlersCorrectly")>
    Public Event cancelled()

    Protected Sub New(ByVal e As events)
        assert(Not e Is Nothing)
        Me.to_high = e.to_high
        Me.to_low = e.to_low
    End Sub

    Protected Sub raise_to_high()
        raise(atomic.read(to_high))
    End Sub

    Protected Sub raise_to_low()
        raise(atomic.read(to_low))
    End Sub

    Private Shared Sub raise(ByVal v As Action)
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Function is_cancelled() As Boolean
        Return cancelled_flag.in_use()
    End Function

    Public Sub cancel()
        atomic.eva(Of Action)(to_high, Nothing)
        atomic.eva(Of Action)(to_low, Nothing)
        If cancelled_flag.mark_in_use() Then
            RaiseEvent cancelled()
        End If
    End Sub
End Class
