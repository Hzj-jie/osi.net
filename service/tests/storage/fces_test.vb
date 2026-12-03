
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

    Private Sub New()
    End Sub
End Class
