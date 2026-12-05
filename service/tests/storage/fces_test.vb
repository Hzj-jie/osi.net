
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
Imports store_t = osi.root.formation.unordered_map(Of osi.root.connector.array_ref(Of Byte),
                                                      osi.root.formation.pair(Of System.Int64, System.Int64))

Public Class fces_test
    Inherits istrkeyvt_case

    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub

    Protected Overrides Function create_istrkeyvt(ByVal r As ref(Of istrkeyvt)) As event_comb
        Return fces.ctor(r, virtdisk.memory_virtdisk(), virtdisk.memory_virtdisk())
    End Function
End Class

Public NotInheritable Class fces_perf_test
    Inherits fces_test

    Public Sub New()
        MyBase.New(New default_istrkeyvt_perf_case())
    End Sub
End Class

<test>
Public NotInheritable Class fces_key_isolation_test
    <test>
    Private Shared Sub write_and_list_do_not_alias_key_buffers()
        Dim f As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f, virtdisk.memory_virtdisk(), virtdisk.memory_virtdisk())))
        assertion.is_not_null(+f)

        Dim key() As Byte = {1, 2, 3, 4}
        Dim value() As Byte = {10, 20, 30}
        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync((+f).write_new(key, value, ok)))
        assertion.is_true(+ok)

        key(0) = 99
        Dim it As New ref(Of store_t.iterator)()
        Dim exists As New ref(Of Boolean)()
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2, 3, 4}, it, exists)))
        assertion.is_true(+exists)
        Dim missing_it As New ref(Of store_t.iterator)()
        assertion.is_true(async_sync((+f).seek(key, missing_it, exists)))
        assertion.is_false(+exists)

        Dim read_val As New ref(Of Byte())()
        assertion.is_true(async_sync((+f).read_existing(+it, read_val)))
        assertion.array_equal(+read_val, value)

        Dim keys As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync((+f).list(keys)))
        assertion.is_not_null(+keys)
        assertion.equal((+keys).size(), uint32_1)
        assertion.array_equal((+keys)(0), New Byte() {1, 2, 3, 4})

        Dim listed() As Byte = (+keys)(0)
        listed(1) = 88
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2, 3, 4}, it, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync((+f).read_existing(+it, read_val)))
        assertion.array_equal(+read_val, value)

        Dim keys2 As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync((+f).list(keys2)))
        assertion.is_not_null(+keys2)
        assertion.equal((+keys2).size(), uint32_1)
        assertion.array_equal((+keys2)(0), New Byte() {1, 2, 3, 4})
    End Sub

    <test>
    Private Shared Sub write_new_does_not_leak_head_clusters_on_empty_key_or_failure()
        ' 1. Empty key rejected before allocating head clusters; subsequent valid write succeeds.
        Dim index_fc1 As New ref(Of free_cluster)()
        Dim content_fc1 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(index_fc1, virtdisk.memory_virtdisk())))
        assertion.is_true(async_sync(free_cluster.ctor(content_fc1, virtdisk.memory_virtdisk())))
        Dim f1 As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f1, +index_fc1, +content_fc1)))
        Dim ok As New ref(Of Boolean)()
        assertion.is_false(async_sync((+f1).write_new(Nothing, New Byte() {1, 2}, ok)))
        assertion.is_false(async_sync((+f1).write_new(New Byte() {}, New Byte() {1, 2}, ok)))
        assertion.equal((+index_fc1).head_clusters().size(), uint32_0)
        assertion.equal((+content_fc1).head_clusters().size(), uint32_0)
        assertion.is_true(async_sync((+f1).write_new(New Byte() {7}, New Byte() {8, 9}, ok)))
        assertion.is_true(+ok)
        assertion.equal((+index_fc1).head_clusters().size(), uint32_1)
        assertion.equal((+content_fc1).head_clusters().size(), uint32_1)
        assertion.is_true(async_sync((+f1).stop()))

        ' 2. Partial alloc failure (index.alloc succeeds, content.alloc fails) cleans up index cluster.
        Dim index_vd2 As virtdisk = virtdisk.memory_virtdisk()
        Dim content_vd2 As virtdisk = virtdisk.memory_virtdisk()
        Dim index_fc2 As New ref(Of free_cluster)()
        Dim content_fc2 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(index_fc2, index_vd2)))
        assertion.is_true(async_sync(free_cluster.ctor(content_fc2, content_vd2)))
        Dim f2 As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f2, +index_fc2, +content_fc2)))
        content_vd2.close()
        assertion.is_false(async_sync((+f2).write_new(New Byte() {1, 2}, New Byte() {3, 4}, ok)))
        assertion.equal((+index_fc2).head_clusters().size(), uint32_0)
        assertion.equal((+content_fc2).head_clusters().size(), uint32_0)

        Dim content_fc2_ok As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(content_fc2_ok, virtdisk.memory_virtdisk())))
        Dim f2_ok As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f2_ok, +index_fc2, +content_fc2_ok)))
        ok.clear()
        assertion.is_true(async_sync((+f2_ok).write_new(New Byte() {1, 2}, New Byte() {3, 4}, ok)))
        assertion.is_true(+ok)
        assertion.equal((+index_fc2).head_clusters().size(), uint32_1)
        assertion.equal((+content_fc2_ok).head_clusters().size(), uint32_1)
        assertion.is_true(async_sync((+f2_ok).stop()))

        ' 3. Symmetric partial alloc failure (index.alloc fails, content.alloc succeeds) cleans up content cluster.
        Dim index_vd3 As virtdisk = virtdisk.memory_virtdisk()
        Dim content_vd3 As virtdisk = virtdisk.memory_virtdisk()
        Dim index_fc3 As New ref(Of free_cluster)()
        Dim content_fc3 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(index_fc3, index_vd3)))
        assertion.is_true(async_sync(free_cluster.ctor(content_fc3, content_vd3)))
        Dim f3 As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f3, +index_fc3, +content_fc3)))
        index_vd3.close()
        assertion.is_false(async_sync((+f3).write_new(New Byte() {1, 2}, New Byte() {3, 4}, ok)))
        assertion.equal((+index_fc3).head_clusters().size(), uint32_0)
        assertion.equal((+content_fc3).head_clusters().size(), uint32_0)
        assertion.is_true(async_sync((+f3).stop()))

        ' 4. Append failure (both allocs succeed via pre-seeded content free cluster, then content.append fails)
        '    cleans up both index and content head clusters.
        Dim index_vd4 As virtdisk = virtdisk.memory_virtdisk()
        Dim content_vd4 As virtdisk = virtdisk.memory_virtdisk()
        Dim index_fc4 As New ref(Of free_cluster)()
        Dim content_fc4 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(index_fc4, index_vd4)))
        assertion.is_true(async_sync(free_cluster.ctor(content_fc4, content_vd4)))
        Dim seed_id As New ref(Of Int64)()
        Dim del_ok As New ref(Of Boolean)()
        assertion.is_true(async_sync((+content_fc4).alloc(16, seed_id)))
        assertion.is_true(async_sync((+content_fc4).delete(+seed_id, del_ok)))
        assertion.is_true(+del_ok)
        Dim f4 As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f4, +index_fc4, +content_fc4)))
        content_vd4.close()
        assertion.is_false(async_sync((+f4).write_new(New Byte() {5, 6}, New Byte() {7, 8}, ok)))
        assertion.equal((+index_fc4).head_clusters().size(), uint32_0)
        assertion.equal((+content_fc4).head_clusters().size(), uint32_0)

        Dim content_fc4_ok As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(content_fc4_ok, virtdisk.memory_virtdisk())))
        Dim f4_ok As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f4_ok, +index_fc4, +content_fc4_ok)))
        ok.clear()
        assertion.is_true(async_sync((+f4_ok).write_new(New Byte() {5, 6}, New Byte() {7, 8}, ok)))
        assertion.is_true(+ok)
        assertion.equal((+index_fc4).head_clusters().size(), uint32_1)
        assertion.equal((+content_fc4_ok).head_clusters().size(), uint32_1)
        assertion.is_true(async_sync((+f4_ok).stop()))
    End Sub

    <test>
    Private Shared Sub delete_existing_erases_key_when_content_delete_returns_false_or_fails()
        Dim index_fc As New ref(Of free_cluster)()
        Dim content_fc As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(index_fc, virtdisk.memory_virtdisk())))
        assertion.is_true(async_sync(free_cluster.ctor(content_fc, virtdisk.memory_virtdisk())))
        Dim f As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f, +index_fc, +content_fc)))

        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync((+f).write_new(New Byte() {1, 2}, New Byte() {10, 20}, ok)))
        assertion.is_true(+ok)

        Dim it As New ref(Of store_t.iterator)()
        Dim exists As New ref(Of Boolean)()
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2}, it, exists)))
        assertion.is_true(+exists)
        Dim iid As Int64 = (+(+it)).second.first
        Dim cid As Int64 = (+(+it)).second.second

        Dim del_ok As New ref(Of Boolean)()
        assertion.is_true(async_sync((+content_fc).delete(cid, del_ok)))
        assertion.is_true(+del_ok)

        assertion.is_true(async_sync((+f).delete_existing(+it, del_ok)))
        assertion.is_false(+del_ok)

        Dim it_after As New ref(Of store_t.iterator)()
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2}, it_after, exists)))
        assertion.is_false(+exists)

        assertion.is_true(async_sync((+f).write_new(New Byte() {3, 4}, New Byte() {30, 40}, ok)))
        assertion.is_true(+ok)
        Dim it_new As New ref(Of store_t.iterator)()
        assertion.is_true(async_sync((+f).seek(New Byte() {3, 4}, it_new, exists)))
        assertion.is_true(+exists)
        assertion.equal((+(+it_new)).second.first, iid)
        Dim read_val As New ref(Of Byte())()
        assertion.is_true(async_sync((+f).read_existing(+it_new, read_val)))
        assertion.array_equal(+read_val, New Byte() {30, 40})
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2}, it_after, exists)))
        assertion.is_false(+exists)
        Dim keys As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync((+f).list(keys)))
        assertion.equal((+keys).size(), uint32_1)
        assertion.array_equal((+keys)(0), New Byte() {3, 4})
        assertion.is_true(async_sync((+f).stop()))

        Dim index_vd2 As virtdisk = virtdisk.memory_virtdisk()
        Dim content_vd2 As virtdisk = virtdisk.memory_virtdisk()
        Dim index_fc2 As New ref(Of free_cluster)()
        Dim content_fc2 As New ref(Of free_cluster)()
        assertion.is_true(async_sync(free_cluster.ctor(index_fc2, index_vd2)))
        assertion.is_true(async_sync(free_cluster.ctor(content_fc2, content_vd2)))
        Dim f2 As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f2, +index_fc2, +content_fc2)))
        assertion.is_true(async_sync((+f2).write_new(New Byte() {5, 6}, New Byte() {50, 60}, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync((+f2).seek(New Byte() {5, 6}, it, exists)))
        assertion.is_true(+exists)
        content_vd2.close()
        assertion.is_false(async_sync((+f2).delete_existing(+it, del_ok)))
        assertion.is_true(async_sync((+f2).seek(New Byte() {5, 6}, it_after, exists)))
        assertion.is_false(+exists)
        assertion.is_true(async_sync((+f2).stop()))
    End Sub

    <test>
    Private Shared Sub ctor_partial_failure_closes_internal_files_and_keeps_caller_virtdisk()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("fces_ctor_partial_", guid_str()))
        Directory.CreateDirectory(dir)
        Try
            Dim idx_file As String = Path.Combine(dir, "index.dat")
            Dim cnt_file As String = Path.Combine(dir, "content.dat")
            Dim other_file As String = Path.Combine(dir, "other.dat")

            Dim f As New ref(Of fces)()
            assertion.is_false(async_sync(fces.ctor(f, idx_file, dir)))
            assertion.is_null(+f)
            assertion.is_true(async_sync(fces.ctor(f, idx_file, other_file)))
            If assertion.is_not_null(+f) Then
                assertion.is_true(async_sync((+f).stop()))
            End If

            f.clear()
            assertion.is_false(async_sync(fces.ctor(f, dir, cnt_file)))
            assertion.is_null(+f)
            assertion.is_true(async_sync(fces.ctor(f, other_file, cnt_file)))
            If assertion.is_not_null(+f) Then
                assertion.is_true(async_sync((+f).stop()))
            End If

            Dim valid_vd1 As virtdisk = virtdisk.memory_virtdisk()
            Dim closed_vd1 As virtdisk = virtdisk.memory_virtdisk()
            closed_vd1.close()
            f.clear()
            assertion.is_false(async_sync(fces.ctor(f, valid_vd1, closed_vd1)))
            assertion.is_null(+f)
            assertion.is_true(valid_vd1.valid())

            Dim valid_vd2 As virtdisk = virtdisk.memory_virtdisk()
            Dim closed_vd2 As virtdisk = virtdisk.memory_virtdisk()
            closed_vd2.close()
            assertion.is_false(async_sync(fces.ctor(f, closed_vd2, valid_vd2)))
            assertion.is_null(+f)
            assertion.is_true(valid_vd2.valid())
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub existing_key_ops_stage_output_refs_on_failure_and_cancel()
        Dim index_vd As virtdisk = virtdisk.memory_virtdisk()
        Dim content_vd As virtdisk = virtdisk.memory_virtdisk()
        Dim f As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f, index_vd, content_vd)))
        Try
            Dim ok As New ref(Of Boolean)(False)
            assertion.is_true(async_sync((+f).write_new(New Byte() {1, 2}, New Byte() {10, 20}, ok)))
            assertion.is_true(+ok)

            Dim valid_it As New ref(Of store_t.iterator)()
            Dim invalid_it As New ref(Of store_t.iterator)()
            Dim exists As New ref(Of Boolean)()
            assertion.is_true(async_sync((+f).seek(New Byte() {1, 2}, valid_it, exists)))
            assertion.is_true(+exists)
            assertion.is_true(async_sync((+f).seek(New Byte() {9, 9}, invalid_it, exists)))
            assertion.is_false(+exists)

            Dim sentinel_bytes() As Byte = {77}
            Dim val_ref As New ref(Of Byte())(sentinel_bytes)
            Dim size_ref As New ref(Of Int64)(-99L)
            ok.set(True)
            assertion.is_false(async_sync((+f).append_existing(+invalid_it, New Byte() {30}, ok)))
            assertion.is_true(+ok)
            assertion.is_false(async_sync((+f).read_existing(+invalid_it, val_ref)))
            assertion.reference_equal(+val_ref, sentinel_bytes)
            assertion.is_false(async_sync((+f).sizeof_existing(+invalid_it, size_ref)))
            assertion.equal(+size_ref, -99L)

            ok.set(False)
            assertion.is_true(async_sync((+f).append_existing(+valid_it, New Byte() {30}, ok)))
            assertion.is_true(+ok)
            assertion.is_true(async_sync((+f).append_existing(+valid_it, New Byte() {40}, Nothing)))
            assertion.is_true(async_sync((+f).read_existing(+valid_it, val_ref)))
            assertion.array_equal(+val_ref, New Byte() {10, 20, 30, 40})
            assertion.is_true(async_sync((+f).read_existing(+valid_it, Nothing)))
            assertion.is_true(async_sync((+f).sizeof_existing(+valid_it, size_ref)))
            assertion.equal(+size_ref, 4L)
            assertion.is_true(async_sync((+f).sizeof_existing(+valid_it, Nothing)))

            Dim cancelled_appends As New vector(Of ref(Of Boolean))()
            Dim cancelled_reads As New vector(Of ref(Of Byte()))()
            Dim cancelled_sizes As New vector(Of ref(Of Int64))()
            For i As Int32 = 0 To 15
                Dim ar As New ref(Of Boolean)(False)
                Dim aec As event_comb = (+f).append_existing(+valid_it, New Byte() {CByte(i)}, ar)
                assert_begin(aec)
                aec.cancel()
                assertion.is_true(sleep_wait_until(Function() aec.end(), 1, 5000))
                If Not aec.end_result() Then
                    assertion.is_false(+ar)
                    cancelled_appends.emplace_back(ar)
                End If

                Dim rr As New ref(Of Byte())(sentinel_bytes)
                Dim rec As event_comb = (+f).read_existing(+valid_it, rr)
                assert_begin(rec)
                rec.cancel()
                assertion.is_true(sleep_wait_until(Function() rec.end(), 1, 5000))
                If Not rec.end_result() Then
                    assertion.reference_equal(+rr, sentinel_bytes)
                    cancelled_reads.emplace_back(rr)
                End If

                Dim sr As New ref(Of Int64)(-99L)
                Dim sec As event_comb = (+f).sizeof_existing(+valid_it, sr)
                assert_begin(sec)
                sec.cancel()
                assertion.is_true(sleep_wait_until(Function() sec.end(), 1, 5000))
                If Not sec.end_result() Then
                    assertion.equal(+sr, -99L)
                    cancelled_sizes.emplace_back(sr)
                End If
            Next
            sleep(50)
            For i As Int32 = 0 To CInt(cancelled_appends.size()) - 1
                assertion.is_false(+(cancelled_appends(CUInt(i))))
            Next
            For i As Int32 = 0 To CInt(cancelled_reads.size()) - 1
                assertion.reference_equal(+(cancelled_reads(CUInt(i))), sentinel_bytes)
            Next
            For i As Int32 = 0 To CInt(cancelled_sizes.size()) - 1
                assertion.equal(+(cancelled_sizes(CUInt(i))), -99L)
            Next

            content_vd.close()
            ok.set(True)
            val_ref.set(sentinel_bytes)
            size_ref.set(-99L)
            assertion.is_false(async_sync((+f).append_existing(+valid_it, New Byte() {50}, ok)))
            assertion.is_true(+ok)
            assertion.is_false(async_sync((+f).read_existing(+valid_it, val_ref)))
            assertion.reference_equal(+val_ref, sentinel_bytes)
            assertion.is_true(async_sync((+f).sizeof_existing(+valid_it, size_ref)))
            assertion.more_or_equal(+size_ref, 4L)
        Finally
            assertion.is_true(async_sync((+f).stop()))
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class storage_null_ref_sync_async_test
    Private Shared Sub verify_kv2_null_refs(Of SR)(ByVal kv2 As ikeyvalue2(Of SR), ByVal k() As Byte)
        Try
            assertion.is_true(async_sync(kv2.write_new(k, New Byte() {1, 2}, Nothing)))
            Dim sr_ref As New ref(Of SR)()
            Dim found As New ref(Of Boolean)()
            assertion.is_true(async_sync(kv2.seek(k, sr_ref, found)))
            assertion.is_true(+found)
            assertion.is_true(async_sync(kv2.seek(k, Nothing, Nothing)))
            assertion.is_true(async_sync(kv2.read_existing(+sr_ref, Nothing)))
            assertion.is_true(async_sync(kv2.append_existing(+sr_ref, New Byte() {3}, Nothing)))
            assertion.is_true(async_sync(kv2.sizeof_existing(+sr_ref, Nothing)))
            assertion.is_true(async_sync(kv2.capacity(Nothing)))
            assertion.is_true(async_sync(kv2.empty(Nothing)))
            assertion.is_true(async_sync(kv2.full(Nothing)))
            assertion.is_true(async_sync(kv2.keycount(Nothing)))
            assertion.is_true(async_sync(kv2.valuesize(Nothing)))
            assertion.is_true(async_sync(kv2.list(Nothing)))
            assertion.is_true(async_sync(kv2.delete_existing(+sr_ref, Nothing)))
        Finally
            assertion.is_true(async_sync(kv2.stop()))
        End Try
    End Sub

    <test>
    Private Shared Sub fces_and_sync_keyvalue_adapters_accept_null_output_refs()
        Dim f As New ref(Of fces)()
        assertion.is_true(async_sync(fces.memory_fces(f)))
        Try
            assertion.is_true(async_sync((+f).capacity(Nothing)))
            assertion.is_true(async_sync((+f).empty(Nothing)))
            assertion.is_true(async_sync((+f).full(Nothing)))
            assertion.is_true(async_sync((+f).keycount(Nothing)))
            assertion.is_true(async_sync((+f).list(Nothing)))
        Finally
            assertion.is_true(async_sync((+f).stop()))
        End Try

        Dim k() As Byte = str_bytes("k")
        verify_kv2_null_refs(adapter.isynckeyvalue2_ikeyvalue2(New memory2()), k)

        Dim kv As ikeyvalue = DirectCast(
            Activator.CreateInstance(GetType(ikeyvalue).Assembly.GetType("osi.service.storage.isynckeyvalue_ikeyvalue", True),
                                     New Object() {DirectCast(New memory(), isynckeyvalue)}),
            ikeyvalue)
        Try
            assertion.is_true(async_sync(kv.modify(k, New Byte() {4, 5}, Nothing)))
            assertion.is_true(async_sync(kv.append(k, New Byte() {6}, Nothing)))
            assertion.is_true(async_sync(kv.seek(k, Nothing)))
            assertion.is_true(async_sync(kv.read(k, Nothing)))
            assertion.is_true(async_sync(kv.sizeof(k, Nothing)))
            assertion.is_true(async_sync(kv.capacity(Nothing)))
            assertion.is_true(async_sync(kv.empty(Nothing)))
            assertion.is_true(async_sync(kv.full(Nothing)))
            assertion.is_true(async_sync(kv.keycount(Nothing)))
            assertion.is_true(async_sync(kv.valuesize(Nothing)))
            assertion.is_true(async_sync(kv.list(Nothing)))
            assertion.is_true(async_sync(kv.delete(k, Nothing)))
        Finally
            assertion.is_true(async_sync(kv.stop()))
        End Try

        Dim adapted As istrkeyvt = adapt(New memory())
        Try
            assertion.is_false(async_sync(adapted.modify("k", New Byte() {7}, 1L, Nothing)))
            assertion.is_false(async_sync(adapted.read("k", Nothing, Nothing)))
            assertion.is_false(async_sync(adapted.capacity(Nothing)))
            assertion.is_false(async_sync(adapted.empty(Nothing)))
            assertion.is_false(async_sync(adapted.full(Nothing)))
            assertion.is_false(async_sync(adapted.keycount(Nothing)))
            assertion.is_false(async_sync(adapted.list(Nothing)))
        Finally
            assertion.is_true(async_sync(adapted.stop()))
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class fces_in_mem_switch_test
    <test>
    Private Shared Sub create_recognizes_bare_and_explicit_in_mem_switches()
        For Each arg As String In {"--in-mem", "~in-mem", "-i", "--in-mem=true"}
            Dim f As New ref(Of fces)()
            assertion.is_true(async_sync(fces.create(New osi.service.argument.var(arg), f)), arg)
            If assertion.is_not_null(+f, arg) Then
                assertion.is_true(async_sync((+f).stop()), arg)
            End If
        Next

        Dim rejected As New ref(Of fces)()
        assertion.is_false(async_sync(fces.create(New osi.service.argument.var("--in-mem=false"), rejected)))
        assertion.is_null(+rejected)

        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("fces_in_mem_false_", guid_str()))
        Directory.CreateDirectory(dir)
        Try
            Dim idx_file As String = Path.Combine(dir, "store.idx")
            Dim cnt_file As String = Path.Combine(dir, "store.cnt")
            Dim cfg As osi.service.argument.config = osi.service.argument.config.[default]()
            cfg.switcher_prefix = character.minus_sign
            Dim disk_f As New ref(Of fces)()
            assertion.is_true(async_sync(fces.create(
                                             New osi.service.argument.var(strcat("--in-mem=false ", idx_file, " ", cnt_file), cfg),
                                             disk_f)))
            If assertion.is_not_null(+disk_f) Then
                assertion.is_true(async_sync((+disk_f).stop()))
            End If
            assertion.is_true(File.Exists(idx_file))
            assertion.is_true(File.Exists(cnt_file))
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try

        Dim resolved As osi.service.selector.async_getter(Of istrkeyvt) = Nothing
        assertion.is_true(osi.service.device.constructor.resolve(
                              New osi.service.argument.var("--type=fces --in-mem"),
                              resolved))
        If assertion.is_not_null(resolved) Then
            Dim kv As New ref(Of istrkeyvt)()
            assertion.is_true(async_sync(resolved.get(kv)))
            If assertion.is_not_null(+kv) Then
                assertion.is_true(async_sync((+kv).stop()))
            End If
        End If
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class fces_ctor_cancel_test
    <test>
    Private Shared Sub ctor_forwards_cancel_and_timeout_and_respects_close_on_failure()
        Dim private_ctor As System.Reflection.MethodInfo = Nothing
        For Each m As System.Reflection.MethodInfo In GetType(fces).GetMethods(
            System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
            If m.Name = "ctor" AndAlso m.GetParameters().Length = 5 Then
                private_ctor = m
                Exit For
            End If
        Next
        assertion.is_not_null(private_ctor)

        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("fces_ctor_cancel_", guid_str()))
        Directory.CreateDirectory(dir)
        Try
            ' Deterministic cancel & timeout while d1 already returned an opened disk free_cluster and d2 is pending.
            For Each use_timeout As Boolean In New Boolean() {False, True}
                For Each close_on_fail As Boolean In New Boolean() {True, False}
                    Dim idx_file As String = Path.Combine(dir, strcat("idx_", guid_str(), ".dat"))
                    Dim owned_vd As virtdisk = If(close_on_fail, Nothing, virtdisk.memory_virtdisk())
                    Dim s1_done As New osi.root.event.signal_event()
                    Dim s2_started As New osi.root.event.signal_event()
                    Dim s2_gate As New osi.root.event.signal_event()
                    Dim ie2 As New ref(Of event_comb)()
                    Dim opened_fc1 As New ref(Of free_cluster)()
                    Dim out_f As New ref(Of fces)()

                    Dim d1 As Func(Of ref(Of free_cluster), event_comb) =
                        Function(ByVal r As ref(Of free_cluster)) As event_comb
                            Dim inner As event_comb = Nothing
                            Return New event_comb(Function() As Boolean
                                                      inner = If(close_on_fail,
                                                                 free_cluster.ctor(r, idx_file),
                                                                 free_cluster.ctor(r, owned_vd))
                                                      Return waitfor(inner) AndAlso goto_next()
                                                  End Function,
                                                  Function() As Boolean
                                                      If inner.end_result() Then
                                                          opened_fc1.set(+r)
                                                          s1_done.mark()
                                                          Return goto_end()
                                                      End If
                                                      Return False
                                                  End Function)
                        End Function
                    Dim d2 As Func(Of ref(Of free_cluster), event_comb) =
                        Function(ByVal r As ref(Of free_cluster)) As event_comb
                            Dim leaf As New event_comb(Function() As Boolean
                                                           s2_started.mark()
                                                           Return waitfor(s2_gate) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           Return False
                                                       End Function)
                            ie2.set(leaf)
                            Return leaf
                        End Function

                    Dim ec As event_comb = DirectCast(
                        private_ctor.Invoke(Nothing, New Object() {out_f, d1, d2, CLng(npos), close_on_fail}),
                        event_comb)
                    Try
                        assert_begin(ec)
                        assertion.is_true(s1_done.wait(2000))
                        assertion.is_true(s2_started.wait(2000))
                        assertion.is_true(sleep_wait_until(Function() (+ie2).pending(), 1, 2000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                            assertion.is_false(ec.end_result())
                        End If
                        If assertion.is_true(sleep_wait_until(Function() (+ie2).end(), 1, 2000)) Then
                            assertion.is_false((+ie2).end_result())
                        End If
                        assertion.is_null(+out_f)
                    Finally
                        s2_gate.mark()
                        If Not (+ie2) Is Nothing Then
                            sleep_wait_until(Function() (+ie2).end(), 1, 2000)
                        End If
                    End Try

                    If close_on_fail Then
                        ' Opened disk free_cluster must already be closed so the file can be reopened for ReadWrite.
                        Dim reopen As New ref(Of free_cluster)()
                        assertion.is_true(async_sync(free_cluster.ctor(reopen, idx_file)))
                        If assertion.is_not_null(+reopen) Then
                            reopen.get().close()
                        End If
                    Else
                        assertion.is_true(owned_vd.valid())
                        owned_vd.close()
                    End If
                Next
            Next

            ' Late cancel after successful ctor must NOT close handed-off fces.
            Dim live_idx As String = Path.Combine(dir, "live_idx.dat")
            Dim live_cnt As String = Path.Combine(dir, "live_cnt.dat")
            Dim live_f As New ref(Of fces)()
            Dim live_ec As event_comb = fces.ctor(live_f, live_idx, live_cnt)
            assertion.is_true(async_sync(live_ec))
            live_ec.cancel()
            If assertion.is_not_null(+live_f) Then
                Dim ok As New ref(Of Boolean)(False)
                assertion.is_true(async_sync((+live_f).write_new(str_bytes("k1"), New Byte() {1, 2, 3}, ok)))
                assertion.is_true(+ok)
                assertion.is_true(async_sync((+live_f).stop()))
            End If

            ' Seed populated disk files and cancel/timeout fces.ctor & fces.create without truncating or leaking handles.
            Dim seed_idx As String = Path.Combine(dir, "seed_idx.dat")
            Dim seed_cnt As String = Path.Combine(dir, "seed_cnt.dat")
            Dim seeded As New ref(Of fces)()
            assertion.is_true(async_sync(fces.ctor(seeded, seed_idx, seed_cnt)))
            Dim w_ok As New ref(Of Boolean)()
            For i As Int32 = 0 To 31
                assertion.is_true(async_sync((+seeded).write_new(str_bytes(strcat("key_", i)), New Byte() {CByte(i), 9}, w_ok)))
                assertion.is_true(+w_ok)
            Next
            assertion.is_true(async_sync((+seeded).stop()))
            Dim orig_idx_len As Int64 = New FileInfo(seed_idx).Length
            Dim orig_cnt_len As Int64 = New FileInfo(seed_cnt).Length

            Dim cfg As osi.service.argument.config = osi.service.argument.config.[default]()
            cfg.switcher_prefix = character.minus_sign
            For i As Int32 = 0 To 7
                Dim rf As New ref(Of fces)()
                Dim cec As event_comb = If((i And 1) = 0,
                                           fces.ctor(rf, seed_idx, seed_cnt),
                                           fces.create(New osi.service.argument.var(strcat(seed_idx, " ", seed_cnt), cfg), rf))
                assert_begin(cec)
                cec.cancel()
                assertion.is_true(sleep_wait_until(Function() cec.end(), 1, 5000))
                If cec.end_result() Then
                    assertion.is_not_null(+rf)
                    assertion.is_true(async_sync((+rf).stop()))
                Else
                    assertion.is_null(+rf)
                End If
                assertion.equal(New FileInfo(seed_idx).Length, orig_idx_len)
                assertion.equal(New FileInfo(seed_cnt).Length, orig_cnt_len)
            Next

            Dim verify_f As New ref(Of fces)()
            assertion.is_true(async_sync(fces.ctor(verify_f, seed_idx, seed_cnt)))
            Try
                Dim kc As New ref(Of Int64)()
                assertion.is_true(async_sync((+verify_f).keycount(kc)))
                assertion.equal(+kc, 32L)
            Finally
                assertion.is_true(async_sync((+verify_f).stop()))
            End Try
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub istrkeyvt_ctor_and_create_cancel_preserve_sentinel_and_handles()
        Dim private_kv_ctor As System.Reflection.MethodInfo = Nothing
        For Each m As System.Reflection.MethodInfo In GetType(fces).GetMethods(
            System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
            If m.Name = "ctor" AndAlso m.GetParameters().Length = 3 Then
                private_kv_ctor = m
                Exit For
            End If
        Next
        assertion.is_not_null(private_kv_ctor)

        Dim sentinel_kv As istrkeyvt = memory.ctor()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("fces_kv_cancel_", guid_str()))
        Directory.CreateDirectory(dir)
        Try
            ' Deterministic cancel & timeout after inner d(f) already populated f before exiting.
            For Each use_timeout As Boolean In New Boolean() {False, True}
                For Each close_on_fail As Boolean In New Boolean() {True, False}
                    Dim idx_file As String = Path.Combine(dir, strcat("kv_idx_", guid_str(), ".dat"))
                    Dim cnt_file As String = Path.Combine(dir, strcat("kv_cnt_", guid_str(), ".dat"))
                    Dim owned_idx_vd As virtdisk = If(close_on_fail, Nothing, virtdisk.memory_virtdisk())
                    Dim owned_cnt_vd As virtdisk = If(close_on_fail, Nothing, virtdisk.memory_virtdisk())
                    Dim populated As New osi.root.event.signal_event()
                    Dim gate As New osi.root.event.signal_event()
                    Dim inner_ec As New ref(Of event_comb)()
                    Dim out_kv As New ref(Of istrkeyvt)(sentinel_kv)

                    Dim d As Func(Of ref(Of fces), event_comb) =
                        Function(ByVal r As ref(Of fces)) As event_comb
                            Dim open_ec As event_comb = Nothing
                            Dim leaf As New event_comb(Function() As Boolean
                                                           open_ec = If(close_on_fail,
                                                                        fces.ctor(r, idx_file, cnt_file),
                                                                        fces.ctor(r, owned_idx_vd, owned_cnt_vd))
                                                           Return waitfor(open_ec) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           If Not open_ec.end_result() Then
                                                               Return False
                                                           End If
                                                           populated.mark()
                                                           Return waitfor(gate) AndAlso goto_next()
                                                       End Function,
                                                       Function() As Boolean
                                                           Return goto_end()
                                                       End Function)
                            inner_ec.set(leaf)
                            Return leaf
                        End Function

                    Dim ec As event_comb = DirectCast(
                        private_kv_ctor.Invoke(Nothing, New Object() {out_kv, d, close_on_fail}),
                        event_comb)
                    Try
                        assert_begin(ec)
                        assertion.is_true(populated.wait(2000))
                        assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                        If use_timeout Then
                            ec.cancellation_control.timeout(30)
                        Else
                            ec.cancel()
                        End If
                        If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                            assertion.is_false(ec.end_result())
                        End If
                        If assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+inner_ec).end_result())
                        End If
                        assertion.reference_equal(+out_kv, sentinel_kv)
                    Finally
                        gate.mark()
                        If Not (+inner_ec) Is Nothing Then
                            sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                        End If
                    End Try

                    If close_on_fail Then
                        Dim reopen As New ref(Of fces)()
                        assertion.is_true(async_sync(fces.ctor(reopen, idx_file, cnt_file)))
                        If assertion.is_not_null(+reopen) Then
                            assertion.is_true(async_sync((+reopen).stop()))
                        End If
                    Else
                        assertion.is_true(owned_idx_vd.valid())
                        assertion.is_true(owned_cnt_vd.valid())
                        owned_idx_vd.close()
                        owned_cnt_vd.close()
                    End If
                Next
            Next

            ' Public fces.ctor(ref(Of istrkeyvt), idx, cnt) and fces.create(var, ref(Of istrkeyvt)).
            Dim seed_idx As String = Path.Combine(dir, "seed_kv_idx.dat")
            Dim seed_cnt As String = Path.Combine(dir, "seed_kv_cnt.dat")
            Dim seeded As New ref(Of fces)()
            assertion.is_true(async_sync(fces.ctor(seeded, seed_idx, seed_cnt)))
            Dim w_ok As New ref(Of Boolean)()
            For i As Int32 = 0 To 31
                assertion.is_true(async_sync((+seeded).write_new(str_bytes(strcat("k_", i)), New Byte() {CByte(i), 5}, w_ok)))
                assertion.is_true(+w_ok)
            Next
            assertion.is_true(async_sync((+seeded).stop()))
            Dim orig_idx_len As Int64 = New FileInfo(seed_idx).Length
            Dim orig_cnt_len As Int64 = New FileInfo(seed_cnt).Length

            Dim cfg As osi.service.argument.config = osi.service.argument.config.[default]()
            cfg.switcher_prefix = character.minus_sign
            For i As Int32 = 0 To 11
                Dim kv_ref As New ref(Of istrkeyvt)(sentinel_kv)
                Dim cec As event_comb = If((i And 1) = 0,
                                           fces.ctor(kv_ref, seed_idx, seed_cnt),
                                           fces.create(New osi.service.argument.var(strcat(seed_idx, " ", seed_cnt), cfg), kv_ref))
                assert_begin(cec)
                If (i Mod 3) = 0 Then
                    cec.cancellation_control.timeout(1)
                Else
                    cec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() cec.end(), 1, 5000))
                If cec.end_result() Then
                    assertion.is_false(Object.ReferenceEquals(+kv_ref, sentinel_kv))
                    assertion.is_true(async_sync((+kv_ref).stop()))
                Else
                    assertion.reference_equal(+kv_ref, sentinel_kv)
                End If
                assertion.equal(New FileInfo(seed_idx).Length, orig_idx_len)
                assertion.equal(New FileInfo(seed_cnt).Length, orig_cnt_len)
            Next

            ' Late cancel after successful fces.create (both fces and istrkeyvt overloads) must keep instance open.
            Dim live_f As New ref(Of fces)()
            Dim live_fec As event_comb = fces.create(New osi.service.argument.var(strcat(seed_idx, " ", seed_cnt), cfg), live_f)
            assertion.is_true(async_sync(live_fec))
            live_fec.cancel()
            Try
                Dim kc As New ref(Of Int64)()
                assertion.is_true(async_sync((+live_f).keycount(kc)))
                assertion.equal(+kc, 32L)
            Finally
                assertion.is_true(async_sync((+live_f).stop()))
            End Try

            Dim live_kv As New ref(Of istrkeyvt)(sentinel_kv)
            Dim live_kvec As event_comb = fces.create(New osi.service.argument.var(strcat(seed_idx, " ", seed_cnt), cfg), live_kv)
            assertion.is_true(async_sync(live_kvec))
            live_kvec.cancel()
            Try
                Dim kc As New ref(Of Int64)()
                assertion.is_true(async_sync((+live_kv).keycount(kc)))
                assertion.equal(+kc, 16L)
            Finally
                assertion.is_true(async_sync((+live_kv).stop()))
            End Try

            ' Caller-owned virtdisks stay valid when fces.ctor(ref(Of istrkeyvt), vd1, vd2) is cancelled or times out.
            Dim vd1 As virtdisk = virtdisk.memory_virtdisk()
            Dim vd2 As virtdisk = virtdisk.memory_virtdisk()
            Try
                Dim seed_mem As New ref(Of fces)()
                assertion.is_true(async_sync(fces.ctor(seed_mem, vd1, vd2)))
                For i As Int32 = 0 To 15
                    assertion.is_true(async_sync((+seed_mem).write_new(str_bytes(strcat("m_", i)), New Byte() {CByte(i)}, w_ok)))
                    assertion.is_true(+w_ok)
                Next
                Dim vd1_len As UInt64 = vd1.size()
                Dim vd2_len As UInt64 = vd2.size()
                For i As Int32 = 0 To 7
                    Dim kv_ref As New ref(Of istrkeyvt)(sentinel_kv)
                    Dim cec As event_comb = fces.ctor(kv_ref, vd1, vd2)
                    assert_begin(cec)
                    If (i And 1) = 0 Then
                        cec.cancel()
                    Else
                        cec.cancellation_control.timeout(1)
                    End If
                    assertion.is_true(sleep_wait_until(Function() cec.end(), 1, 5000))
                    If Not cec.end_result() Then
                        assertion.reference_equal(+kv_ref, sentinel_kv)
                    End If
                    assertion.is_true(vd1.valid())
                    assertion.is_true(vd2.valid())
                    assertion.equal(vd1.size(), vd1_len)
                    assertion.equal(vd2.size(), vd2_len)
                Next
            Finally
                vd1.close()
                vd2.close()
            End Try
        Finally
            assertion.is_true(async_sync(sentinel_kv.stop()))
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class fces_read_cancel_test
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

    <test>
    Private Shared Sub read_existing_sizeof_existing_and_valuesize_handle_cancel_and_timeout()
        Dim idx_vd As virtdisk = virtdisk.memory_virtdisk()
        Dim cnt_ms As New counting_stream()
        Dim cnt_vd As virtdisk = create_virtdisk(cnt_ms)
        Try
            Dim f_ref As New ref(Of fces)()
            assertion.is_true(async_sync(fces.ctor(f_ref, idx_vd, cnt_vd)))
            Dim f As fces = +f_ref
            Dim key() As Byte = str_bytes("k_cancel")
            Dim payload(2047) As Byte
            For i As Int32 = 0 To payload.Length - 1
                payload(i) = CByte((i * 13 + 5) And &HFF)
            Next
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(f.write_new(key, payload, ok)))
            assertion.is_true(+ok)

            Dim it_ref As New ref(Of store_t.iterator)()
            Dim found As New ref(Of Boolean)()
            assertion.is_true(async_sync(f.seek(key, it_ref, found)))
            assertion.is_true(+found)

            Dim cnt_lock As ref(Of event_comb_lock) =
                DirectCast(GetType(virtdisk).GetField(
                               "l",
                               System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).GetValue(cnt_vd),
                           ref(Of event_comb_lock))
            Dim sentinel_bytes() As Byte = {&H7F}
            For Each use_timeout As Boolean In {False, True}
                Dim entered As New osi.root.event.signal_event()
                Dim rel As New osi.root.event.signal_event()
                Dim hold_ec As event_comb = cnt_lock.locked(
                    Function() As event_comb
                        entered.mark()
                        Return New event_comb(Function() As Boolean
                                                  Return waitfor(rel) AndAlso goto_end()
                                              End Function)
                    End Function)
                Dim val_ref As New ref(Of Byte())(sentinel_bytes)
                Dim before_pos As Int32 = 0
                Try
                    assert_begin(hold_ec)
                    assertion.is_true(entered.wait(5000))
                    before_pos = osi.root.lock.atomic.read(cnt_ms.position_sets)
                    Dim ec As event_comb = f.read_existing(+it_ref, val_ref)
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
                assertion.equal(osi.root.lock.atomic.read(cnt_ms.position_sets), before_pos)
                assertion.reference_equal(+val_ref, sentinel_bytes)
            Next

            For i As Int32 = 0 To 11
                Dim sz_ref As New ref(Of Int64)(-19L)
                Dim sz_ec As event_comb = f.sizeof_existing(+it_ref, sz_ref)
                If i < 4 Then
                    sz_ec.cancel()
                    assert_begin(sz_ec)
                Else
                    assert_begin(sz_ec)
                    If (i And 1) = 0 Then
                        sz_ec.cancel()
                    Else
                        sz_ec.cancellation_control.timeout(1)
                    End If
                End If
                assertion.is_true(sleep_wait_until(Function() sz_ec.end(), 1, 5000))
                If Not sz_ec.end_result() Then
                    assertion.equal(+sz_ref, -19L)
                Else
                    assertion.equal(+sz_ref, CLng(payload.Length))
                End If

                Dim vs_ref As New ref(Of Int64)(-23L)
                Dim vs_ec As event_comb = f.valuesize(vs_ref)
                If i < 4 Then
                    vs_ec.cancel()
                    assert_begin(vs_ec)
                Else
                    assert_begin(vs_ec)
                    If (i And 1) = 0 Then
                        vs_ec.cancel()
                    Else
                        vs_ec.cancellation_control.timeout(1)
                    End If
                End If
                assertion.is_true(sleep_wait_until(Function() vs_ec.end(), 1, 5000))
                If Not vs_ec.end_result() Then
                    assertion.equal(+vs_ref, -23L)
                Else
                    assertion.equal(+vs_ref, CLng(cnt_vd.size()))
                End If
            Next

            Dim read_out As New ref(Of Byte())()
            Dim sz_out As New ref(Of Int64)()
            Dim vs_out As New ref(Of Int64)()
            assertion.is_true(async_sync(f.read_existing(+it_ref, read_out)))
            assertion.array_equal(+read_out, payload)
            assertion.is_true(async_sync(f.sizeof_existing(+it_ref, sz_out)))
            assertion.equal(+sz_out, CLng(payload.Length))
            assertion.is_true(async_sync(f.valuesize(vs_out)))
            assertion.equal(+vs_out, CLng(cnt_vd.size()))
        Finally
            idx_vd.close()
            cnt_vd.close()
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
