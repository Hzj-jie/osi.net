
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
        Return New event_comb(Function() As Boolean
                                  _used = FREE_USED
                                  _next_id = INVALID_ID
                                  _prev_id = INVALID_ID
                                  assert(free())
                                  ec = write_structure()
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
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
        Return New event_comb(Function() As Boolean
                                  If h Is Nothing OrElse isemptyarray(others) Then
                                      Return False
                                  End If
                                  If h.has_next_id() Then
                                      Return False
                                  End If
                                  Dim ids As New unordered_set(Of Int64)()
                                  assert(ids.emplace(h.id()).second)
                                  For i As Int32 = 0 To array_size_i(others) - 1
                                      If others(i) Is Nothing Then
                                          Return False
                                      End If
                                      If others(i).has_prev_id() Then
                                          Return False
                                      End If
                                      If i < array_size_i(others) - 1 AndAlso others(i).has_next_id() Then
                                          Return False
                                      End If
                                      If Not ids.emplace(others(i).id()).second Then
                                          Return False
                                      End If
                                  Next

                                  ReDim ecs(array_size_i(others))
                                  h.mark_free_as_empty()
                                  For i As Int32 = 0 To array_size_i(others) - 1
                                      Dim l As cluster = If(i = 0, h, others(i - 1))
                                      others(i).mark_free_as_empty()
                                      others(i)._prev_id = l.id()
                                      l._next_id = others(i).id()
                                      ecs(i) = l.write_structure()
                                  Next
                                  ecs(array_size_i(others)) = others(array_size_i(others) - 1).write_structure()
                                  Return waitfor(ecs) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ecs.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function append(ByVal buff() As Byte,
                           ByVal offset As UInt32,
                           ByVal count As UInt32) As event_comb
        Dim ec As event_comb = Nothing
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
                                  Return ec.end_result() AndAlso
                                         goto_end()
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
