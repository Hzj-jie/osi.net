
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.template
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.utils

Friend Class auto_heartbeat_ikeyvt_false
    Implements ikeyvt(Of _false)

    Private ReadOnly impl As ikeyvt(Of _false)

    Public Sub New(ByVal impl As ikeyvt(Of _false))
        assert(Not impl Is Nothing)
        Me.impl = impl
    End Sub

    Private Function retry(ByVal d As Func(Of event_comb),
                           Optional ByVal on_success As Action = Nothing) As event_comb
        assert(Not d Is Nothing)
        Dim ec As event_comb = Nothing
        Dim retried As Boolean = False
        Return New event_comb(Function() As Boolean
                                  If ec Is Nothing OrElse ec.end_result() Then
                                      ec = d()
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If Not on_success Is Nothing Then
                                          on_success()
                                      End If
                                      Return goto_end()
                                  ElseIf Not retried Then
                                      retried = True
                                      ec = impl.heartbeat()
                                      Return waitfor(ec) AndAlso
                                             goto_begin()
                                  Else
                                      Return False
                                  End If
                              End Function)
    End Function

    Private Function not_full_retry(ByVal d As Func(Of event_comb),
                                    Optional ByVal on_success As Action = Nothing) As event_comb
        assert(Not d Is Nothing)
        Dim ec As event_comb = Nothing
        Dim b As ref(Of Boolean) = Nothing
        Dim i As ref(Of Int64) = Nothing
        Dim retried As Boolean = False
        Return New event_comb(Function() As Boolean
                                  ec = d()
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If Not on_success Is Nothing Then
                                          on_success()
                                      End If
                                      Return goto_end()
                                  ElseIf retried Then
                                      Return False
                                  Else
                                      i = New ref(Of Int64)()
                                      ec = impl.capacity(i)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If (+i) <> npos AndAlso (+i) <= 0 Then
                                          Return False
                                      Else
                                          b = New ref(Of Boolean)()
                                          ec = impl.full(b)
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      End If
                                  Else
                                      Return goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  If Not b Is Nothing AndAlso
                                     ec.end_result() AndAlso
                                     (+b) Then
                                      Return False
                                  End If
                                  retried = True
                                  ec = impl.heartbeat()
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_begin()
                              End Function)
    End Function

    Public Function append(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).append
        Dim local_r As ref(Of Boolean) = Nothing
        Return not_full_retry(Function() As event_comb
                                  local_r = New ref(Of Boolean)()
                                  Return impl.append(key, value, ts, local_r)
                              End Function,
                              Sub() eva(result, +local_r))
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).capacity
        Dim local_r As ref(Of Int64) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Int64)()
                         Return impl.capacity(local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function delete(ByVal key() As Byte,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).delete
        Dim local_r As ref(Of Boolean) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Boolean)()
                         Return impl.delete(key, local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).empty
        Dim local_r As ref(Of Boolean) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Boolean)()
                         Return impl.empty(local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).full
        Dim local_r As ref(Of Boolean) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Boolean)()
                         Return impl.full(local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function heartbeat() As event_comb Implements ikeyvt(Of _false).heartbeat
        Return event_comb.succeeded()
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).keycount
        Dim local_r As ref(Of Int64) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Int64)()
                         Return impl.keycount(local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _false).list
        Dim local_r As ref(Of vector(Of Byte())) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of vector(Of Byte()))()
                         Return impl.list(local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function modify(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).modify
        Dim local_r As ref(Of Boolean) = Nothing
        Return not_full_retry(Function() As event_comb
                                  local_r = New ref(Of Boolean)()
                                  Return impl.modify(key, value, ts, local_r)
                              End Function,
                              Sub() eva(result, +local_r))
    End Function

    Public Function read(ByVal key() As Byte,
                         ByVal result As ref(Of Byte()),
                         ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).read
        Dim local_r As ref(Of Byte()) = Nothing
        Dim local_ts As ref(Of Int64) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Byte())()
                         local_ts = New ref(Of Int64)()
                         Return impl.read(key, local_r, local_ts)
                     End Function,
                     Sub()
                         eva(result, +local_r)
                         eva(ts, +local_ts)
                     End Sub)
    End Function

    Public Function retire() As event_comb Implements ikeyvt(Of _false).retire
        Return retry(Function() impl.retire())
    End Function

    Public Function seek(ByVal key() As Byte,
                         ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).seek
        Dim local_r As ref(Of Boolean) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Boolean)()
                         Return impl.seek(key, local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function sizeof(ByVal key() As Byte,
                           ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).sizeof
        Dim local_r As ref(Of Int64) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Int64)()
                         Return impl.sizeof(key, local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function

    Public Function [stop]() As event_comb Implements ikeyvt(Of _false).stop
        Return retry(Function() impl.stop())
    End Function

    Public Function unique_write(ByVal key() As Byte,
                                 ByVal value() As Byte,
                                 ByVal ts As Int64,
                                 ByVal result As ref(Of Boolean)) As event_comb _
                                Implements ikeyvt(Of _false).unique_write
        Dim local_r As ref(Of Boolean) = Nothing
        Return not_full_retry(Function() As event_comb
                                  local_r = New ref(Of Boolean)()
                                  Return impl.unique_write(key, value, ts, local_r)
                              End Function,
                              Sub() eva(result, +local_r))
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).valuesize
        Dim local_r As ref(Of Int64) = Nothing
        Return retry(Function() As event_comb
                         local_r = New ref(Of Int64)()
                         Return impl.valuesize(local_r)
                     End Function,
                     Sub() eva(result, +local_r))
    End Function
End Class
