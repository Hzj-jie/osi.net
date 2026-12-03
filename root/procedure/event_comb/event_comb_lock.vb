
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock.slimlock
Imports osi.root.template
Imports lock_t = osi.root.lock.slimlock.monitorlock

Public Module _event_comb_lock
    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Sub release(ByVal i As ref(Of event_comb_lock))
        assert(Not i Is Nothing)
        i.p.release()
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Sub wait(ByVal i As ref(Of event_comb_lock))
        assert(Not i Is Nothing)
        i.p.wait()
    End Sub

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function locked(ByVal i As ref(Of event_comb_lock),
                                         ByVal d As Func(Of event_comb)) As event_comb
        assert(Not i Is Nothing)
        assert(Not d Is Nothing)
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  Return waitfor(i) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Try
                                      ec = d()
                                  Catch
                                      i.release()
                                      Throw
                                  End Try
                                  If Not waitfor(ec) Then
                                      i.release()
                                      Return False
                                  End If
                                  Return goto_next()
                              End Function,
                              Function() As Boolean
                                  i.release()
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function locked(ByVal i As ref(Of event_comb_lock),
                                         ByVal d As Func(Of Boolean)) As event_comb
        assert(Not i Is Nothing)
        assert(Not d Is Nothing)
        Return New event_comb(Function() As Boolean
                                  Return waitfor(i) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Dim r As Boolean = False
                                  Try
                                      r = d()
                                  Finally
                                      i.release()
                                  End Try
                                  Return r AndAlso
                                         goto_end()
                              End Function)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function locked(ByVal i As ref(Of event_comb_lock),
                                         ByVal d As Action) As event_comb
        assert(Not d Is Nothing)
        Return locked(i, Function() As Boolean
                             d()
                             Return True
                         End Function)
    End Function
End Module

Public Structure event_comb_lock
    Implements islimlock
    Private Const NOT_IN_USE As Boolean = DirectCast(Nothing, Boolean)
    Private Const IN_USE As Boolean = Not NOT_IN_USE
    Private l As lock_t
    Private inuse As Boolean
    Private q As fixed_queue(Of Action, _max_uint16)

    Public Sub wait() Implements islimlock.wait
        l.wait()
        Dim v As Action = event_comb.wait()
        assert(Not v Is Nothing)
        If inuse = IN_USE Then
            q.emplace(v)
            v = Nothing
        Else
            inuse = IN_USE
        End If
        l.release()
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Sub release() Implements islimlock.release
        Dim v As Action = Nothing
        l.wait()
        assert(inuse = IN_USE)
        If q.empty() Then
            inuse = NOT_IN_USE
        Else
            assert(q.pop(v))
            assert(Not v Is Nothing)
        End If
        l.release()
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Function can_thread_owned() As Boolean Implements islimlock.can_thread_owned
        Return True
    End Function

    Public Function can_cross_thread() As Boolean Implements islimlock.can_cross_thread
        Return True
    End Function
End Structure

Public Structure event_comb_lock(Of SIZE As _int64)
    Implements islimlock
    Private Const NOT_IN_USE As Boolean = DirectCast(Nothing, Boolean)
    Private Const IN_USE As Boolean = Not NOT_IN_USE
    Private l As lock_t
    Private inuse As Boolean
    Private q As fixed_queue(Of Action, SIZE)

    Public Sub wait() Implements islimlock.wait
        l.wait()
        Dim v As Action = event_comb.wait()
        assert(Not v Is Nothing)
        If inuse = IN_USE Then
            q.emplace(v)
            v = Nothing
        Else
            inuse = IN_USE
        End If
        l.release()
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Sub release() Implements islimlock.release
        Dim v As Action = Nothing
        l.wait()
        assert(inuse = IN_USE)
        If q.empty() Then
            inuse = NOT_IN_USE
        Else
            v = q.pop()
            assert(Not v Is Nothing)
        End If
        l.release()
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Function can_thread_owned() As Boolean Implements islimlock.can_thread_owned
        Return True
    End Function

    Public Function can_cross_thread() As Boolean Implements islimlock.can_cross_thread
        Return True
    End Function
End Structure

Public Structure unlimited_event_comb_lock
    Implements islimlock
    Private Const NOT_IN_USE As Boolean = DirectCast(Nothing, Boolean)
    Private Const IN_USE As Boolean = Not NOT_IN_USE
    Private l As lock_t
    Private inuse As Boolean
    Private q As queue(Of ref(Of Action))

    Public Sub wait() Implements islimlock.wait
        l.wait()
        If q Is Nothing Then
            q = New queue(Of ref(Of Action))()
        End If
        Dim v As Action = event_comb.wait()
        assert(Not v Is Nothing)
        If inuse = IN_USE Then
            assert(q.push(ref.of(v)))
            v = Nothing
        Else
            inuse = IN_USE
        End If
        l.release()
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Sub release() Implements islimlock.release
        Dim v As Action = Nothing
        l.wait()
        assert(inuse = IN_USE)
        If q.empty() Then
            inuse = NOT_IN_USE
        Else
            v = +(q.front())
            assert(q.pop())
            assert(Not v Is Nothing)
        End If
        l.release()
        If Not v Is Nothing Then
            v()
        End If
    End Sub

    Public Function can_thread_owned() As Boolean Implements islimlock.can_thread_owned
        Return True
    End Function

    Public Function can_cross_thread() As Boolean Implements islimlock.can_cross_thread
        Return True
    End Function
End Structure
