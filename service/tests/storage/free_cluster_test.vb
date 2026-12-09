
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

Public Class free_cluster_test
    Inherits event_comb_case

    Private Shared ReadOnly reopen_round_count As Int32 = 4 * If(isdebugmode(), 1, 4)
    Private Shared ReadOnly round_count As Int64 = 4096 * If(isdebugmode(), 1, 8)

    Private Shared Function rand_id() As Int64
        'the id will not exceed round_count * reopen_round_count \ 5
        Return rnd_int(0, CInt(round_count * reopen_round_count \ 5))
    End Function

    Private Shared Function rand_buff_size() As UInt32
        Return rnd_uint(8, 2048 + 1)
    End Function

    Private Shared Function rand_bytes() As Byte()
        Return next_bytes(rand_buff_size())
    End Function

    Private Shared Function read_case(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim id As Int64 = 0
        Dim p As ref(Of Byte()) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  id = rand_id()
                                  p = New ref(Of Byte())()
                                  ec = fc.read(id, p)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  Dim it As map(Of Int64, Byte()).iterator = d.find(id)
                                  If it = d.end() Then
                                      assertion.is_null(+p)
                                  Else
                                      assertion.equal(memcmp((+it).second, +p), 0)
                                  End If
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Function apply_append(ByVal fc As free_cluster,
                                         ByVal d As map(Of Int64, Byte()),
                                         ByVal id As Int64,
                                         ByVal exp As Boolean) As event_comb
        Dim buff() As Byte = Nothing
        Dim ec As event_comb = Nothing
        Dim result As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  buff = rand_bytes()
                                  result = New ref(Of Boolean)()
                                  ec = fc.append(id, buff, result)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(+result, exp)
                                  If +result Then
                                      If d.find(id) <> d.end() Then
                                          Dim b() As Byte = Nothing
                                          Dim ob() As Byte = Nothing
                                          ob = d(id)
                                          ReDim b(array_size_i(ob) + array_size_i(buff) - 1)
                                          arrays.copy(b, ob)
                                          arrays.copy(b, array_size(ob), buff)
                                          buff = b
                                      End If
                                      d(id) = buff
                                  End If
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Function apply_alloc_append(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim ec As event_comb = Nothing
        Dim id As ref(Of Int64) = Nothing
        Return New event_comb(Function() As Boolean
                                  id = New ref(Of Int64)()
                                  ec = fc.alloc(rand_buff_size(), id)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.is_true(d.find(+id) = d.end())
                                  ec = apply_append(fc, d, +id, True)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Private Shared Function append_case(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim id As Int64 = rand_id()
        If d.find(id) = d.end() Then
            If rnd_bool() Then
                Return apply_alloc_append(fc, d)
            Else
                Return apply_append(fc, d, id, False)
            End If
        Else
            Return apply_append(fc, d, id, True)
        End If
    End Function

    Private Shared Function delete_case(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim id As Int64 = 0
        Dim ec As event_comb = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  If rnd_bool() AndAlso Not d.empty() Then
                                      Dim max As Int32 = 0
                                      Dim it As map(Of Int64, Byte()).iterator = d.begin()
                                      While it <> d.end()
                                          If array_size((+it).second) > max Then
                                              max = array_size_i((+it).second)
                                              id = (+it).first
                                          End If
                                          it += 1
                                      End While
                                  Else
                                      id = rand_id()
                                  End If
                                  r = New ref(Of Boolean)()
                                  ec = fc.delete(id, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(+r, d.erase(id))
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Function seek_case(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim id As Int64 = 0
        Dim ec As event_comb = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  id = rand_id()
                                  r = New ref(Of Boolean)()
                                  ec = fc.seek(id, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(+r, d.find(id) <> d.end())
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Function sizeof_case(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim id As Int64 = 0
        Dim ec As event_comb = Nothing
        Dim r As ref(Of Int64) = Nothing
        Return New event_comb(Function() As Boolean
                                  id = rand_id()
                                  r = New ref(Of Int64)()
                                  ec = fc.sizeof(id, r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  If (+r) = npos Then
                                      assertion.is_true(d.find(id) = d.end())
                                  ElseIf assertion.is_true(d.find(id) <> d.end()) Then
                                      assertion.equal(array_size(d(id)), +r)
                                  End If
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Function rnd_case(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        Dim r As Int32 = rnd_int(0, 5)
        Select Case r
            Case 0
                Return read_case(fc, d)
            Case 1
                Return append_case(fc, d)
            Case 2
                Return delete_case(fc, d)
            Case 3
                Return seek_case(fc, d)
            Case 4
                Return sizeof_case(fc, d)
            Case Else
                assert(False)
                Return Nothing
        End Select
    End Function

    Private Shared Function cases(ByVal fc As free_cluster, ByVal d As map(Of Int64, Byte())) As event_comb
        assert(Not fc Is Nothing)
        Dim ec As event_comb = Nothing
        Dim i As Int64 = 0
        Return New event_comb(Function() As Boolean
                                  assertion.is_true(ec Is Nothing OrElse ec.end_result())
                                  If i < round_count Then
                                      i += 1
                                      ec = rnd_case(fc, d)
                                      Return waitfor(ec)
                                  Else
                                      Return goto_end()
                                  End If
                              End Function)
    End Function

    Public Overrides Function create() As event_comb
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim fc As New ref(Of free_cluster)()
        Dim ec As event_comb = Nothing
        Dim d As New map(Of Int64, Byte())()
        Dim round As Int32 = reopen_round_count
        Return New event_comb(Function() As Boolean
                                  ec = free_cluster.ctor(fc, vd)
                                  round -= 1
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ec.end_result()) AndAlso
                                     assertion.is_not_null(+fc) Then
                                      ec = cases(+fc, d)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return goto_end()
                                  End If
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  Return If(round = 0, goto_end(), goto_begin())
                              End Function)
    End Function
End Class

<test>
Public NotInheritable Class cluster_data_test
    <test>
    Private Shared Sub read_populates_ref_and_append_uses_remaining_length()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim c As New ref(Of cluster)()
        Dim r As New ref(Of Byte())()
        Dim ec As event_comb = Nothing
        assertion.is_true(async_sync(New event_comb(Function() As Boolean
                                                        ec = cluster.ctor(vd, 1, 64, c)
                                                        Return waitfor(ec) AndAlso goto_next()
                                                    End Function,
                                                    Function() As Boolean
                                                        assertion.is_true(ec.end_result())
                                                        assertion.is_not_null(+c)
                                                        ec = (+c).append(New Byte() {10, 20, 30, 40}, CUInt(2))
                                                        Return waitfor(ec) AndAlso goto_next()
                                                    End Function,
                                                    Function() As Boolean
                                                        assertion.is_true(ec.end_result())
                                                        ec = (+c).append(New Byte() {10, 20}, CUInt(3))
                                                        Return waitfor(ec) AndAlso goto_next()
                                                    End Function,
                                                    Function() As Boolean
                                                        assertion.is_false(ec.end_result())
                                                        ec = (+c).read(r)
                                                        Return waitfor(ec) AndAlso goto_next()
                                                    End Function,
                                                    Function() As Boolean
                                                        assertion.is_true(ec.end_result())
                                                        assertion.array_equal(+r, New Byte() {30, 40})
                                                        Return goto_end()
                                                    End Function)))
    End Sub

    <test>
    Private Shared Sub append_empty_buffer_checks_head_cluster()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim fc As New ref(Of free_cluster)()
        Dim id As New ref(Of Int64)()
        Dim r As New ref(Of Boolean)()
        assertion.is_true(async_sync(free_cluster.ctor(fc, vd)))
        assertion.is_not_null(+fc)

        assertion.is_true(async_sync((+fc).append(999, Nothing, r)))
        assertion.is_false(+r)
        assertion.is_true(async_sync((+fc).append(999, New Byte() {}, r)))
        assertion.is_false(+r)

        assertion.is_true(async_sync((+fc).alloc(16, id)))
        assertion.is_true(async_sync((+fc).append(+id, Nothing, r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync((+fc).append(+id, New Byte() {}, r)))
        assertion.is_true(+r)

        assertion.is_true(async_sync((+fc).delete(+id, r)))
        assertion.is_true(+r)
        assertion.is_true(async_sync((+fc).append(+id, New Byte() {}, r)))
        assertion.is_false(+r)
    End Sub

    <test>
    Private Shared Sub chain_links_free_clusters()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim h As New ref(Of cluster)()
        Dim c1 As New ref(Of cluster)()
        assertion.is_true(async_sync(cluster.ctor(vd, 1, 64, h)))
        assertion.is_true(async_sync(cluster.ctor(vd, 2, 64, c1)))
        assertion.is_true(async_sync(cluster.chain(+h, {+c1})))
        assertion.is_true((+h).has_next_id())
        assertion.equal((+h).next_id(), (+c1).id())
        assertion.is_true((+c1).has_prev_id())
        assertion.equal((+c1).prev_id(), (+h).id())
    End Sub

    <test>
    Private Shared Sub chain_rejects_duplicate_cluster_ids()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim h As New ref(Of cluster)()
        Dim c1 As New ref(Of cluster)()
        assertion.is_true(async_sync(cluster.ctor(vd, 1, 64, h)))
        assertion.is_true(async_sync(cluster.ctor(vd, 2, 64, c1)))
        assertion.is_not_null(+h)
        assertion.is_not_null(+c1)

        assertion.is_false(async_sync(cluster.chain(+h, {+h})))
        assertion.is_false((+h).has_next_id())
        assertion.is_false((+h).has_prev_id())

        assertion.is_false(async_sync(cluster.chain(+h, {+c1, +c1})))
        assertion.is_false((+h).has_next_id())
        assertion.is_false((+c1).has_prev_id())
        assertion.is_false((+c1).has_next_id())

        assertion.is_false(async_sync(cluster.chain(+h, {+c1, +h})))
        assertion.is_false((+h).has_next_id())
        assertion.is_false((+h).has_prev_id())
        assertion.is_false((+c1).has_prev_id())
        assertion.is_false((+c1).has_next_id())

        assertion.is_true(async_sync(cluster.chain(+h, {+c1})))
        assertion.is_true((+h).has_next_id())
        assertion.equal((+h).next_id(), (+c1).id())
        assertion.is_true((+c1).has_prev_id())
        assertion.equal((+c1).prev_id(), (+h).id())
    End Sub

    <test>
    Private Shared Sub ctor_rounds_length_using_integer_division_and_allows_direct_append()
        Dim cases()() As UInt64 = {
            New UInt64() {1UL, 464UL},
            New UInt64() {464UL, 464UL},
            New UInt64() {465UL, 976UL},
            New UInt64() {975UL, 976UL},
            New UInt64() {976UL, 976UL},
            New UInt64() {5585UL, 6096UL}
        }
        For i As Int32 = 0 To cases.Length() - 1
            Dim vd As virtdisk = virtdisk.memory_virtdisk()
            Dim c As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, i + 1, cases(i)(0), c)), cases(i)(0))
            If assertion.is_not_null(+c) Then
                assertion.equal((+c).data_length(), cases(i)(1), cases(i)(0))
                assertion.equal((+c).total_length() Mod 512UL, uint64_0, cases(i)(0))
            End If
        Next

        Dim vd_big As virtdisk = virtdisk.memory_virtdisk()
        Dim c_big As New ref(Of cluster)()
        assertion.is_true(async_sync(cluster.ctor(vd_big, 1, 5585UL, c_big)))
        If assertion.is_not_null(+c_big) Then
            Dim payload() As Byte = next_bytes(CUInt(5585))
            assertion.is_true(async_sync((+c_big).append(payload)))
            Dim read_back As New ref(Of Byte())()
            assertion.is_true(async_sync((+c_big).read(read_back)))
            assertion.array_equal(+read_back, payload)
        End If
    End Sub

    <test>
    Private Shared Sub alloc_persists_fresh_and_recycled_empty_clusters_across_reopen()
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim fc As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(fc, vd)))

        Dim id1 As New ref(Of Int64)()
        assertion.is_true(async_sync((+fc).alloc(64UL, id1)))
        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync((+fc).append(+id1, New Byte() {}, ok)))
        assertion.is_true(+ok)

        Dim reopened1 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(reopened1, vd)))
        Dim found As New ref(Of Boolean)()
        assertion.is_true(async_sync((+reopened1).seek(+id1, found)))
        assertion.is_true(+found)
        Dim sz As New ref(Of Int64)()
        assertion.is_true(async_sync((+reopened1).sizeof(+id1, sz)))
        assertion.equal(+sz, 0L)
        Dim data As New ref(Of Byte())()
        assertion.is_true(async_sync((+reopened1).read(+id1, data)))
        assertion.is_true(isemptyarray(+data))

        Dim id2 As New ref(Of Int64)()
        assertion.is_true(async_sync((+reopened1).alloc(64UL, id2)))
        assertion.not_equal(+id2, +id1)

        assertion.is_true(async_sync((+reopened1).delete(+id1, ok)))
        assertion.is_true(+ok)
        Dim id3 As New ref(Of Int64)()
        assertion.is_true(async_sync((+reopened1).alloc(64UL, id3)))
        assertion.equal(+id3, +id1)

        Dim reopened2 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(reopened2, vd)))
        assertion.is_true(async_sync((+reopened2).seek(+id3, found)))
        assertion.is_true(+found)
        assertion.is_true(async_sync((+reopened2).sizeof(+id3, sz)))
        assertion.equal(+sz, 0L)
        assertion.is_true(async_sync((+reopened2).read(+id3, data)))
        assertion.is_true(isemptyarray(+data))

        Dim id4 As New ref(Of Int64)()
        assertion.is_true(async_sync((+reopened2).alloc(64UL, id4)))
        assertion.not_equal(+id4, +id3)
        assertion.not_equal(+id4, +id2)
    End Sub

    <test>
    Private Shared Sub corrupt_header_and_extreme_ctor_sizes_return_false_without_overflow()
        For Each bad_len As UInt64 In {max_uint64, max_uint64 - 16UL}
            Dim vd As virtdisk = virtdisk.memory_virtdisk()
            Dim init As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, 1, 64UL, init)))
            assertion.is_true(async_sync(vd.write(CULng(2 * sizeof_int64), sizeof_uint64, uint64_bytes(bad_len))))

            Dim loaded As New ref(Of cluster)()
            assertion.is_false(async_sync(cluster.ctor(vd, 0UL, loaded)), bad_len)
            assertion.is_null(+loaded, bad_len)

            Dim fc As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(fc, vd)), bad_len)
            assertion.is_not_null(+fc, bad_len)
        Next

        Dim vd2 As virtdisk = virtdisk.memory_virtdisk()
        Dim c As New ref(Of cluster)()
        For Each bad_len As UInt64 In {max_uint64, max_uint64 - 48UL, max_uint64 - 558UL}
            c.clear()
            assertion.is_false(async_sync(cluster.ctor(vd2, 1, 0UL, bad_len, c)), bad_len)
            assertion.is_null(+c, bad_len)
        Next
        c.clear()
        assertion.is_false(async_sync(cluster.ctor(vd2, 1, max_uint64 - 100UL, 64UL, c)))
        assertion.is_null(+c)
    End Sub

    <test>
    Private Shared Sub open_rebuilds_head_and_free_indexes_on_duplicate_cluster_ids()
        ' (a) Head cluster overwritten by a free cluster with the same ID.
        Dim vd_hf As virtdisk = virtdisk.memory_virtdisk()
        Dim c1 As New ref(Of cluster)()
        assertion.is_true(async_sync(cluster.ctor(vd_hf, 1, 64UL, c1)))
        assertion.is_true(async_sync((+c1).append(New Byte() {1, 2, 3})))
        Dim c2 As New ref(Of cluster)()
        assertion.is_true(async_sync(cluster.ctor(vd_hf, 1, 64UL, c2)))
        assertion.is_true((+c2).free())

        Dim fc_hf As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(fc_hf, vd_hf)))
        Dim found As New ref(Of Boolean)()
        Dim data As New ref(Of Byte())()
        assertion.is_true(async_sync((+fc_hf).seek(1, found)))
        assertion.is_false(+found)
        assertion.is_true(async_sync((+fc_hf).read(1, data)))
        assertion.is_null(+data)
        Dim reused_id As New ref(Of Int64)()
        assertion.is_true(async_sync((+fc_hf).alloc(64UL, reused_id)))
        assertion.equal(+reused_id, 1L)

        ' (b) Free cluster overwritten by a head cluster with the same ID.
        Dim vd_fh As virtdisk = virtdisk.memory_virtdisk()
        c1.clear()
        c2.clear()
        assertion.is_true(async_sync(cluster.ctor(vd_fh, 2, 64UL, c1)))
        assertion.is_true((+c1).free())
        assertion.is_true(async_sync(cluster.ctor(vd_fh, 2, 64UL, c2)))
        assertion.is_true(async_sync((+c2).append(New Byte() {4, 5, 6})))

        Dim fc_fh As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(fc_fh, vd_fh)))
        assertion.is_true(async_sync((+fc_fh).seek(2, found)))
        assertion.is_true(+found)
        assertion.is_true(async_sync((+fc_fh).read(2, data)))
        assertion.array_equal(+data, New Byte() {4, 5, 6})
        Dim fresh_id As New ref(Of Int64)()
        assertion.is_true(async_sync((+fc_fh).alloc(64UL, fresh_id)))
        assertion.not_equal(+fresh_id, 2L)

        ' (c) Free cluster overwritten by another free cluster with the same ID.
        Dim vd_ff As virtdisk = virtdisk.memory_virtdisk()
        c1.clear()
        c2.clear()
        assertion.is_true(async_sync(cluster.ctor(vd_ff, 3, 64UL, c1)))
        assertion.is_true(async_sync(cluster.ctor(vd_ff, 3, 64UL, c2)))

        Dim fc_ff As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(fc_ff, vd_ff)))
        Dim alloc1 As New ref(Of Int64)()
        Dim alloc2 As New ref(Of Int64)()
        assertion.is_true(async_sync((+fc_ff).alloc(64UL, alloc1)))
        assertion.is_true(async_sync((+fc_ff).alloc(64UL, alloc2)))
        assertion.equal(+alloc1, 3L)
        assertion.not_equal(+alloc2, +alloc1)

        ' (d) Duplicate-ID image followed by corrupt trailing cluster triggers vd.drop(offset) and rebuild.
        Dim vd_drop As virtdisk = virtdisk.memory_virtdisk()
        Dim d1 As New ref(Of cluster)()
        Dim d2 As New ref(Of cluster)()
        Dim d3 As New ref(Of cluster)()
        Dim d4 As New ref(Of cluster)()
        Dim bad As New ref(Of cluster)()
        assertion.is_true(async_sync(cluster.ctor(vd_drop, 1, 64UL, d1)))
        assertion.is_true(async_sync((+d1).append(New Byte() {9})))
        assertion.is_true(async_sync(cluster.ctor(vd_drop, 1, 64UL, d2)))
        assertion.is_true(async_sync(cluster.ctor(vd_drop, 2, 64UL, d3)))
        assertion.is_true(async_sync(cluster.ctor(vd_drop, 2, 64UL, d4)))
        assertion.is_true(async_sync((+d4).append(New Byte() {7, 8})))
        assertion.is_true(async_sync(cluster.ctor(vd_drop, 4, 64UL, bad)))
        assertion.is_true(async_sync(vd_drop.write((+bad).disk_offset() + CULng(2 * sizeof_int64),
                                                   sizeof_uint64,
                                                   uint64_bytes(max_uint64))))

        Dim fc_drop As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(fc_drop, vd_drop)))
        assertion.is_true(async_sync((+fc_drop).seek(1, found)))
        assertion.is_false(+found)
        assertion.is_true(async_sync((+fc_drop).read(1, data)))
        assertion.is_null(+data)
        assertion.is_true(async_sync((+fc_drop).seek(2, found)))
        assertion.is_true(+found)
        assertion.is_true(async_sync((+fc_drop).read(2, data)))
        assertion.array_equal(+data, New Byte() {7, 8})
        Dim drop_id1 As New ref(Of Int64)()
        Dim drop_id2 As New ref(Of Int64)()
        assertion.is_true(async_sync((+fc_drop).alloc(64UL, drop_id1)))
        assertion.is_true(async_sync((+fc_drop).alloc(64UL, drop_id2)))
        assertion.equal(+drop_id1, 1L)
        assertion.not_equal(+drop_id2, 1L)
        assertion.not_equal(+drop_id2, 2L)
    End Sub

    Private Shared Sub verify_cyclic_cluster_chain(ByVal node_count As Int32, ByVal cycle_target_id As Int64)
        Dim vd As virtdisk = virtdisk.memory_virtdisk()
        Dim nodes(node_count - 1) As cluster
        For i As Int32 = 0 To node_count - 1
            Dim c As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, i + 1, 64UL, c)))
            assertion.is_true(async_sync((+c).append(New Byte() {CByte(i + 1), CByte(i + 10)})))
            nodes(i) = +c
        Next
        Dim tail(node_count - 2) As cluster
        System.Array.Copy(nodes, 1, tail, 0, node_count - 1)
        assertion.is_true(async_sync(cluster.chain(nodes(0), tail)))

        ' Overwrite the last cluster's next_id field (after id, used, length) to form a cycle.
        assertion.is_true(async_sync(vd.write(nodes(node_count - 1).disk_offset() + CULng(2 * sizeof_int64 + sizeof_uint64),
                                              sizeof_int64,
                                              int64_bytes(cycle_target_id))))

        Dim fc As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(fc, vd)))
        Using assertion.timelimited_operation(0, 5000)
            Dim sz As New ref(Of Int64)(-77L)
            assertion.is_false(async_sync((+fc).sizeof(1, sz)))
            assertion.equal(+sz, -77L)

            Dim sentinel_bytes() As Byte = {99}
            Dim data As New ref(Of Byte())(sentinel_bytes)
            assertion.is_false(async_sync((+fc).read(1, data)))
            assertion.reference_equal(+data, sentinel_bytes)

            Dim append_ok As New ref(Of Boolean)(True)
            assertion.is_false(async_sync((+fc).append(1, New Byte() {9, 10}, append_ok)))
            assertion.is_true(+append_ok)

            Dim del_ok As New ref(Of Boolean)()
            assertion.is_true(async_sync((+fc).delete(1, del_ok)))
            assertion.is_true(+del_ok)

            Dim found As New ref(Of Boolean)()
            assertion.is_true(async_sync((+fc).seek(1, found)))
            assertion.is_false(+found)

            Dim reused As New System.Collections.Generic.HashSet(Of Int64)()
            For i As Int32 = 0 To node_count - 1
                Dim alloc_id As New ref(Of Int64)()
                assertion.is_true(async_sync((+fc).alloc(64UL, alloc_id)))
                assertion.more_or_equal(+alloc_id, 1L)
                assertion.less_or_equal(+alloc_id, CLng(node_count))
                assertion.is_true(reused.Add(+alloc_id))
            Next
            assertion.equal(reused.Count(), node_count)

            Dim fresh_id As New ref(Of Int64)()
            assertion.is_true(async_sync((+fc).alloc(64UL, fresh_id)))
            assertion.more(+fresh_id, CLng(node_count))
        End Using
    End Sub

    <test>
    Private Shared Sub cyclic_cluster_chain_terminates_cleanly()
        ' 2-node head cycle: 1 -> 2 -> 1
        verify_cyclic_cluster_chain(2, 1L)
        ' 3-node non-head cycle: 1 -> 2 -> 3 -> 2
        verify_cyclic_cluster_chain(3, 2L)
    End Sub

    <test>
    Private Shared Sub ctor_rejects_null_closed_and_unopenable_virtdisk()
        Dim sentinel_ref As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(sentinel_ref, virtdisk.memory_virtdisk())))
        Dim sentinel As free_cluster = +sentinel_ref
        Dim out_fc As New ref(Of free_cluster)(sentinel)

        assertion.is_false(async_sync(free_cluster.ctor(out_fc, DirectCast(Nothing, virtdisk))))
        assertion.reference_equal(+out_fc, sentinel)

        Dim closed_vd As virtdisk = virtdisk.memory_virtdisk()
        closed_vd.close()
        assertion.is_false(closed_vd.valid())
        assertion.is_false(async_sync(free_cluster.ctor(out_fc, closed_vd)))
        assertion.reference_equal(+out_fc, sentinel)

        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("free_cluster_unopenable_", guid_str()))
        Directory.CreateDirectory(dir)
        Try
            assertion.is_false(async_sync(free_cluster.ctor(out_fc, dir)))
            assertion.reference_equal(+out_fc, sentinel)
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub ctor_cancel_and_timeout_do_not_truncate_and_release_handles()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("free_cluster_cancel_", guid_str()))
        Directory.CreateDirectory(dir)
        Try
            Dim file_path As String = Path.Combine(dir, "clusters.dat")
            Dim seed_fc As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(seed_fc, file_path)))
            Dim ids As New vector(Of Int64)()
            For i As Int32 = 0 To 63
                Dim id As New ref(Of Int64)()
                Dim ok As New ref(Of Boolean)()
                assertion.is_true(async_sync((+seed_fc).alloc(64UI, id)))
                assertion.is_true(async_sync((+seed_fc).append(+id, New Byte() {CByte(i), CByte(255 - i)}, ok)))
                assertion.is_true(+ok)
                ids.emplace_back(+id)
            Next
            seed_fc.get().close()
            Dim orig_len As Int64 = New FileInfo(file_path).Length
            assertion.more(orig_len, 0L)

            Dim sentinel_ref As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(sentinel_ref, virtdisk.memory_virtdisk())))
            Dim sentinel As free_cluster = +sentinel_ref

            ' Pre-cancel before starting must fail cleanly without creating/truncating or touching sentinel.
            Dim pre_fc As New ref(Of free_cluster)(sentinel)
            Dim pre_ec As event_comb = free_cluster.ctor(pre_fc, file_path)
            pre_ec.cancel()
            assert_begin(pre_ec)
            assertion.is_true(sleep_wait_until(Function() pre_ec.end(), 1, 2000))
            assertion.is_false(pre_ec.end_result())
            assertion.reference_equal(+pre_fc, sentinel)
            assertion.equal(New FileInfo(file_path).Length, orig_len)

            ' Concurrent cancel and short timeout during multi-cluster reopen preserve data and release handles.
            For i As Int32 = 0 To 15
                Dim out_fc As New ref(Of free_cluster)(sentinel)
                Dim ec As event_comb = free_cluster.ctor(out_fc, file_path)
                assert_begin(ec)
                If (i And 1) = 0 Then
                    ec.cancel()
                Else
                    ec.cancellation_control.timeout(1)
                End If
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                If ec.end_result() Then
                    assertion.is_not_null(+out_fc)
                    out_fc.get().close()
                Else
                    assertion.reference_equal(+out_fc, sentinel)
                End If
                assertion.equal(New FileInfo(file_path).Length, orig_len)
            Next

            ' Late cancel after successful ctor must not close the handed-off virtdisk.
            Dim reopen As New ref(Of free_cluster)()
            Dim ok_ec As event_comb = free_cluster.ctor(reopen, file_path)
            assertion.is_true(async_sync(ok_ec))
            ok_ec.cancel()
            Try
                For i As UInt32 = 0 To ids.size() - uint32_1
                    Dim data As New ref(Of Byte())()
                    assertion.is_true(async_sync((+reopen).read(ids(i), data)))
                    assertion.array_equal(+data, New Byte() {CByte(i), CByte(255 - CInt(i))})
                Next
            Finally
                reopen.get().close()
            End Try

            ' Caller-owned virtdisk remains valid and untruncated when ctor(r, vd) is cancelled.
            Dim mem_vd As virtdisk = virtdisk.memory_virtdisk()
            Dim mem_fc As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(mem_fc, mem_vd)))
            For i As Int32 = 0 To 31
                Dim id As New ref(Of Int64)()
                assertion.is_true(async_sync((+mem_fc).alloc(64UI, id)))
            Next
            Dim mem_len As UInt64 = mem_vd.size()
            For i As Int32 = 0 To 7
                Dim out_fc As New ref(Of free_cluster)(sentinel)
                Dim ec As event_comb = free_cluster.ctor(out_fc, mem_vd)
                assert_begin(ec)
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                If Not ec.end_result() Then
                    assertion.reference_equal(+out_fc, sentinel)
                End If
                assertion.is_true(mem_vd.valid())
                assertion.equal(mem_vd.size(), mem_len)
            Next
            mem_vd.close()
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub
End Class

<test>
Public NotInheritable Class cluster_rollback_on_write_failure_test
    Private NotInheritable Class failing_offset_stream
        Inherits MemoryStream

        Public fail_offset As Int64 = -1

        Public Overrides Property Position() As Int64
            Get
                Return MyBase.Position
            End Get
            Set(ByVal value As Int64)
                If fail_offset >= 0 AndAlso value = fail_offset Then
                    Throw New IOException("injected offset failure")
                End If
                MyBase.Position = value
            End Set
        End Property
    End Class

    Private Shared Function create_virtdisk(ByVal ms As MemoryStream) As virtdisk
        Return DirectCast(
            GetType(virtdisk).GetConstructor(
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic,
                Nothing,
                New Type() {GetType(MemoryStream)},
                Nothing).Invoke(New Object() {ms}),
            virtdisk)
    End Function

    <test>
    Private Shared Sub append_rolls_back_used_when_write_structure_fails()
        Dim ms As New failing_offset_stream()
        Dim vd As virtdisk = create_virtdisk(ms)
        Try
            Dim c As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, 1, 64UL, c)))
            assertion.is_true((+c).free())

            ms.fail_offset = CLng((+c).disk_offset())
            assertion.is_false(async_sync((+c).append(New Byte() {1, 2, 3})))
            assertion.is_true((+c).free())
            assertion.equal((+c).used_bytes(), uint64_0)

            ms.fail_offset = -1
            Dim reloaded As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, (+c).disk_offset(), reloaded)))
            assertion.is_true((+reloaded).free())

            assertion.is_true(async_sync((+c).append(New Byte() {1, 2, 3})))
            assertion.equal((+c).used_bytes(), 3UL)

            ms.fail_offset = CLng((+c).disk_offset())
            assertion.is_false(async_sync((+c).append(New Byte() {4, 5})))
            assertion.is_false((+c).free())
            assertion.equal((+c).used_bytes(), 3UL)

            ms.fail_offset = -1
            Dim data As New ref(Of Byte())()
            assertion.is_true(async_sync((+c).read(data)))
            assertion.array_equal(+data, New Byte() {1, 2, 3})
        Finally
            vd.close()
        End Try
    End Sub

    <test>
    Private Shared Sub delete_rolls_back_status_and_links_when_write_structure_fails()
        Dim ms As New failing_offset_stream()
        Dim vd As virtdisk = create_virtdisk(ms)
        Try
            Dim h As New ref(Of cluster)()
            Dim c1 As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, 1, 64UL, h)))
            assertion.is_true(async_sync(cluster.ctor(vd, 2, 64UL, c1)))
            assertion.is_true(async_sync((+h).append(New Byte() {10, 20})))
            assertion.is_true(async_sync((+c1).append(New Byte() {30, 40, 50})))
            assertion.is_true(async_sync(cluster.chain(+h, New cluster() {+c1})))

            ms.fail_offset = CLng((+c1).disk_offset())
            assertion.is_false(async_sync((+c1).delete()))
            assertion.is_false((+c1).free())
            assertion.equal((+c1).used_bytes(), 3UL)
            assertion.equal((+c1).prev_id(), (+h).id())
            assertion.is_false((+c1).has_next_id())

            ms.fail_offset = CLng((+h).disk_offset())
            assertion.is_false(async_sync((+h).delete()))
            assertion.is_false((+h).free())
            assertion.equal((+h).used_bytes(), 2UL)
            assertion.is_false((+h).has_prev_id())
            assertion.equal((+h).next_id(), (+c1).id())

            ms.fail_offset = -1
            Dim rh As New ref(Of cluster)()
            Dim rc1 As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, (+h).disk_offset(), rh)))
            assertion.is_true(async_sync(cluster.ctor(vd, (+c1).disk_offset(), rc1)))
            assertion.equal((+rh).next_id(), (+c1).id())
            assertion.equal((+rc1).prev_id(), (+h).id())
        Finally
            vd.close()
        End Try
    End Sub

    <test>
    Private Shared Sub chain_writes_others_first_and_rolls_back_failed_headers()
        ' (a) Failure on a tail cluster leaves head untouched and rolls back failed tail.
        Dim ms1 As New failing_offset_stream()
        Dim vd1 As virtdisk = create_virtdisk(ms1)
        Try
            Dim h As New ref(Of cluster)()
            Dim c1 As New ref(Of cluster)()
            Dim c2 As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd1, 1, 64UL, h)))
            assertion.is_true(async_sync(cluster.ctor(vd1, 2, 64UL, c1)))
            assertion.is_true(async_sync(cluster.ctor(vd1, 3, 64UL, c2)))

            ms1.fail_offset = CLng((+c2).disk_offset())
            assertion.is_false(async_sync(cluster.chain(+h, New cluster() {+c1, +c2})))
            assertion.is_true((+h).free())
            assertion.is_false((+h).has_next_id())
            assertion.is_false((+c1).free())
            assertion.equal((+c1).prev_id(), (+h).id())
            assertion.equal((+c1).next_id(), (+c2).id())
            assertion.is_true((+c2).free())
            assertion.is_false((+c2).has_prev_id())
            assertion.is_false((+c2).has_next_id())
        Finally
            vd1.close()
        End Try

        ' (b) Failure on head write after others succeed rolls back head.
        Dim ms2 As New failing_offset_stream()
        Dim vd2 As virtdisk = create_virtdisk(ms2)
        Try
            Dim h As New ref(Of cluster)()
            Dim c1 As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd2, 1, 64UL, h)))
            assertion.is_true(async_sync(cluster.ctor(vd2, 2, 64UL, c1)))
            assertion.is_true(async_sync((+h).append(New Byte() {7, 8})))

            ms2.fail_offset = CLng((+h).disk_offset())
            assertion.is_false(async_sync(cluster.chain(+h, New cluster() {+c1})))
            assertion.is_false((+h).has_next_id())
            assertion.equal((+h).used_bytes(), 2UL)

            ms2.fail_offset = -1
            Dim rh As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd2, (+h).disk_offset(), rh)))
            assertion.is_false((+rh).has_next_id())
            assertion.equal((+rh).used_bytes(), 2UL)
        Finally
            vd2.close()
        End Try

        ' (c) free_cluster.append chain failure on head reclaims new cluster without dangling pointers or cycles.
        Dim ms3 As New failing_offset_stream()
        Dim vd3 As virtdisk = create_virtdisk(ms3)
        Try
            Dim fc As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(fc, vd3)))
            Dim id1 As New ref(Of Int64)()
            assertion.is_true(async_sync((+fc).alloc(64UL, id1)))
            Dim h_info As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd3, 0UL, h_info)))
            Dim initial(CInt((+h_info).data_length()) - 1) As Byte
            For i As Int32 = 0 To initial.Length - 1
                initial(i) = CByte(i And &HFF)
            Next
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync((+fc).append(+id1, initial, ok)))
            assertion.is_true(+ok)

            ms3.fail_offset = 0
            assertion.is_false(async_sync((+fc).append(+id1, New Byte() {99, 100, 101}, ok)))

            ms3.fail_offset = -1
            Dim read1 As New ref(Of Byte())()
            assertion.is_true(async_sync((+fc).read(+id1, read1)))
            assertion.array_equal(+read1, initial)

            Dim id2 As New ref(Of Int64)()
            assertion.is_true(async_sync((+fc).alloc(64UL, id2)))
            assertion.not_equal(+id2, +id1)
            assertion.is_true(async_sync((+fc).append(+id2, New Byte() {5, 6, 7}, ok)))
            assertion.is_true(+ok)
            Dim read2 As New ref(Of Byte())()
            assertion.is_true(async_sync((+fc).read(+id2, read2)))
            assertion.array_equal(+read2, New Byte() {5, 6, 7})
            assertion.is_true(async_sync((+fc).read(+id1, read1)))
            assertion.array_equal(+read1, initial)

            Dim reopened As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(reopened, vd3)))
            assertion.is_true(async_sync((+reopened).read(+id1, read1)))
            assertion.array_equal(+read1, initial)
            assertion.is_true(async_sync((+reopened).read(+id2, read2)))
            assertion.array_equal(+read2, New Byte() {5, 6, 7})
        Finally
            vd3.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class cluster_free_cluster_read_cancel_test
    Private NotInheritable Class counting_stream
        Inherits MemoryStream

        Public position_sets As Int32

        Public Overrides Property Position() As Int64
            Get
                Return MyBase.Position
            End Get
            Set(ByVal value As Int64)
                System.Threading.Interlocked.Increment(position_sets)
                MyBase.Position = value
            End Set
        End Property
    End Class

    Private Shared Function create_virtdisk(ByVal ms As MemoryStream) As virtdisk
        Return DirectCast(
            GetType(virtdisk).GetConstructor(
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic,
                Nothing,
                New Type() {GetType(MemoryStream)},
                Nothing).Invoke(New Object() {ms}),
            virtdisk)
    End Function

    Private Shared Function hold_lock(ByVal vd As virtdisk,
                                      ByRef release_hold As osi.root.event.signal_event) As event_comb
        Dim l As ref(Of event_comb_lock) =
            DirectCast(GetType(virtdisk).GetField(
                           "l",
                           System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).GetValue(vd),
                       ref(Of event_comb_lock))
        Dim entered As New osi.root.event.signal_event()
        Dim rel As New osi.root.event.signal_event()
        release_hold = rel
        Dim hold_ec As event_comb = l.locked(Function() As event_comb
                                                 entered.mark()
                                                 Return New event_comb(Function() As Boolean
                                                                           Return waitfor(rel) AndAlso goto_end()
                                                                       End Function)
                                             End Function)
        assert_begin(hold_ec)
        assertion.is_true(entered.wait(5000))
        Return hold_ec
    End Function

    Private Shared Sub cancel_while_locked(ByVal vd As virtdisk,
                                           ByVal ms As counting_stream,
                                           ByVal use_timeout As Boolean,
                                           ByVal invoke As Func(Of event_comb),
                                           ByVal assert_untouched As Action)
        Dim rel As osi.root.event.signal_event = Nothing
        Dim hold_ec As event_comb = hold_lock(vd, rel)
        Dim before_pos As Int32 = 0
        Try
            before_pos = osi.root.lock.atomic.read(ms.position_sets)
            Dim ec As event_comb = invoke()
            assert_begin(ec)
            assertion.is_true(sleep_wait_until(Function() ec.pending(), 1, 5000))
            If use_timeout Then
                ec.cancellation_control.timeout(30)
            Else
                ec.cancel()
            End If
            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
            assertion.is_false(ec.end_result())
        Finally
            rel.mark()
            assertion.is_true(sleep_wait_until(Function() hold_ec.end(), 1, 5000))
        End Try
        sleep(20)
        assertion.equal(osi.root.lock.atomic.read(ms.position_sets), before_pos)
        assert_untouched()
    End Sub

    <test>
    Private Shared Sub cluster_and_free_cluster_reads_forward_cancel_and_timeout()
        Dim ms As New counting_stream()
        Dim vd As virtdisk = create_virtdisk(ms)
        Try
            Dim fc As New ref(Of free_cluster)()
            assertion.is_true(async_sync(free_cluster.ctor(fc, vd)))
            Dim id As New ref(Of Int64)()
            assertion.is_true(async_sync((+fc).alloc(64UL, id)))
            Dim h As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, 0UL, h)))
            Dim payload(CInt((+h).data_length()) + 31) As Byte
            For i As Int32 = 0 To payload.Length - 1
                payload(i) = CByte((i * 7 + 3) And &HFF)
            Next
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync((+fc).append(+id, payload, ok)))
            assertion.is_true(+ok)
            h.clear()
            assertion.is_true(async_sync(cluster.ctor(vd, 0UL, h)))
            assertion.is_true((+h).has_next_id())

            Dim sentinel_bytes() As Byte = {&H5A, &HA5}
            Dim sentinel_cluster As cluster = +h
            For Each use_timeout As Boolean In {False, True}
                Dim buff(CInt((+h).used_bytes()) - 1) As Byte
                For i As Int32 = 0 To buff.Length - 1
                    buff(i) = &H5A
                Next
                cancel_while_locked(vd, ms, use_timeout,
                                    Function() (+h).read(buff, 0UI),
                                    Sub()
                                        assertion.equal(buff(0), CByte(&H5A))
                                        assertion.equal(buff(buff.Length - 1), CByte(&H5A))
                                    End Sub)

                Dim cr As New ref(Of Byte())(sentinel_bytes)
                cancel_while_locked(vd, ms, use_timeout,
                                    Function() (+h).read(cr),
                                    Sub() assertion.reference_equal(+cr, sentinel_bytes))

                Dim loaded As New ref(Of cluster)(sentinel_cluster)
                cancel_while_locked(vd, ms, use_timeout,
                                    Function() cluster.ctor(vd, 0UL, loaded),
                                    Sub() assertion.reference_equal(+loaded, sentinel_cluster))

                Dim fcr As New ref(Of Byte())(sentinel_bytes)
                cancel_while_locked(vd, ms, use_timeout,
                                    Function() (+fc).read(+id, fcr),
                                    Sub() assertion.reference_equal(+fcr, sentinel_bytes))
            Next

            Dim final_data As New ref(Of Byte())()
            assertion.is_true(async_sync((+fc).read(+id, final_data)))
            assertion.array_equal(+final_data, payload)
            Dim final_h As New ref(Of cluster)()
            assertion.is_true(async_sync(cluster.ctor(vd, 0UL, final_h)))
            assertion.equal((+final_h).id(), (+h).id())
            Dim final_h_data As New ref(Of Byte())()
            assertion.is_true(async_sync((+final_h).read(final_h_data)))
            assertion.equal(array_size(+final_h_data), CUInt((+final_h).used_bytes()))
        Finally
            vd.close()
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
