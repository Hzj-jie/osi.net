
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.constants
Imports osi.root.procedure
Imports osi.root.utils

Public Class ikeyvalue2_ikeyvalue(Of SEEK_RESULT)
    Implements ikeyvalue

    Private ReadOnly impl As ikeyvalue2(Of SEEK_RESULT)

    Public Sub New(ByVal impl As ikeyvalue2(Of SEEK_RESULT))
        assert(Not impl Is Nothing)
        Me.impl = impl
    End Sub

    Private Function if_existing(ByVal key() As Byte,
                                 ByVal existing_do As Func(Of SEEK_RESULT, event_comb),
                                 ByVal not_existing_do As Func(Of event_comb),
                                 Optional ByVal on_success As Action = Nothing,
                                 Optional ByVal cancellable As Boolean = False) As event_comb
        assert(Not existing_do Is Nothing)
        assert(Not not_existing_do Is Nothing)
        Dim ec As event_comb = Nothing
        Dim sr As ref(Of SEEK_RESULT) = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Dim steps() As Func(Of Boolean) = {
            Function() As Boolean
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
            End Function}
        If cancellable Then
            Return New storage_event_comb(steps,
                                          Sub()
                                              If Not ec Is Nothing Then
                                                  ec.cancel()
                                              End If
                                          End Sub)
        End If
        Return New event_comb(steps)
    End Function

    Public Function append(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.append
        Dim local_r As New ref(Of Boolean)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return impl.append_existing(sr, value, local_r)
                           End Function,
                           Function() As event_comb
                               Return impl.write_new(key, value, local_r)
                           End Function,
                           Sub() eva(result, +local_r))
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.capacity
        Return impl.capacity(result)
    End Function

    Public Function delete(ByVal key() As Byte,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.delete
        Dim local_r As New ref(Of Boolean)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return impl.delete_existing(sr, local_r)
                           End Function,
                           Function() As event_comb
                               assert(eva(result, False))
                               Return Nothing
                           End Function,
                           Sub() eva(result, +local_r))
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.empty
        Return impl.empty(result)
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.full
        Return impl.full(result)
    End Function

    Public Function heartbeat() As event_comb Implements ikeyvalue.heartbeat
        Return impl.heartbeat()
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.keycount
        Return impl.keycount(result)
    End Function

    Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue.list
        Return impl.list(result)
    End Function

    Private Function delete_then_write(ByVal sr As SEEK_RESULT,
                                       ByVal key() As Byte,
                                       ByVal value() As Byte,
                                       ByVal result As ref(Of Boolean)) As event_comb
        Dim ec As event_comb = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Dim old_value As ref(Of Byte()) = Nothing
        Dim restored As ref(Of Boolean) = Nothing
        Dim write_ok As Boolean = False
        Return New event_comb(Function() As Boolean
                                  r = New ref(Of Boolean)()
                                  old_value = New ref(Of Byte())()
                                  ec = impl.read_existing(sr, old_value)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      ec = impl.delete_existing(sr, r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() AndAlso (+r) Then
                                      ec = impl.write_new(key, value, r)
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
                                  ec = impl.write_new(key, +old_value, restored)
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

    Public Function modify(ByVal key() As Byte,
                           ByVal value() As Byte,
                           ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.modify
        Dim local_r As New ref(Of Boolean)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return delete_then_write(sr, key, value, local_r)
                           End Function,
                           Function() As event_comb
                               Return impl.write_new(key, value, local_r)
                           End Function,
                           Sub() eva(result, +local_r))
    End Function

    Public Function read(ByVal key() As Byte,
                         ByVal value As ref(Of Byte())) As event_comb Implements ikeyvalue.read
        Dim local_v As New ref(Of Byte())()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return impl.read_existing(sr, local_v)
                           End Function,
                           Function() As event_comb
                               assert(eva(value, DirectCast(Nothing, Byte())))
                               Return Nothing
                           End Function,
                           Sub() eva(value, +local_v),
                           cancellable:=True)
    End Function

    Public Function retire() As event_comb Implements ikeyvalue.retire
        Return impl.retire()
    End Function

    Public Function seek(ByVal key() As Byte,
                         ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.seek
        Return impl.seek(key, New ref(Of SEEK_RESULT)(), result)
    End Function

    Public Function sizeof(ByVal key() As Byte,
                           ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.sizeof
        Dim local_r As New ref(Of Int64)()
        Return if_existing(key,
                           Function(sr As SEEK_RESULT) As event_comb
                               Return impl.sizeof_existing(sr, local_r)
                           End Function,
                           Function() As event_comb
                               assert(eva(result, npos))
                               Return Nothing
                           End Function,
                           Sub() eva(result, +local_r),
                           cancellable:=True)
    End Function

    Public Function [stop]() As event_comb Implements ikeyvalue.stop
        Return impl.stop()
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.valuesize
        Return impl.valuesize(result)
    End Function
End Class
