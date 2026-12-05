
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock

Public Class event_comb_select(Of T)
    Private NotInheritable Class entry
        Public ReadOnly item As pair(Of T, Action)
        Public ReadOnly cancelled As ref(Of singleentry)
        Public ReadOnly completed As ref(Of singleentry)

        Public Sub New(ByVal item As pair(Of T, Action),
                       ByVal cancelled As ref(Of singleentry),
                       ByVal completed As ref(Of singleentry))
            assert(Not item Is Nothing)
            assert(Not cancelled Is Nothing)
            assert(Not completed Is Nothing)
            Me.item = item
            Me.cancelled = cancelled
            Me.completed = completed
        End Sub
    End Class

    Private NotInheritable Class queue_event_comb
        Inherits event_comb

        Public Sub New(ByVal step0 As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(step0)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Private Const default_wait_ms As Int64 = 1
    Private ReadOnly rcec As reference_count_event_comb_2
    Private ReadOnly q As qless2(Of entry)
    Private ReadOnly s As vector(Of pair(Of T, Action))

    Public Sub New(ByVal init As Func(Of event_comb),
                   ByVal final As Func(Of event_comb),
                   Optional ByVal wait_ms As Int64 = default_wait_ms)
        rcec = reference_count_event_comb_2.ctor(init,
                                                 Function() As event_comb
                                                     Dim ec As event_comb = Nothing
                                                     Return New event_comb(Function() As Boolean
                                                                               ec = [select]()
                                                                               Return waitfor(ec) AndAlso
                                                                                      goto_next()
                                                                           End Function,
                                                                           Function() As Boolean
                                                                               If ec.end_result() Then
                                                                                   selected()
                                                                                   Return waitfor(wait_ms) AndAlso
                                                                                          goto_end()
                                                                               Else
                                                                                   Return False
                                                                               End If
                                                                           End Function)
                                                 End Function,
                                                 final)
        q = New qless2(Of entry)()
        s = New vector(Of pair(Of T, Action))()
    End Sub

    Public Sub New(Optional ByVal wait_ms As Int64 = default_wait_ms)
        Me.New(Nothing, Nothing, wait_ms)
    End Sub

    Public Function queue(ByVal i As T) As event_comb
        Dim cancelled As New ref(Of singleentry)()
        Dim completed As New ref(Of singleentry)()
        Return New queue_event_comb(
            Function() As Boolean
                rcec.bind()
                Dim v As Action = event_comb.wait()
                Dim v2 As Action = Sub()
                                       If completed.p.mark_in_use() Then
                                           v()
                                           rcec.release()
                                       End If
                                   End Sub
                q.emplace(New entry(pair.emplace_of(copy_no_error(i), v2), cancelled, completed))
                Return goto_end()
            End Function,
            Sub()
                cancelled.p.mark_in_use()
            End Sub)
    End Function

    Public Function empty() As Boolean
        Return q.empty()
    End Function

    Public Function size() As UInt32
        Return q.size()
    End Function

    Protected Overridable Function [select](ByVal i As T) As Boolean
        Return assert(False)
    End Function

    Protected Sub foreach(ByVal d As Func(Of pair(Of T, Action), Boolean))
        assert(Not d Is Nothing)
        Dim s As Int64 = q.size()
        While s > 0
            Dim e As entry = Nothing
            assert(q.pop(e))
            assert(Not e Is Nothing)
            If e.cancelled.p.in_use() Then
                If e.completed.p.mark_in_use() Then
                    rcec.release()
                End If
            ElseIf Not e.item.second Is Nothing Then
                If d(e.item) Then
                    [select](e.item)
                Else
                    q.emplace(e)
                End If
            End If
            s -= 1
        End While
    End Sub

    Protected Sub sync_select()
        foreach(Function(p As pair(Of T, Action)) As Boolean
                    Return [select](p.first)
                End Function)
    End Sub

    Protected Overridable Function [select]() As event_comb
        Return sync_async(AddressOf sync_select)
    End Function

    Protected Sub [select](ByVal i As pair(Of T, Action))
        assert(Not i Is Nothing)
        assert(Not i.second Is Nothing)
        'must use emplace_back to ensure the pair in q and s is the same instance
        s.emplace_back(i)
    End Sub

    Protected Function selected_count() As UInt32
        Return s.size()
    End Function

    Private Sub selected()
        If Not s.empty() Then
            For i As UInt32 = 0 To s.size() - uint32_1
                assert(Not s(i).second Is Nothing)
                s(i).second()
                s(i).second = Nothing
            Next
            s.clear()
        End If
    End Sub
End Class
