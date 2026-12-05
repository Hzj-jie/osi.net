
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.constants

Public Class ikeyvt2_ikeyvt_false(Of SEEK_RESULT)
    Implements ikeyvt(Of _false)

    Private ReadOnly impl As ikeyvt2(Of SEEK_RESULT)

    Public Sub New(ByVal impl As ikeyvt2(Of SEEK_RESULT))
        assert(Not impl Is Nothing)
        Me.impl = impl
    End Sub

    Private Function if_existing(ByVal key() As Byte,
                                 ByVal existing_do As Func(Of SEEK_RESULT, event_comb),
                                 ByVal not_existing_do As Func(Of event_comb),
                                 Optional ByVal on_success As Action = Nothing) As event_comb
        assert(Not existing_do Is Nothing)
        assert(Not not_existing_do Is Nothing)
        Dim ec As event_comb = Nothing
        Dim sr As ref(Of SEEK_RESULT) = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  sr = New ref(Of SEEK_RESULT)()
                                  r = New ref(Of Boolean)()
                                  ec = impl.seek(key, sr, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If (+r) Then
                                          ec = existing_do(+sr)
                                      Else
                                          ec = not_existing_do()
                                      End If
                                      Return If(ec Is Nothing,
                                                goto_end(),
                                                waitfor(ec) AndAlso goto_next())
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If Not ec.end_result() Then
                                      Return False
                                  End If
                                  If Not on_success Is Nothing Then
                                      on_success()
                                  End If
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Function delete_then_write(Of VT)(ByVal sr As SEEK_RESULT,
                                                     ByVal key() As Byte,
                                                     ByVal v As VT,
                                                     ByVal result As ref(Of Boolean),
                                                     ByVal read_existing As Func(Of SEEK_RESULT,
                                                                                    ref(Of VT),
                                                                                    event_comb),
                                                     ByVal delete_existing As Func(Of SEEK_RESULT,
                                                                                      ref(Of Boolean),
                                                                                      event_comb),
                                                     ByVal write_new As Func(Of Byte(),
                                                                                VT,
                                                                                ref(Of Boolean),
                                                                                event_comb)) As event_comb
        assert(Not read_existing Is Nothing)
        assert(Not delete_existing Is Nothing)
        assert(Not write_new Is Nothing)
        Dim ec As event_comb = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Dim old_v As ref(Of VT) = Nothing
        Dim restored As ref(Of Boolean) = Nothing
        Dim write_ok As Boolean = False
        Return New event_comb(Function() As Boolean
                                  r = New ref(Of Boolean)()
                                  old_v = New ref(Of VT)()
                                  ec = read_existing(sr, old_v)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      ec = delete_existing(sr, r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() AndAlso (+r) Then
                                      ec = write_new(key, v, r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  write_ok = ec.end_result()
                                  If write_ok AndAlso (+r) Then
                                      Return eva(result, True) AndAlso
                                             goto_end()
                                  End If
                                  restored = New ref(Of Boolean)()
                                  ec = write_new(key, +old_v, restored)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         (+restored) AndAlso
                                         write_ok AndAlso
                                         eva(result, False) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Private Function delete_then_write(ByVal sr As SEEK_RESULT,
                                       ByVal key() As Byte,
                                       ByVal ts As Int64,
                                       ByVal result As ref(Of Boolean)) As event_comb
        Return delete_then_write(sr,
                                 key,
                                 ts,
                                 result,
                                 AddressOf impl.read_existing_timestamp,
                                 AddressOf impl.delete_existing_timestamp,
                                 AddressOf impl.write_new_timestamp)
    End Function

    Private Function delete_then_write(ByVal sr As SEEK_RESULT,
                                       ByVal key() As Byte,
                                       ByVal value() As Byte,
                                       ByVal result As ref(Of Boolean)) As event_comb
        Return delete_then_write(sr,
                                 key,
                                 value,
                                 result,
                                 AddressOf impl.read_existing,
                                 AddressOf impl.delete_existing,
                                 AddressOf impl.write_new)
    End Function

    Private Function amuw_existing(ByVal sr As SEEK_RESULT,
                                   ByVal key() As Byte,
                                   ByVal value() As Byte,
                                   ByVal ts As Int64,
                                   ByVal result As ref(Of Boolean),
                                   ByVal existing_do As Func(Of SEEK_RESULT,
                                                                Byte(),
                                                                Byte(),
                                                                ref(Of Boolean),
                                                                event_comb)) As event_comb
        assert(Not existing_do Is Nothing)
        Dim r As ref(Of Boolean) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  r = New ref(Of Boolean)()
                                  ec = existing_do(sr, key, value, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If +r Then
                                          ec = delete_then_write(sr, key, ts, r)
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      Else
                                          Return eva(result, False) AndAlso
                                                 goto_end()
                                      End If
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Private Function amuw_new(ByVal key() As Byte,
                              ByVal value() As Byte,
                              ByVal ts As Int64,
                              ByVal result As ref(Of Boolean)) As event_comb
        Dim r As ref(Of Boolean) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  r = New ref(Of Boolean)()
                                  ec = impl.write_new(key, value, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If +r Then
                                          ec = impl.write_new_timestamp(key, ts, r)
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      Else
                                          Return eva(result, False) AndAlso
                                                 goto_end()
                                      End If
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Private Function amuw(ByVal key() As Byte,
                          ByVal value() As Byte,
                          ByVal ts As Int64,
                          ByVal result As ref(Of Boolean),
                          ByVal existing_do As Func(Of SEEK_RESULT,
                                                       Byte(),
                                                       Byte(),
                                                       ref(Of Boolean),
                                                       event_comb)) As event_comb
        Dim local_r As New ref(Of Boolean)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return amuw_existing(sr, key, value, ts, local_r, existing_do)
                           End Function,
                           Function() As event_comb
                               Return amuw_new(key, value, ts, local_r)
                           End Function,
                           Sub() eva(result, +local_r))
    End Function

    Public Function append(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).append
        Return amuw(key, value, ts, result, Function(sr, k, v, r) impl.append_existing(sr, v, r))
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).capacity
        Return impl.capacity(result)
    End Function

    Private Function delete_existing(ByVal sr As SEEK_RESULT,
                                     ByVal result As ref(Of Boolean)) As event_comb
        Dim r As ref(Of Boolean) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  r = New ref(Of Boolean)()
                                  ec = impl.delete_existing(sr, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If +r Then
                                          ec = impl.delete_existing_timestamp(sr, r)
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      Else
                                          Return eva(result, False) AndAlso
                                                 goto_end()
                                      End If
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function delete(ByVal key() As Byte,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).delete
        Dim local_r As New ref(Of Boolean)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return delete_existing(sr, local_r)
                           End Function,
                           Function() As event_comb
                               assert(eva(result, False))
                               Return Nothing
                           End Function,
                           Sub() eva(result, +local_r))
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).empty
        Return impl.empty(result)
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).full
        Return impl.full(result)
    End Function

    Public Function heartbeat() As event_comb Implements ikeyvt(Of _false).heartbeat
        Return impl.heartbeat()
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).keycount
        Return impl.keycount(result)
    End Function

    Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvt(Of _false).list
        Return impl.list(result)
    End Function

    Public Function modify(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).modify
        Return amuw(key,
                    value,
                    ts,
                    result,
                    Function(sr, k, v, r) delete_then_write(sr, k, v, r))
    End Function

    Private Function read_existing(ByVal sr As SEEK_RESULT,
                                   ByVal result As ref(Of Byte()),
                                   ByVal ts As ref(Of Int64)) As event_comb
        Dim ec As event_comb = Nothing
        Dim v As ref(Of Byte()) = Nothing
        Dim t As ref(Of Int64) = Nothing
        Return New event_comb(Function() As Boolean
                                  v = New ref(Of Byte())()
                                  ec = impl.read_existing(sr, v)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      t = New ref(Of Int64)()
                                      ec = impl.read_existing_timestamp(sr, t)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +v) AndAlso
                                         eva(ts, +t) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function read(ByVal key() As Byte,
                         ByVal result As ref(Of Byte()),
                         ByVal ts As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).read
        Dim local_r As New ref(Of Byte())()
        Dim local_ts As New ref(Of Int64)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return read_existing(sr, local_r, local_ts)
                           End Function,
                           Function() As event_comb
                               assert(eva(result, DirectCast(Nothing, Byte())))
                               assert(eva(ts, npos))
                               Return Nothing
                           End Function,
                           Sub()
                               eva(result, +local_r)
                               eva(ts, +local_ts)
                           End Sub)
    End Function

    Public Function retire() As event_comb Implements ikeyvt(Of _false).retire
        Return impl.retire()
    End Function

    Public Function seek(ByVal key() As Byte,
                         ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).seek
        Return impl.seek(key, New ref(Of SEEK_RESULT)(), result)
    End Function

    Public Function sizeof(ByVal key() As Byte,
                           ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).sizeof
        Dim local_r As New ref(Of Int64)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return impl.sizeof_existing(sr, local_r)
                           End Function,
                           Function() As event_comb
                               assert(eva(result, npos))
                               Return Nothing
                           End Function,
                           Sub() eva(result, +local_r))
    End Function

    Public Function [stop]() As event_comb Implements ikeyvt(Of _false).stop
        Return impl.stop()
    End Function

    Public Function unique_write(ByVal key() As Byte,
                                 ByVal value() As Byte,
                                 ByVal ts As Int64,
                                 ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt(Of _false).unique_write
        Return amuw(key,
                    value,
                    ts,
                    result,
                    Function(sr As SEEK_RESULT, k() As Byte, v() As Byte, r As ref(Of Boolean)) As event_comb
                        Return New event_comb(Function() As Boolean
                                                  Return eva(r, False) AndAlso
                                                         goto_end()
                                              End Function)
                    End Function)
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt(Of _false).valuesize
        Return impl.valuesize(result)
    End Function
End Class
