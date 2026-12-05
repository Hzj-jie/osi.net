
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

Partial Public Class cluster
    Public Function read(ByVal buff() As Byte, Optional ByVal offset As UInt32 = 0) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If free() OrElse empty() Then
                                      Return goto_end()
                                  Else
                                      If used_bytes() > max_uint32 Then
                                          Return False
                                      Else
                                          ec = virtdisk().read(data_disk_offset(), CUInt(used_bytes()), buff, offset)
                                          Return waitfor(ec) AndAlso
                                             goto_next()
                                      End If
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function read(ByVal r As ref(Of Byte())) As event_comb
        Dim ec As event_comb = Nothing
        Dim buff() As Byte = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not buff.resize(used_bytes()) Then
                                      Return False
                                  Else
                                      ec = read(buff)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(r, buff) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function delete() As event_comb
        Dim ec As event_comb = Nothing
        Dim old_used As Int64 = 0
        Dim old_next_id As Int64 = INVALID_ID
        Dim old_prev_id As Int64 = INVALID_ID
        Return New event_comb(Function() As Boolean
                                  old_used = _used
                                  old_next_id = _next_id
                                  old_prev_id = _prev_id
                                  _used = FREE_USED
                                  _next_id = INVALID_ID
                                  _prev_id = INVALID_ID
                                  assert(free())
                                  ec = write_structure()
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      Return goto_end()
                                  End If
                                  _used = old_used
                                  _next_id = old_next_id
                                  _prev_id = old_prev_id
                                  Return False
                              End Function)
    End Function

    Public Function mark_free_as_empty() As Boolean
        If free() Then
            _used = 0
            assert(Not free() AndAlso empty())
            Return True
        Else
            Return False
        End If
    End Function

    Friend Sub mark_empty_as_free()
        assert(empty())
        _used = FREE_USED
        assert(free())
    End Sub

    Public Shared Function chain(ByVal h As cluster, ByVal others() As cluster) As event_comb
        Dim ecs() As event_comb = Nothing
        Dim h_ec As event_comb = Nothing
        Dim old_used() As Int64 = Nothing
        Dim old_prev() As Int64 = Nothing
        Dim old_next() As Int64 = Nothing
        Dim h_old_used As Int64 = 0
        Dim h_old_next As Int64 = INVALID_ID
        Return New event_comb(Function() As Boolean
                                  If h Is Nothing OrElse isemptyarray(others) Then
                                      Return False
                                  End If
                                  If h.has_next_id() Then
                                      Return False
                                  End If
                                  Dim n As Int32 = array_size_i(others)
                                  Dim ids As New unordered_set(Of Int64)()
                                  assert(ids.emplace(h.id()).second)
                                  For i As Int32 = 0 To n - 1
                                      If others(i) Is Nothing Then
                                          Return False
                                      End If
                                      If others(i).has_prev_id() Then
                                          Return False
                                      End If
                                      If i < n - 1 AndAlso others(i).has_next_id() Then
                                          Return False
                                      End If
                                      If Not ids.emplace(others(i).id()).second Then
                                          Return False
                                      End If
                                  Next

                                  ReDim ecs(n - 1)
                                  ReDim old_used(n - 1)
                                  ReDim old_prev(n - 1)
                                  ReDim old_next(n - 1)
                                  For i As Int32 = 0 To n - 1
                                      old_used(i) = others(i)._used
                                      old_prev(i) = others(i)._prev_id
                                      old_next(i) = others(i)._next_id
                                      others(i).mark_free_as_empty()
                                      others(i)._prev_id = If(i = 0, h.id(), others(i - 1).id())
                                      If i < n - 1 Then
                                          others(i)._next_id = others(i + 1).id()
                                      End If
                                      ecs(i) = others(i).write_structure()
                                  Next
                                  Return waitfor(ecs) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If Not ecs.end_result() Then
                                      For i As Int32 = 0 To array_size_i(ecs) - 1
                                          If Not ecs(i).end_result() Then
                                              others(i)._used = old_used(i)
                                              others(i)._prev_id = old_prev(i)
                                              others(i)._next_id = old_next(i)
                                          End If
                                      Next
                                      Return False
                                  End If
                                  h_old_used = h._used
                                  h_old_next = h._next_id
                                  h.mark_free_as_empty()
                                  h._next_id = others(0).id()
                                  h_ec = h.write_structure()
                                  Return waitfor(h_ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If h_ec.end_result() Then
                                      Return goto_end()
                                  End If
                                  h._used = h_old_used
                                  h._next_id = h_old_next
                                  Return False
                              End Function)
    End Function

    Public Function append(ByVal buff() As Byte,
                           ByVal offset As UInt32,
                           ByVal count As UInt32) As event_comb
        Dim ec As event_comb = Nothing
        Dim old_used As Int64 = 0
        Return New event_comb(Function() As Boolean
                                  If offset > array_size(buff) OrElse
                                     count > array_size(buff) - offset OrElse
                                     remain_bytes() < count Then
                                      Return False
                                  ElseIf count = 0 Then
                                      Return goto_end()
                                  Else
                                      ec = virtdisk().write(remain_data_disk_offset(),
                                                            count,
                                                            buff,
                                                            offset)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      old_used = _used
                                      mark_free_as_empty()
                                      _used += count
                                      ec = write_structure()
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      Return goto_end()
                                  End If
                                  _used = old_used
                                  Return False
                              End Function)
    End Function

    Public Function append(ByVal buff() As Byte, Optional ByVal offset As UInt32 = 0) As event_comb
        If offset > array_size(buff) Then
            Return event_comb.failed()
        End If
        Return append(buff, offset, array_size(buff) - offset)
    End Function

    Private Function enlarge_virtdisk() As event_comb
        Return virtdisk().fill(end_disk_offset())
    End Function
End Class
