
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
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

    Private NotInheritable Class locked_event_comb
        Inherits event_comb

        Public Sub New(ByVal inner As event_comb,
                       ByVal cancelled As ref(Of singleentry),
                       ByVal done As signal_event,
                       ByVal res As ref(Of Boolean),
                       Optional ByVal commit As Action = Nothing)
            MyBase.New({Function() As Boolean
                            inner.[do]()
                            If done.marked() Then
                                If (+res) AndAlso Not cancelled.p.in_use() Then
                                    If Not commit Is Nothing Then
                                        commit()
                                    End If
                                    Return goto_end()
                                End If
                                Return False
                            End If
                            Return waitfor(done) AndAlso
                                   goto_next()
                        End Function,
                        Function() As Boolean
                            If (+res) AndAlso Not cancelled.p.in_use() Then
                                If Not commit Is Nothing Then
                                    commit()
                                End If
                                Return goto_end()
                            End If
                            Return False
                        End Function})
            attach_suspending(Sub() cancelled.p.mark_in_use())
        End Sub
    End Class

    Private Function locked(ByVal acquire As Func(Of Boolean),
                            ByVal release As Action,
                            ByVal d As Func(Of event_comb),
                            Optional ByVal commit As Action = Nothing) As event_comb
        assert(Not acquire Is Nothing)
        assert(Not release Is Nothing)
        assert(Not d Is Nothing)
        Dim cancelled As New ref(Of singleentry)()
        Dim done As New signal_event()
        Dim res As New ref(Of Boolean)()
        Dim ec As event_comb = Nothing
        Dim inner As New event_comb(Function() As Boolean
                                        Return acquire() AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        If cancelled.p.in_use() Then
                                            release()
                                            done.mark()
                                            Return False
                                        End If
                                        Try
                                            ec = d()
                                        Catch
                                            release()
                                            done.mark()
                                            Throw
                                        End Try
                                        If Not waitfor(ec) Then
                                            release()
                                            done.mark()
                                            Return False
                                        End If
                                        Return goto_next()
                                    End Function,
                                    Function() As Boolean
                                        Dim r As Boolean = ec.end_result()
                                        release()
                                        res.set(r)
                                        done.mark()
                                        Return r AndAlso
                                               goto_end()
                                    End Function)
        Return New locked_event_comb(inner, cancelled, done, res, commit)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function locked(ByVal i As ref(Of event_comb_lock),
                                         ByVal d As Func(Of event_comb),
                                         Optional ByVal commit As Action = Nothing) As event_comb
        assert(Not i Is Nothing)
        Return locked(Function() As Boolean
                          Return waitfor(i)
                      End Function,
                      Sub()
                          i.release()
                      End Sub,
                      d,
                      commit)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function locked(Of T)(ByVal i As multilock(Of event_comb_lock),
                                               ByVal key As T,
                                               ByVal d As Func(Of event_comb),
                                               Optional ByVal commit As Action = Nothing) As event_comb
        assert(Not i Is Nothing)
        Return locked(Function() As Boolean
                          Return waitfor(i, key)
                      End Function,
                      Sub()
                          i.release(key)
                      End Sub,
                      d,
                      commit)
    End Function

    <MethodImpl(method_impl_options.aggressive_inlining)>
    <Extension()> Public Function locked(ByVal i As ref(Of event_comb_lock),
                                         ByVal d As Func(Of Boolean)) As event_comb
        assert(Not i Is Nothing)
        assert(Not d Is Nothing)
        Dim cancelled As New ref(Of singleentry)()
        Dim done As New signal_event()
        Dim res As New ref(Of Boolean)()
        Dim inner As New event_comb(Function() As Boolean
                                        Return waitfor(i) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        If cancelled.p.in_use() Then
                                            i.release()
                                            done.mark()
                                            Return False
                                        End If
                                        Dim r As Boolean = False
                                        Try
                                            r = d()
                                        Finally
                                            i.release()
                                            res.set(r)
                                            done.mark()
                                        End Try
                                        Return r AndAlso
                                               goto_end()
                                    End Function)
        Return New locked_event_comb(inner, cancelled, done, res)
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
