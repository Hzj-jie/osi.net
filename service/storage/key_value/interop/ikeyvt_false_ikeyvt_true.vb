
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils

Friend Class ikeyvt_false_ikeyvt_true
    Implements ikeyvt(Of _true)

    Private ReadOnly impl As ikeyvt(Of _false)
    Private ReadOnly l As ref(Of event_comb_lock)

    Public Sub New(ByVal impl As ikeyvt(Of _false))
        assert(Not impl Is Nothing)
        Me.impl = impl
        Me.l = New ref(Of event_comb_lock)()
    End Sub

    Public Function append(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).append
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.append(key, value, ts, local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).capacity
        Dim local_r As New ref(Of Int64)()
        Return l.locked(Function() impl.capacity(local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function delete(ByVal key() As Byte,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).delete
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.delete(key, local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).empty
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.empty(local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).full
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.full(local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function heartbeat() As event_comb Implements ikeyvt(Of _true).heartbeat
        Return l.locked(AddressOf impl.heartbeat)
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).keycount
        Dim local_r As New ref(Of Int64)()
        Return l.locked(Function() impl.keycount(local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _true).list
        Dim local_r As New ref(Of vector(Of Byte()))()
        Return l.locked(Function() impl.list(local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function modify(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).modify
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.modify(key, value, ts, local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function read(ByVal key() As Byte,
                         ByVal result As ref(Of Byte()),
                         ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).read
        Dim local_r As New ref(Of Byte())()
        Dim local_ts As New ref(Of Int64)()
        Return l.locked(Function() impl.read(key, local_r, local_ts),
                        Sub()
                            eva(result, +local_r)
                            eva(ts, +local_ts)
                        End Sub)
    End Function

    Public Function retire() As event_comb Implements ikeyvt(Of _true).retire
        Return l.locked(AddressOf impl.retire)
    End Function

    Public Function seek(ByVal key() As Byte,
                         ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _true).seek
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.seek(key, local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function sizeof(ByVal key() As Byte,
                           ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).sizeof
        Dim local_r As New ref(Of Int64)()
        Return l.locked(Function() impl.sizeof(key, local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function [stop]() As event_comb Implements ikeyvt(Of _true).stop
        Return l.locked(AddressOf impl.stop)
    End Function

    Public Function unique_write(ByVal key() As Byte,
                                 ByVal value() As Byte,
                                 ByVal ts As Int64,
                                 ByVal result As ref(Of Boolean)) As event_comb _
                                Implements ikeyvt(Of _true).unique_write
        Dim local_r As New ref(Of Boolean)()
        Return l.locked(Function() impl.unique_write(key, value, ts, local_r),
                        Sub() eva(result, +local_r))
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _true).valuesize
        Dim local_r As New ref(Of Int64)()
        Return l.locked(Function() impl.valuesize(local_r),
                        Sub() eva(result, +local_r))
    End Function
End Class
