
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.formation
Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.argument
Imports osi.service.device

<global_init(global_init_level.server_services)>
Public Class key_locked_istrkeyvt
    Implements istrkeyvt

    Private ReadOnly impl As istrkeyvt
    Private ReadOnly locks As multilock(Of event_comb_lock)

    Public Sub New(ByVal impl As istrkeyvt)
        assert(Not impl Is Nothing)
        Me.impl = impl
        Me.locks = New multilock(Of event_comb_lock)()
    End Sub

    Public Function lock(ByVal key As String) As Boolean
        Return waitfor(locks, key)
    End Function

    Public Sub release(ByVal key As String)
        locks.release(key)
    End Sub

    Private Function locked(ByVal key As String,
                            ByVal d As Func(Of event_comb),
                            Optional ByVal commit As Action = Nothing) As event_comb
        Return locks.locked(key, d, commit)
    End Function

    Public Function append(ByVal key As String,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
        Dim local_r As New ref(Of Boolean)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.append(key, value, ts, local_r)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                      End Sub)
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
        Return impl.capacity(result)
    End Function

    Public Function delete(ByVal key As String,
                           ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
        Dim local_r As New ref(Of Boolean)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.delete(key, local_r)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                      End Sub)
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
        Return impl.empty(result)
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
        Return impl.full(result)
    End Function

    Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
        Return impl.heartbeat()
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
        Return impl.keycount(result)
    End Function

    Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
        Return impl.list(result)
    End Function

    Public Function modify(ByVal key As String,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
        Dim local_r As New ref(Of Boolean)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.modify(key, value, ts, local_r)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                      End Sub)
    End Function

    Public Function read(ByVal key As String,
                         ByVal result As ref(Of Byte()),
                         ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
        Dim local_r As New ref(Of Byte())()
        Dim local_ts As New ref(Of Int64)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.read(key, local_r, local_ts)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                          eva(ts, +local_ts)
                      End Sub)
    End Function

    Public Function retire() As event_comb Implements istrkeyvt.retire
        Return impl.retire()
    End Function

    Public Function seek(ByVal key As String,
                         ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
        Dim local_r As New ref(Of Boolean)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.seek(key, local_r)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                      End Sub)
    End Function

    Public Function sizeof(ByVal key As String,
                           ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
        Dim local_r As New ref(Of Int64)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.sizeof(key, local_r)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                      End Sub)
    End Function

    Public Function [stop]() As event_comb Implements istrkeyvt.stop
        Return impl.stop()
    End Function

    Public Function unique_write(ByVal key As String,
                                 ByVal value() As Byte,
                                 ByVal ts As Int64,
                                 ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
        Dim local_r As New ref(Of Boolean)()
        Return locked(key,
                      Function() As event_comb
                          Return impl.unique_write(key, value, ts, local_r)
                      End Function,
                      Sub()
                          eva(result, +local_r)
                      End Sub)
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
        Return impl.valuesize(result)
    End Function

    Private Shared Sub init()
        assert(wrapper.register("key-locked",
                                Function(v As var,
                                         i As istrkeyvt,
                                         ByRef o As istrkeyvt) As Boolean
                                    o = New key_locked_istrkeyvt(i)
                                    Return True
                                End Function))
    End Sub
End Class
