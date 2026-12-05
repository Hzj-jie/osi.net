
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports clusters_t = osi.root.formation.unordered_map(Of System.Int64, osi.service.storage.cluster)

Partial Public NotInheritable Class free_cluster
    'all the clusters
    Private ReadOnly cs As clusters_t
    'a subset of cs, only head clusters
    Private ReadOnly hcs As clusters_t
    'a subset of cs, free clusters
    Private ReadOnly fcs As queue(Of cluster)
    Private ReadOnly vd As virtdisk
    Private max_cluster_id As Int64

    Shared Sub New()
        assert(npos < 0)
    End Sub

    Private Sub New(ByVal i As virtdisk)
        assert(Not i Is Nothing)
        cs = New clusters_t()
        hcs = New clusters_t()
        fcs = New queue(Of cluster)()
        max_cluster_id = 0
        vd = i
    End Sub

    Public Shared Function ctor(ByVal r As ref(Of free_cluster),
                                ByVal i As virtdisk) As event_comb
        Dim ec As event_comb = Nothing
        Dim f As free_cluster = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() OrElse i Is Nothing OrElse Not i.valid() Then
                        Return False
                    Else
                        f = New free_cluster(i)
                        ec = f.open()
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    Return Not cancelled.p.in_use() AndAlso
                           ec.end_result() AndAlso
                           eva(r, f) AndAlso
                           goto_end()
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing AndAlso Not ec.end() Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Shared Function ctor(ByVal r As ref(Of free_cluster),
                                ByVal file As String,
                                Optional ByVal buff_size As Int32 = npos) As event_comb
        Dim vd As virtdisk = Nothing
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of free_cluster) = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Dim vd_owned As New ref(Of singleentry)()
        Dim close_vd As Action = Sub()
                                     If Not vd Is Nothing AndAlso vd_owned.p.mark_in_use() Then
                                         vd.close()
                                     End If
                                 End Sub
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() Then
                        Return False
                    End If
                    vd = New virtdisk(file, buff_size)
                    If cancelled.p.in_use() Then
                        close_vd()
                        Return False
                    End If
                    local_r = New ref(Of free_cluster)()
                    ec = ctor(local_r, vd)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not cancelled.p.in_use() AndAlso ec.end_result() AndAlso vd_owned.p.mark_in_use() Then
                        Return eva(r, +local_r) AndAlso
                               goto_end()
                    End If
                    close_vd()
                    Return False
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing AndAlso Not ec.end() Then
                    ec.cancel()
                End If
                close_vd()
            End Sub)
    End Function

    Public Function file_name() As String
        Return vd.file_name()
    End Function

    Public Function capacity() As UInt64
        Return vd.capacity()
    End Function

    Private Sub rebuild_indexes()
        assert(hcs.empty())
        assert(fcs.empty())
        Dim it As clusters_t.iterator = cs.begin()
        While it <> cs.end()
            Dim c As cluster = (+it).second
            If head_cluster(c) Then
                hcs(c.id()) = c
            ElseIf c.free() Then
                assert(fcs.push(c))
            End If
            it += 1
        End While
    End Sub

    'only return false if cluster.ctor failed and drop data failed, which means harddisk error may happen
    Private Function open() As event_comb
        Dim offset As UInt64 = 0
        Dim ec As event_comb = Nothing
        Dim r As ref(Of cluster) = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() Then
                        Return False
                    End If
                    If offset < vd.size() Then
                        If r Is Nothing Then
                            r = New ref(Of cluster)()
                        Else
                            r.clear()
                        End If
                        ec = storage.cluster.ctor(vd, offset, r)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        rebuild_indexes()
                        Return goto_end()
                    End If
                End Function,
                Function() As Boolean
                    If cancelled.p.in_use() Then
                        Return False
                    End If
                    If ec.end_result() AndAlso Not (+r) Is Nothing Then
                        If cs.find((+r).id()) <> cs.end() Then
                            raise_error(error_type.warning,
                                        "duplicate cluster id ",
                                        (+r).id(),
                                        " found in file ",
                                        file_name(),
                                        ", offset ",
                                        offset,
                                        ", over-written")
                        End If
                        cs((+r).id()) = (+r)
                        If (+r).id() > max_cluster_id Then
                            max_cluster_id = (+r).id()
                        End If

                        offset = (+r).end_disk_offset()
                        assert(offset <= vd.size())
                        Return goto_prev()
                    Else
                        raise_error(error_type.warning,
                                    "failed to read cluster from file ",
                                    file_name(),
                                    ", offset ",
                                    offset,
                                    ", ignore following data")
                        ec = vd.drop(offset)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    If cancelled.p.in_use() OrElse Not ec.end_result() Then
                        Return False
                    End If
                    rebuild_indexes()
                    Return goto_end()
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing AndAlso Not ec.end() Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Sub close()
        vd.close()
    End Sub
End Class
