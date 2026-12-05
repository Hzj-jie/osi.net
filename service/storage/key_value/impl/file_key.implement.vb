
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

Partial Public Class file_key
    Implements ikeyvt2(Of String)

    Public Function append_existing(ByVal key As String,
                                    ByVal value() As Byte,
                                    ByVal result As ref(Of Boolean)) As event_comb _
                                   Implements ikeyvt2(Of String).append_existing
        Return write_file(key, value, result, True)
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of String).capacity
        Return sync_async(Function() As Boolean
                              Return eva(result, CLng(min(ci.capacity(), CULng(max_int64))))
                          End Function)
    End Function

    Public Function delete_existing(ByVal key As String,
                                    ByVal result As ref(Of Boolean)) As event_comb _
                                   Implements ikeyvt2(Of String).delete_existing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  ec = delete_file(key)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return eva(result, ec.end_result()) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function delete_existing_timestamp(ByVal key As String,
                                              ByVal result As ref(Of Boolean)) As event_comb _
                                             Implements ikeyvt2(Of String).delete_existing_timestamp
        Return New event_comb(Function() As Boolean
                                  Return eva(result, True) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of String).empty
        Dim ec As event_comb = Nothing
        Dim r As ref(Of String()) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = New ref(Of String())()
                    ec = list_files(r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(result, isemptyarray(+r)) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of String).full
        Return sync_async(Sub()
                              assert(eva(result, ci.capacity() = 0))
                          End Sub)
    End Function

    Public Function heartbeat() As event_comb Implements ikeyvt2(Of String).heartbeat
        Return create_directory(dr)
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of String).keycount
        Dim ec As event_comb = Nothing
        Dim r As ref(Of String()) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = New ref(Of String())()
                    ec = list_files(r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(result, array_size(+r)) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb _
                        Implements ikeyvt2(Of String).list
        Dim ec As event_comb = Nothing
        Dim r As ref(Of String()) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = New ref(Of String())()
                    ec = list_files(r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end_result() Then
                        Return False
                    End If
                    Dim v As New vector(Of Byte())()
                    For i As Int32 = 0 To array_size_i(+r) - 1
                        Dim k() As Byte = Nothing
                        If key((+r)(i), k) Then
                            v.emplace_back(k)
                        End If
                    Next
                    Return eva(result, v) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function read_existing(ByVal key As String,
                                  ByVal result As ref(Of Byte())) As event_comb _
                                 Implements ikeyvt2(Of String).read_existing
        Return read_file(key, result)
    End Function

    Public Function read_existing_timestamp(ByVal key As String,
                                            ByVal ts As ref(Of Int64)) As event_comb _
                                           Implements ikeyvt2(Of String).read_existing_timestamp
        Return get_timestamp(key, ts)
    End Function

    Public Function retire() As event_comb Implements ikeyvt2(Of String).retire
        Return clear_directory(dr)
    End Function

    Public Function seek(ByVal key() As Byte,
                         ByVal r As ref(Of String),
                         ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of String).seek
        Dim f As String = Nothing
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Boolean) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If Not file_full_path(key, f) Then
                        'should never happen
                        Return False
                    End If
                    assert(Not f.null_or_empty())
                    local_r = New ref(Of Boolean)()
                    ec = file_exists(f, local_r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(r, f) AndAlso
                           eva(result, +local_r) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function sizeof_existing(ByVal key As String,
                                    ByVal result As ref(Of Int64)) As event_comb _
                                   Implements ikeyvt2(Of String).sizeof_existing
        Return file_size(key, result)
    End Function

    Public Function [stop]() As event_comb Implements ikeyvt2(Of String).stop
        Return event_comb.succeeded()
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvt2(Of String).valuesize
        Return directory_size(dr.base_directory(), result)
    End Function

    Public Function write_new(ByVal key() As Byte,
                              ByVal value() As Byte,
                              ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvt2(Of String).write_new
        Dim f As String = Nothing
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not file_full_path(key, f) Then
                                      'should never happen
                                      Return False
                                  End If
                                  assert(Not f.null_or_empty())
                                  local_r = New ref(Of Boolean)()
                                  ec = write_file(f, value, local_r, False)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +local_r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function write_new_timestamp(ByVal key() As Byte,
                                        ByVal ts As Int64,
                                        ByVal result As ref(Of Boolean)) As event_comb _
                                       Implements ikeyvt2(Of String).write_new_timestamp
        Dim f As String = Nothing
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not file_full_path(key, f) Then
                                      'should never happen
                                      Return False
                                  End If
                                  assert(Not f.null_or_empty())
                                  local_r = New ref(Of Boolean)()
                                  ec = set_timestamp(f, ts, local_r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +local_r) AndAlso
                                         goto_end()
                              End Function)
    End Function
End Class
