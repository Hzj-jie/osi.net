
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.service.transmitter

Public Class pipe(Of T)
    Private ReadOnly max_size As UInt32
    Private ReadOnly retries As Int32
    Private ReadOnly q As qless2(Of T)
    Private ReadOnly input_pending As pending_io_punishment(Of _true)
    Private ReadOnly output_pending As pending_io_punishment(Of _true)

    Public Sub New(ByVal max_size As UInt32,
                   ByVal retries As Int32,
                   ByVal enable_io_pending_punishment As Boolean)
        Me.max_size = max_size
        If retries = max_int32 Then
            retries -= 1
        End If
        Me.retries = retries
        q = New qless2(Of T)()
        If enable_io_pending_punishment Then
            input_pending = New pending_io_punishment(Of _true)()
            output_pending = New pending_io_punishment(Of _true)()
        End If
    End Sub

    Public Sub New(ByVal pipe As pipe(Of T))
        Me.New(assert_which.of(pipe).is_not_null().max_size,
               assert_which.of(pipe).is_not_null().retries,
               assert_which.of(pipe).is_not_null().enable_io_pending_punishment())
    End Sub

    Public Sub New()
        Me.New(uint32_0, npos, True)
    End Sub

    Public Function limited_size() As Boolean
        Return max_size > uint32_0
    End Function

    Public Function limited_retries() As Boolean
        Return retries >= 0
    End Function

    Public Function enable_io_pending_punishment() As Boolean
        Return Not input_pending Is Nothing AndAlso
               assert(Not output_pending Is Nothing)
    End Function

    Public Sub clear()
        q.clear()
    End Sub

    Public Function size() As UInt32
        Return q.size()
    End Function

    Public Function empty() As Boolean
        Return q.empty()
    End Function

    Private Function unlimited(ByVal v As Func(Of Boolean),
                               ByVal using_pending As pending_io_punishment(Of _true),
                               Optional ByVal stopped As ref(Of singleentry) = Nothing) As event_comb
        assert(retries < 0)
        assert(Not v Is Nothing)
        Return New event_comb(Function() As Boolean
                                  If Not stopped Is Nothing AndAlso stopped.in_use() Then
                                      Return False
                                  End If
                                  If v() Then
                                      If enable_io_pending_punishment() Then
                                          assert(Not using_pending Is Nothing)
                                          using_pending.reset()
                                      End If
                                      Return goto_end()
                                  Else
                                      If enable_io_pending_punishment() Then
                                          assert(Not using_pending Is Nothing)
                                          Dim pending_time_ms As Int64 = 0
                                          assert(using_pending.record(False, pending_time_ms))
                                          Return If(stopped Is Nothing,
                                                    waitfor(pending_time_ms),
                                                    waitfor(stopped, pending_time_ms))
                                      Else
                                          Return waitfor_yield()
                                      End If
                                  End If
                              End Function)
    End Function

    Private Function limited(ByVal v As Func(Of Boolean),
                             ByVal using_pending As pending_io_punishment(Of _true),
                             Optional ByVal stopped As ref(Of singleentry) = Nothing) As event_comb
        assert(retries >= 0)
        assert(Not v Is Nothing)
        Dim c As Int32 = 0
        Return New event_comb(Function() As Boolean
                                  c = retries + 1
                                  assert(c > 0)
                                  Return goto_next()
                              End Function,
                              Function() As Boolean
                                  If Not stopped Is Nothing AndAlso stopped.in_use() Then
                                      Return False
                                  End If
                                  c -= 1
                                  If v() Then
                                      If enable_io_pending_punishment() Then
                                          assert(Not using_pending Is Nothing)
                                          using_pending.reset()
                                      End If
                                      Return goto_end()
                                  Else
                                      If c = 0 Then
                                          Return False
                                      ElseIf enable_io_pending_punishment() Then
                                          assert(Not using_pending Is Nothing)
                                          Dim pending_time_ms As Int64 = 0
                                          assert(using_pending.record(False, pending_time_ms))
                                          Return If(stopped Is Nothing,
                                                    waitfor(pending_time_ms),
                                                    waitfor(stopped, pending_time_ms))
                                      Else
                                          Return waitfor_yield()
                                      End If
                                  End If
                              End Function)
    End Function

    Public Function push(ByVal c As T) As event_comb
        Return push(c, Nothing)
    End Function

    Public Function push(ByVal c As T, ByVal stopped As ref(Of singleentry)) As event_comb
        Return emplace(copy_no_error(c), stopped)
    End Function

    Public Function sync_push(ByVal c As T) As Boolean
        Return sync_emplace(copy_no_error(c))
    End Function

    Public Function sync_emplace(ByVal c As T) As Boolean
        If limited_size() Then
            Return q.emplace(c, max_size)
        Else
            q.emplace(c)
            Return True
        End If
    End Function

    Private Function unlimited_emplace(ByVal c As T, ByVal stopped As ref(Of singleentry)) As event_comb
        assert(max_size > 0)
        Return unlimited(Function() sync_emplace(c), input_pending, stopped)
    End Function

    Private Function limited_emplace(ByVal c As T, ByVal stopped As ref(Of singleentry)) As event_comb
        assert(max_size > 0)
        Return limited(Function() sync_emplace(c), input_pending, stopped)
    End Function

    Public Function emplace(ByVal c As T) As event_comb
        Return emplace(c, Nothing)
    End Function

    Public Function emplace(ByVal c As T, ByVal stopped As ref(Of singleentry)) As event_comb
        If limited_size() Then
            Return If(limited_retries(), limited_emplace(c, stopped), unlimited_emplace(c, stopped))
        Else
            Return New event_comb(Function() As Boolean
                                      If Not stopped Is Nothing AndAlso stopped.in_use() Then
                                          Return False
                                      End If
                                      q.emplace(c)
                                      Return goto_end()
                                  End Function)
        End If
    End Function

    Public Function sync_pop(ByRef r As T) As Boolean
        Return q.pop(r)
    End Function

    Private Function sync_pop(ByVal r As ref(Of T)) As Boolean
        Dim o As T = Nothing
        Return sync_pop(o) AndAlso
               eva(r, o)
    End Function

    Private Function unlimited_pop(ByVal r As ref(Of T)) As event_comb
        Return unlimited(Function() sync_pop(r), output_pending)
    End Function

    Private Function limited_pop(ByVal r As ref(Of T)) As event_comb
        Return limited(Function() sync_pop(r), output_pending)
    End Function

    Public Function pop(ByVal r As ref(Of T)) As event_comb
        Return If(limited_retries(), limited_pop(r), unlimited_pop(r))
    End Function
End Class
