
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utils
Imports osi.service.argument
Imports osi.service.device

<global_init(global_init_level.server_services)>
Public Class stopable_istrkeyvt
    Implements istrkeyvt

    Private NotInheritable Class stop_event_comb
        Inherits event_comb

        Public Sub New(ByVal inner As event_comb,
                       ByVal cancelled As signal_event)
            MyBase.New(Function() As Boolean
                           Return waitfor(inner) AndAlso
                                  goto_next()
                       End Function,
                       Function() As Boolean
                           Return Not cancelled.marked() AndAlso
                                  inner.end_result() AndAlso
                                  goto_end()
                       End Function)
            attach_suspending(Sub()
                                  cancelled.mark()
                                  queue_runner.trigger()
                              End Sub)
        End Sub
    End Class

    Private ReadOnly impl As istrkeyvt
    Private ReadOnly stopping As ref(Of singleentry)
    Private ReadOnly working As atomic_int

    Shared Sub New()
        assert(DirectCast(Nothing, Boolean) = False)
    End Sub

    Public Sub New(ByVal impl As istrkeyvt)
        assert(Not impl Is Nothing)
        Me.impl = impl
        Me.stopping = New ref(Of singleentry)()
        Me.working = New atomic_int()
    End Sub

    Public Function stopped() As Boolean
        Return stopping.in_use()
    End Function

    Private Function work(ByVal d As Func(Of event_comb),
                          Optional ByVal on_success As Action = Nothing) As event_comb
        assert(Not d Is Nothing)
        Dim inner As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If stopped() Then
                                      Return False
                                  End If
                                  Me.working.increment()
                                  If stopped() Then
                                      assert(Me.working.decrement() >= 0)
                                      Return False
                                  End If
                                  Dim ec As event_comb = Nothing
                                  inner = New event_comb(Function() As Boolean
                                                             Try
                                                                 ec = d()
                                                             Catch
                                                                 assert(Me.working.decrement() >= 0)
                                                                 Throw
                                                             End Try
                                                             If ec Is Nothing OrElse Not waitfor(ec) Then
                                                                 assert(Me.working.decrement() >= 0)
                                                                 Return False
                                                             End If
                                                             Return goto_next()
                                                         End Function,
                                                         Function() As Boolean
                                                             assert(Me.working.decrement() >= 0)
                                                             Return ec.end_result() AndAlso
                                                                    goto_end()
                                                         End Function)
                                  If Not waitfor(inner) Then
                                      assert(Me.working.decrement() >= 0)
                                      Return False
                                  End If
                                  Return goto_next()
                              End Function,
                              Function() As Boolean
                                  If Not inner.end_result() Then
                                      Return False
                                  End If
                                  If Not on_success Is Nothing Then
                                      on_success()
                                  End If
                                  Return goto_end()
                              End Function)
    End Function

    Public Function append(ByVal key As String,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.append(key, value, ts, local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
        Dim local_r As New ref(Of Int64)()
        Return work(Function() impl.capacity(local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function delete(ByVal key As String,
                           ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.delete(key, local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.empty(local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.full(local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
        Return work(Function() impl.heartbeat())
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
        Dim local_r As New ref(Of Int64)()
        Return work(Function() impl.keycount(local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
        Dim local_r As New ref(Of vector(Of String))()
        Return work(Function() impl.list(local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function modify(ByVal key As String,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.modify(key, value, ts, local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function read(ByVal key As String,
                         ByVal result As ref(Of Byte()),
                         ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
        Dim local_r As New ref(Of Byte())()
        Dim local_ts As New ref(Of Int64)()
        Return work(Function() impl.read(key, local_r, local_ts),
                    Sub()
                        eva(result, +local_r)
                        eva(ts, +local_ts)
                    End Sub)
    End Function

    Public Function retire() As event_comb Implements istrkeyvt.retire
        Return work(Function() impl.retire())
    End Function

    Public Function seek(ByVal key As String,
                         ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.seek(key, local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function sizeof(ByVal key As String,
                           ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
        Dim local_r As New ref(Of Int64)()
        Return work(Function() impl.sizeof(key, local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function [stop]() As event_comb Implements istrkeyvt.stop
        Dim cancelled As New signal_event()
        Dim ec As event_comb = Nothing
        Dim inner As New event_comb(Function() As Boolean
                                        If cancelled.marked() OrElse Not stopping.mark_in_use() Then
                                            Return False
                                        End If
                                        Return waitfor(Function() (+working) = 0 OrElse cancelled.marked()) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        If cancelled.marked() Then
                                            stopping.release()
                                            Return False
                                        End If
                                        Try
                                            ec = impl.stop()
                                        Catch
                                            stopping.release()
                                            Throw
                                        End Try
                                        If ec Is Nothing OrElse Not waitfor(ec) Then
                                            stopping.release()
                                            Return False
                                        End If
                                        Return goto_next()
                                    End Function,
                                    Function() As Boolean
                                        If ec.end_result() Then
                                            Return goto_end()
                                        End If
                                        stopping.release()
                                        Return False
                                    End Function)
        Return New stop_event_comb(inner, cancelled)
    End Function

    Public Function unique_write(ByVal key As String,
                                 ByVal value() As Byte,
                                 ByVal ts As Int64,
                                 ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
        Dim local_r As New ref(Of Boolean)()
        Return work(Function() impl.unique_write(key, value, ts, local_r),
                    Sub() eva(result, +local_r))
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
        Dim local_r As New ref(Of Int64)()
        Return work(Function() impl.valuesize(local_r),
                    Sub() eva(result, +local_r))
    End Function

    Private Shared Sub init()
        assert(wrapper.register("stopable",
                                Function(ByVal v As var,
                                         ByVal i As istrkeyvt,
                                         ByRef o As istrkeyvt) As Boolean
                                    o = New stopable_istrkeyvt(i)
                                    Return True
                                End Function))
    End Sub
End Class
