
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

Public NotInheritable Class file_index_test
    Inherits temp_drive_istrkeyvt_case

    Public Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub

    Protected Overrides Function create_valid_istrkeyvt(ByVal p As ref(Of istrkeyvt)) As event_comb
        Return file_index.ctor(p, data_dir)
    End Function
End Class

Public NotInheritable Class file_index_specified_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(New file_index_test(New short_key_istrkeyvt_case2()))
    End Sub
End Class

<test>
Public NotInheritable Class file_index_seek_test
    Friend NotInheritable Class controllable_index_kv
        Implements ikeyvalue

        Private ReadOnly inner As ikeyvalue = adapter.ikeyvalue2_ikeyvalue(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Public fail_ts_read As Boolean
        Public fail_fn_read As Boolean
        Public hide_fn_read As Boolean
        Public empty_fn_read As Boolean
        Public fail_fn_modify As Boolean
        Public reject_fn_modify As Boolean
        Public fail_fn_delete As Boolean
        Public mutate_on_fail_fn_delete As Boolean
        Public mutate_fail_fn_delete_value As Boolean
        Public reject_fn_delete As Boolean
        Public fail_full As Boolean
        Public mutate_on_fail_full As Boolean
        Public mutate_fail_full_value As Boolean
        Public full_started As signal_event
        Public allow_full As signal_event
        Public full_done As signal_event
        Public full_wrap_nested As Boolean
        Public full_inner_ec As event_comb
        Public override_full_value As Boolean
        Public full_value As Boolean
        Public gate_read_prefix As Int32 = -1
        Public read_started As signal_event
        Public allow_read As signal_event
        Public read_done As signal_event
        Public read_wrap_nested As Boolean
        Public read_inner_ec As event_comb
        Public fn_read_calls As Int32

        Public Function append(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.append
            Return inner.append(key, value, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.capacity
            Return inner.capacity(result)
        End Function

        Public Function delete(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.delete
            If Not isemptyarray(key) AndAlso key(0) = byte_1 Then
                If fail_fn_delete Then
                    If mutate_on_fail_fn_delete Then
                        Dim v As Boolean = mutate_fail_fn_delete_value
                        Return sync_async(Function() As Boolean
                                              eva(result, v)
                                              Return False
                                          End Function)
                    End If
                    Return event_comb.failed()
                End If
                If reject_fn_delete Then
                    Return sync_async(Sub()
                                          eva(result, False)
                                      End Sub)
                End If
            End If
            Return inner.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.empty
            Return inner.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.full
            If fail_full Then
                If mutate_on_fail_full Then
                    Dim v As Boolean = mutate_fail_full_value
                    Return sync_async(Function() As Boolean
                                          eva(result, v)
                                          Return False
                                      End Function)
                End If
                Return event_comb.failed()
            End If
            Dim allow As signal_event = allow_full
            If Not allow Is Nothing Then
                Dim started As signal_event = full_started
                Dim done As signal_event = full_done
                Dim v As Boolean = full_value
                Dim nested As Boolean = full_wrap_nested
                Dim g As New event_comb(Function() As Boolean
                                            If Not started Is Nothing Then
                                                started.mark()
                                            End If
                                            Return waitfor(allow) AndAlso goto_next()
                                        End Function,
                                        Function() As Boolean
                                            eva(result, v)
                                            If Not done Is Nothing Then
                                                done.mark()
                                            End If
                                            Return goto_end()
                                        End Function)
                full_inner_ec = g
                If Not nested Then
                    Return g
                End If
                Return New event_comb(Function() As Boolean
                                          Return waitfor(g) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return g.end_result() AndAlso goto_end()
                                      End Function)
            End If
            If override_full_value Then
                Dim v As Boolean = full_value
                Return sync_async(Sub()
                                      eva(result, v)
                                  End Sub)
            End If
            Return inner.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements ikeyvalue.heartbeat
            Return inner.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.keycount
            Return inner.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb Implements ikeyvalue.list
            Return inner.list(result)
        End Function

        Public Function modify(ByVal key() As Byte, ByVal value() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.modify
            If Not isemptyarray(key) AndAlso key(0) = byte_1 Then
                If fail_fn_modify Then
                    Return event_comb.failed()
                End If
                If reject_fn_modify Then
                    Return sync_async(Sub()
                                          eva(result, False)
                                      End Sub)
                End If
            End If
            Return inner.modify(key, value, result)
        End Function

        Public Function read(ByVal key() As Byte, ByVal result As ref(Of Byte())) As event_comb Implements ikeyvalue.read
            If Not isemptyarray(key) Then
                If key(0) = byte_1 Then
                    System.Threading.Interlocked.Increment(fn_read_calls)
                End If
                Dim allow As signal_event = allow_read
                If Not allow Is Nothing AndAlso CInt(key(0)) = gate_read_prefix Then
                    Dim started As signal_event = read_started
                    Dim done As signal_event = read_done
                    Dim nested As Boolean = read_wrap_nested
                    Dim real_ec As event_comb = Nothing
                    Dim g As New event_comb(Function() As Boolean
                                                If Not started Is Nothing Then
                                                    started.mark()
                                                End If
                                                Return waitfor(allow) AndAlso goto_next()
                                            End Function,
                                            Function() As Boolean
                                                real_ec = inner.read(key, result)
                                                Return waitfor(real_ec) AndAlso goto_next()
                                            End Function,
                                            Function() As Boolean
                                                If Not done Is Nothing Then
                                                    done.mark()
                                                End If
                                                Return real_ec.end_result() AndAlso goto_end()
                                            End Function)
                    read_inner_ec = g
                    If Not nested Then
                        Return g
                    End If
                    Return New event_comb(Function() As Boolean
                                              Return waitfor(g) AndAlso goto_next()
                                          End Function,
                                          Function() As Boolean
                                              Return g.end_result() AndAlso goto_end()
                                          End Function)
                End If
                If key(0) = byte_0 AndAlso fail_ts_read Then
                    Return event_comb.failed()
                End If
                If key(0) = byte_1 Then
                    If fail_fn_read Then
                        Return event_comb.failed()
                    End If
                    If hide_fn_read Then
                        Return sync_async(Sub()
                                              eva(result, DirectCast(Nothing, Byte()))
                                          End Sub)
                    End If
                    If empty_fn_read Then
                        Return sync_async(Sub()
                                              eva(result, default_array(Of Byte).empty)
                                          End Sub)
                    End If
                End If
            End If
            Return inner.read(key, result)
        End Function

        Public Function retire() As event_comb Implements ikeyvalue.retire
            Return inner.retire()
        End Function

        Public Function seek(ByVal key() As Byte, ByVal result As ref(Of Boolean)) As event_comb Implements ikeyvalue.seek
            Return inner.seek(key, result)
        End Function

        Public Function sizeof(ByVal key() As Byte, ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.sizeof
            Return inner.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements ikeyvalue.stop
            Return inner.stop()
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements ikeyvalue.valuesize
            Return inner.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub seek_propagates_index_io_failures_and_rejects_missing_or_empty_fn_key()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_seek_test_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim mock As New controllable_index_kv()
            Dim fi As New file_index(mock, dir)
            Dim kv As istrkeyvt = adapt(fi)
            Dim key() As Byte = str_bytes("k")
            Dim a As New ref(Of file_index.atom)()
            Dim found As New ref(Of Boolean)()

            ' Missing key succeeds with found=False and atom=Nothing.
            assertion.is_true(async_sync(fi.seek(key, a, found)))
            assertion.is_false(+found)
            assertion.is_null(+a)

            ' ts_key read I/O failure propagates as seek failure.
            mock.fail_ts_read = True
            assertion.is_false(async_sync(fi.seek(key, a, found)))
            assertion.is_false(async_sync(kv.seek("k", found)))
            mock.fail_ts_read = False

            ' Write valid entry and verify seek finds it.
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(kv.modify("k", {1, 2, 3}, 123L, ok)))
            assertion.is_true(+ok)
            assertion.is_true(async_sync(fi.seek(key, a, found)))
            assertion.is_true(+found)
            assertion.is_not_null(+a)

            Dim existing_atom As file_index.atom = +a
            Dim fresh_a As New ref(Of file_index.atom)()
            assertion.is_true(async_sync(file_index.atom.ctor(fi, key, fresh_a)))
            assertion.is_not_null(+fresh_a)
            assertion.is_true(async_sync(file_index.atom.ctor(fi, key, Nothing)))

            Dim sentinel As New ref(Of file_index.atom)(existing_atom)
            assertion.is_false(async_sync(file_index.atom.ctor(fi, str_bytes("missing"), sentinel)))
            assertion.reference_equal(+sentinel, existing_atom)

            mock.fail_ts_read = True
            assertion.is_false(async_sync(file_index.atom.ctor(fi, key, sentinel)))
            assertion.reference_equal(+sentinel, existing_atom)
            mock.fail_ts_read = False

            ' fn_key read I/O failure propagates as seek failure.
            mock.fail_fn_read = True
            assertion.is_false(async_sync(fi.seek(key, a, found)))
            assertion.is_false(async_sync(kv.seek("k", found)))
            assertion.is_false(async_sync(file_index.atom.ctor(fi, key, sentinel)))
            assertion.reference_equal(+sentinel, existing_atom)
            mock.fail_fn_read = False

            ' Missing fn_key (index read succeeds with Nothing) is treated as not found.
            mock.hide_fn_read = True
            a.set(Nothing)
            found.set(True)
            assertion.is_true(async_sync(fi.seek(key, a, found)))
            assertion.is_false(+found)
            assertion.is_null(+a)
            assertion.is_false(async_sync(file_index.atom.ctor(fi, key, sentinel)))
            assertion.reference_equal(+sentinel, existing_atom)
            mock.hide_fn_read = False

            ' Empty fn_key (index read succeeds with empty bytes) is treated as not found.
            mock.empty_fn_read = True
            a.set(Nothing)
            found.set(True)
            assertion.is_true(async_sync(fi.seek(key, a, found)))
            assertion.is_false(+found)
            assertion.is_null(+a)
            assertion.is_false(async_sync(file_index.atom.ctor(fi, key, sentinel)))
            assertion.reference_equal(+sentinel, existing_atom)
            mock.empty_fn_read = False

            assertion.is_true(async_sync(kv.stop()))
        End Using
    End Sub

    <test>
    Private Shared Sub write_new_deletes_orphaned_data_file_when_index_modify_fails_or_rejects()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_orphan_test_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim mock As New controllable_index_kv()
            Dim fi As New file_index(mock, dir)
            Dim ok As New ref(Of Boolean)()
            Dim vs As New ref(Of Int64)()

            mock.reject_fn_modify = True
            ok.set(True)
            assertion.is_true(async_sync(fi.write_new(str_bytes("k1"), New Byte() {1, 2, 3, 4}, ok)))
            assertion.is_false(+ok)
            assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length(), 0)
            assertion.is_true(async_sync(fi.valuesize(vs)))
            assertion.equal(+vs, 0L)
            mock.reject_fn_modify = False

            mock.fail_fn_modify = True
            ok.set(False)
            assertion.is_false(async_sync(fi.write_new(str_bytes("k2"), New Byte() {5, 6, 7, 8, 9}, ok)))
            assertion.is_false(+ok)
            assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length(), 0)
            assertion.is_true(async_sync(fi.valuesize(vs)))
            assertion.equal(+vs, 0L)
            mock.fail_fn_modify = False

            mock.reject_fn_modify = True
            assertion.is_true(async_sync(fi.write_new(str_bytes("k3"), New Byte() {1, 2}, Nothing)))
            assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length(), 0)
            mock.reject_fn_modify = False

            assertion.is_true(async_sync(fi.write_new(str_bytes("k4"), New Byte() {3, 4}, Nothing)))
            assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length(), 1)

            assertion.is_true(async_sync(fi.stop()))
        End Using
    End Sub

    <test>
    Private Shared Sub double_keys_helpers_preserve_caller_refs_on_failure_and_allow_null_ref()
        Dim r As New ref(Of Int64)(77L)
        assertion.is_false(async_sync(half_keycount(Function(ByVal o As ref(Of Int64)) As event_comb
                                                        Return event_comb.failed()
                                                    End Function,
                                                    r)))
        assertion.equal(+r, 77L)

        assertion.is_false(async_sync(half_keycount(Function(ByVal o As ref(Of Int64)) As event_comb
                                                        Return sync_async(Function() As Boolean
                                                                              o.set(100L)
                                                                              Return False
                                                                          End Function)
                                                    End Function,
                                                    r)))
        assertion.equal(+r, 77L)

        assertion.is_false(async_sync(half_keycount(Function(ByVal o As ref(Of Int64)) As event_comb
                                                        Return sync_async(Sub()
                                                                              o.set(-2L)
                                                                          End Sub)
                                                    End Function,
                                                    r)))
        assertion.equal(+r, 77L)

        assertion.is_true(async_sync(half_keycount(Function(ByVal o As ref(Of Int64)) As event_comb
                                                       Return sync_async(Sub()
                                                                             o.set(6L)
                                                                         End Sub)
                                                   End Function,
                                                   Nothing)))

        assertion.is_true(async_sync(half_keycount(Function(ByVal o As ref(Of Int64)) As event_comb
                                                       Return sync_async(Sub()
                                                                             o.set(7L)
                                                                         End Sub)
                                                   End Function,
                                                   r)))
        assertion.equal(+r, 3L)

        Dim selector As osi.root.delegates._do_val_ref(Of Byte(), Byte(), Boolean) =
            Function(ByVal i() As Byte, ByRef o() As Byte) As Boolean
                Return is_merged_key(i, byte_1, o)
            End Function
        Dim sentinel As vector(Of Byte()) = vector.of(Of Byte())(New Byte() {9})
        Dim list_r As New ref(Of vector(Of Byte()))(sentinel)
        assertion.is_false(async_sync(select_list(Function(ByVal o As ref(Of vector(Of Byte()))) As event_comb
                                                      Return event_comb.failed()
                                                  End Function,
                                                  selector,
                                                  list_r)))
        assertion.reference_equal(+list_r, sentinel)

        assertion.is_false(async_sync(select_list(Function(ByVal o As ref(Of vector(Of Byte()))) As event_comb
                                                      Return sync_async(Function() As Boolean
                                                                            o.set(vector.of(Of Byte())(merge_key(New Byte() {5}, byte_1)))
                                                                            Return False
                                                                        End Function)
                                                  End Function,
                                                  selector,
                                                  list_r)))
        assertion.reference_equal(+list_r, sentinel)

        assertion.is_false(async_sync(select_list(Function(ByVal o As ref(Of vector(Of Byte()))) As event_comb
                                                      Return sync_async(Sub()
                                                                            o.set(Nothing)
                                                                        End Sub)
                                                  End Function,
                                                  selector,
                                                  list_r)))
        assertion.reference_equal(+list_r, sentinel)

        Dim raw As vector(Of Byte()) = vector.of(merge_key(New Byte() {1, 2}, byte_1),
                                                 merge_key(New Byte() {3}, byte_0))
        assertion.is_true(async_sync(select_list(Function(ByVal o As ref(Of vector(Of Byte()))) As event_comb
                                                     Return sync_async(Sub()
                                                                           o.set(raw)
                                                                       End Sub)
                                                 End Function,
                                                 selector,
                                                 Nothing)))

        assertion.is_true(async_sync(select_list(Function(ByVal o As ref(Of vector(Of Byte()))) As event_comb
                                                     Return sync_async(Sub()
                                                                           o.set(raw)
                                                                       End Sub)
                                                 End Function,
                                                 selector,
                                                 list_r)))
        assertion.is_not_null(+list_r)
        assertion.equal((+list_r).size(), 1UI)
        assertion.array_equal((+list_r)(0UI), New Byte() {1, 2})
    End Sub

    <test>
    Private Shared Sub write_new_normalizes_null_value_to_empty_without_orphans()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_null_val_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim fi As New file_index(New controllable_index_kv(), dir)
            Try
                Dim key() As Byte = str_bytes("null_key")
                Dim ok As New ref(Of Boolean)(False)
                assertion.is_true(async_sync(fi.write_new(key, Nothing, ok)))
                assertion.is_true(+ok)
                ok.set(False)
                assertion.is_true(async_sync(fi.write_new_timestamp(key, 100L, ok)))
                assertion.is_true(+ok)

                Dim a As New ref(Of file_index.atom)()
                Dim found As New ref(Of Boolean)()
                assertion.is_true(async_sync(fi.seek(key, a, found)))
                If assertion.is_true(+found) AndAlso assertion.is_not_null(+a) Then
                    Dim read_out As New ref(Of Byte())()
                    assertion.is_true(async_sync(fi.read_existing(+a, read_out)))
                    assertion.is_not_null(+read_out)
                    assertion.equal(array_size(+read_out), uint32_0)

                    ok.set(False)
                    assertion.is_true(async_sync(fi.delete_existing(+a, ok)))
                    assertion.is_true(+ok)
                End If
                assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length, 0)
            Finally
                assertion.is_true(async_sync(fi.stop()))
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub delete_existing_stages_result_and_preserves_caller_ref_on_failure()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_delete_test_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim mock As New controllable_index_kv()
            Dim fi As New file_index(mock, dir)
            Dim key() As Byte = str_bytes("k")
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(fi.write_new(key, New Byte() {1, 2, 3}, ok)))
            assertion.is_true(+ok)
            assertion.is_true(async_sync(fi.write_new_timestamp(key, 100L, ok)))
            assertion.is_true(+ok)

            Dim a As New ref(Of file_index.atom)()
            Dim found As New ref(Of Boolean)()
            assertion.is_true(async_sync(fi.seek(key, a, found)))
            assertion.is_true(+found)
            assertion.is_not_null(+a)

            mock.fail_fn_delete = True
            ok.set(True)
            assertion.is_false(async_sync(fi.delete_existing(+a, ok)))
            assertion.is_true(+ok)
            ok.set(False)
            assertion.is_false(async_sync(fi.delete_existing(+a, ok)))
            assertion.is_false(+ok)

            mock.mutate_on_fail_fn_delete = True
            mock.mutate_fail_fn_delete_value = True
            ok.set(False)
            assertion.is_false(async_sync(fi.delete_existing(+a, ok)))
            assertion.is_false(+ok)
            mock.mutate_fail_fn_delete_value = False
            ok.set(True)
            assertion.is_false(async_sync(fi.delete_existing(+a, ok)))
            assertion.is_true(+ok)
            assertion.is_false(async_sync(fi.delete_existing(+a, Nothing)))
            mock.mutate_on_fail_fn_delete = False
            mock.fail_fn_delete = False

            mock.reject_fn_delete = True
            ok.set(True)
            assertion.is_true(async_sync(fi.delete_existing(+a, ok)))
            assertion.is_false(+ok)
            assertion.is_true(async_sync(fi.delete_existing(+a, Nothing)))
            assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length(), 1)
            mock.reject_fn_delete = False

            assertion.is_true(async_sync(fi.delete_existing(+a, Nothing)))
            assertion.equal(Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length(), 0)
            assertion.is_true(async_sync(fi.stop()))
        End Using
    End Sub

    <test>
    Private Shared Sub full_stages_result_on_failure_and_cancel()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_full_test_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim mock As New controllable_index_kv()
            Dim fi As New file_index(mock, dir)
            Try
                Dim r As New ref(Of Boolean)(True)
                mock.fail_full = True
                mock.mutate_on_fail_full = True
                mock.mutate_fail_full_value = False
                assertion.is_false(async_sync(fi.full(r)))
                assertion.is_true(+r)

                r.set(False)
                mock.mutate_fail_full_value = True
                assertion.is_false(async_sync(fi.full(r)))
                assertion.is_false(+r)
                assertion.is_false(async_sync(fi.full(Nothing)))
                mock.mutate_on_fail_full = False
                mock.fail_full = False

                mock.full_value = True
                For Each use_timeout As Boolean In {False, True}
                    For Each nested As Boolean In {False, True}
                        Dim started As New signal_event()
                        Dim allow As New signal_event()
                        Dim done As New signal_event()
                        mock.full_started = started
                        mock.allow_full = allow
                        mock.full_done = done
                        mock.full_wrap_nested = nested
                        mock.full_inner_ec = Nothing
                        r.set(False)
                        Dim ec As event_comb = fi.full(r)
                        Try
                            assert_begin(ec)
                            assertion.is_true(started.wait(5000))
                            If use_timeout Then
                                ec.cancellation_control.timeout(30)
                            Else
                                ec.cancel()
                            End If
                            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                            assertion.is_false(ec.end_result())
                            If Not nested Then
                                assertion.is_true(sleep_wait_until(Function() mock.full_inner_ec.end(), 1, 5000))
                                assertion.is_false(mock.full_inner_ec.end_result())
                                assertion.is_false(done.wait(50))
                            End If
                        Finally
                            allow.mark()
                            If nested Then
                                assertion.is_true(done.wait(5000))
                                sleep(20)
                            End If
                        End Try
                        assertion.is_false(+r)
                    Next
                Next
                mock.full_wrap_nested = False
                mock.allow_full = Nothing
                sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)

                mock.override_full_value = True
                mock.full_value = True
                assertion.is_true(async_sync(fi.full(r)))
                assertion.is_true(+r)
                mock.full_value = False
                assertion.is_true(async_sync(fi.full(r)))
                assertion.is_false(+r)
                assertion.is_true(async_sync(fi.full(Nothing)))
            Finally
                assertion.is_true(async_sync(fi.stop()))
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub capacity_clamps_to_max_int64_and_allows_null_result()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_cap_test_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim fi As New file_index(New controllable_index_kv(), dir)
            Try
                assertion.is_true(async_sync(fi.capacity(Nothing)))

                Dim ci_field As System.Reflection.FieldInfo =
                    GetType(file_index).GetField("ci", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
                Dim di_field As System.Reflection.FieldInfo =
                    GetType(capinfo).GetField("di", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
                assertion.is_not_null(ci_field)
                assertion.is_not_null(di_field)

                Dim ci_max As New capinfo(dir, CULng(max_int64))
                ci_field.SetValue(fi, ci_max)
                Dim cap As New ref(Of Int64)(-1L)
                assertion.is_true(async_sync(fi.capacity(cap)))
                assertion.is_true((+cap) = int64_0 OrElse (+cap) = max_int64)

                If Directory.Exists("/proc") Then
                    Dim proc_di As New DriveInfo("/proc")
                    If proc_di.TotalFreeSpace() = 0 Then
                        di_field.SetValue(ci_max, proc_di)
                        assertion.equal(ci_max.capacity(), CULng(max_int64) + uint64_1)
                        cap.set(-1L)
                        assertion.is_true(async_sync(fi.capacity(cap)))
                        assertion.equal(+cap, max_int64)
                    End If
                End If
            Finally
                assertion.is_true(async_sync(fi.stop()))
            End Try
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class file_index_atom_cancel_test
    <test>
    Private Shared Sub atom_ctor_forwards_cancel_and_timeout_in_both_steps()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_atom_cancel_", guid_str()))
        Directory.CreateDirectory(dir)
        Using defer.to(Sub()
                           If Directory.Exists(dir) Then
                               Directory.Delete(dir, True)
                           End If
                       End Sub)
            Dim mock As New file_index_seek_test.controllable_index_kv()
            Dim fi As New file_index(mock, dir)
            Try
                Dim kv As istrkeyvt = adapt(fi)
                Dim key() As Byte = str_bytes("k_atom")
                Dim ok As New ref(Of Boolean)()
                assertion.is_true(async_sync(kv.modify("k_atom", {1, 2, 3}, 456L, ok)))
                assertion.is_true(+ok)

                Dim sentinel_ref As New ref(Of file_index.atom)()
                assertion.is_true(async_sync(file_index.atom.ctor(fi, key, sentinel_ref)))
                assertion.is_not_null(+sentinel_ref)
                Dim sentinel_atom As file_index.atom = +sentinel_ref

                For Each step_prefix As Int32 In {0, 1}
                    For Each four_arg As Boolean In {True, False}
                        For Each use_timeout As Boolean In {False, True}
                            For Each nested As Boolean In {False, True}
                                Dim started As New signal_event()
                                Dim allow As New signal_event()
                                Dim done As New signal_event()
                                mock.gate_read_prefix = step_prefix
                                mock.read_started = started
                                mock.allow_read = allow
                                mock.read_done = done
                                mock.read_wrap_nested = nested
                                mock.read_inner_ec = Nothing
                                mock.fn_read_calls = 0

                                Dim out_a As New ref(Of file_index.atom)(sentinel_atom)
                                Dim out_found As New ref(Of Boolean)(False)
                                Dim ec As event_comb = If(four_arg,
                                                          file_index.atom.ctor(fi, key, out_a, out_found),
                                                          file_index.atom.ctor(fi, key, out_a))
                                Try
                                    assert_begin(ec)
                                    assertion.is_true(started.wait(5000))
                                    If use_timeout Then
                                        ec.cancellation_control.timeout(30)
                                    Else
                                        ec.cancel()
                                    End If
                                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                                    assertion.is_false(ec.end_result())
                                    If Not nested Then
                                        assertion.is_true(sleep_wait_until(Function() mock.read_inner_ec.end(), 1, 5000))
                                        assertion.is_false(mock.read_inner_ec.end_result())
                                        assertion.is_false(done.wait(50))
                                        If step_prefix = 0 Then
                                            assertion.equal(osi.root.lock.atomic.read(mock.fn_read_calls), 0)
                                        End If
                                    End If
                                Finally
                                    allow.mark()
                                    If nested Then
                                        assertion.is_true(done.wait(5000))
                                        sleep(20)
                                    End If
                                End Try
                                If step_prefix = 0 Then
                                    assertion.equal(osi.root.lock.atomic.read(mock.fn_read_calls), 0)
                                End If
                                assertion.reference_equal(+out_a, sentinel_atom)
                                assertion.is_false(+out_found)
                            Next
                        Next
                    Next
                Next

                mock.gate_read_prefix = -1
                mock.allow_read = Nothing
                mock.read_wrap_nested = False

                Dim ok_a As New ref(Of file_index.atom)()
                Dim ok_found As New ref(Of Boolean)()
                assertion.is_true(async_sync(file_index.atom.ctor(fi, key, ok_a, ok_found)))
                assertion.is_true(+ok_found)
                assertion.is_not_null(+ok_a)
                assertion.equal((+ok_a).timestamp, 456L)

                ok_a.clear()
                assertion.is_true(async_sync(file_index.atom.ctor(fi, key, ok_a)))
                assertion.is_not_null(+ok_a)
                assertion.equal((+ok_a).timestamp, 456L)
            Finally
                assertion.is_true(async_sync(fi.stop()))
            End Try
        End Using
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class file_index_ctor_cancel_test
    <test>
    Private Shared Sub ctor_and_create_reject_empty_dir_and_handle_cancel_without_handle_leak()
        Dim dir As String = Path.Combine(deploys.temp_folder, strcat("file_index_ctor_cancel_", guid_str()))
        Directory.CreateDirectory(dir)
        Dim sentinel_fi As New file_index(adapter.ikeyvalue2_ikeyvalue(adapter.isynckeyvalue2_ikeyvalue2(New memory2())), dir)
        Dim sentinel_kv As istrkeyvt = adapt(adapter.isynckeyvalue2_ikeyvalue2(New memory2()))
        Try
            For Each bad_dir As String In New String() {Nothing, String.Empty}
                Dim fi_bad As New ref(Of file_index)(sentinel_fi)
                assertion.is_false(async_sync(file_index.ctor(fi_bad, bad_dir)))
                assertion.reference_equal(+fi_bad, sentinel_fi)

                Dim kv_bad As New ref(Of istrkeyvt)(sentinel_kv)
                assertion.is_false(async_sync(file_index.ctor(kv_bad, bad_dir)))
                assertion.reference_equal(+kv_bad, sentinel_kv)
            Next

            Dim fi_null As New ref(Of file_index)(sentinel_fi)
            assertion.is_false(async_sync(file_index.create(Nothing, fi_null)))
            assertion.reference_equal(+fi_null, sentinel_fi)
            Dim kv_null As New ref(Of istrkeyvt)(sentinel_kv)
            assertion.is_false(async_sync(file_index.create(Nothing, kv_null)))
            assertion.reference_equal(+kv_null, sentinel_kv)

            Dim seed_kv As New ref(Of istrkeyvt)()
            assertion.is_true(async_sync(file_index.ctor(seed_kv, dir)))
            Dim ok As New ref(Of Boolean)()
            For i As Int32 = 0 To 15
                assertion.is_true(async_sync((+seed_kv).modify(strcat("k_", i), New Byte() {CByte(i), 7}, CLng(i + 1), ok)))
                assertion.is_true(+ok)
            Next
            assertion.is_true(async_sync((+seed_kv).stop()))

            Dim cfg As osi.service.argument.config = osi.service.argument.config.[default]()
            cfg.switcher_prefix = character.minus_sign

            For i As Int32 = 0 To 15
                Dim fi_r As New ref(Of file_index)(sentinel_fi)
                Dim fi_ec As event_comb = If((i And 1) = 0,
                                             file_index.ctor(fi_r, dir),
                                             file_index.create(New osi.service.argument.var(dir, cfg), fi_r))
                If i < 4 Then
                    fi_ec.cancel()
                    assert_begin(fi_ec)
                Else
                    assert_begin(fi_ec)
                    If (i Mod 3) = 0 Then
                        fi_ec.cancellation_control.timeout(1)
                    Else
                        fi_ec.cancel()
                    End If
                End If
                assertion.is_true(sleep_wait_until(Function() fi_ec.end(), 1, 5000))
                If i < 4 Then
                    assertion.is_false(fi_ec.end_result())
                End If
                If fi_ec.end_result() Then
                    assertion.is_false(Object.ReferenceEquals(+fi_r, sentinel_fi))
                    assertion.is_true(async_sync((+fi_r).stop()))
                Else
                    assertion.reference_equal(+fi_r, sentinel_fi)
                End If

                Dim kv_r As New ref(Of istrkeyvt)(sentinel_kv)
                Dim kv_ec As event_comb = If((i And 1) = 0,
                                             file_index.ctor(kv_r, dir),
                                             file_index.create(New osi.service.argument.var(dir, cfg), kv_r))
                If i < 4 Then
                    kv_ec.cancel()
                    assert_begin(kv_ec)
                Else
                    assert_begin(kv_ec)
                    If (i Mod 3) = 0 Then
                        kv_ec.cancellation_control.timeout(1)
                    Else
                        kv_ec.cancel()
                    End If
                End If
                assertion.is_true(sleep_wait_until(Function() kv_ec.end(), 1, 5000))
                If i < 4 Then
                    assertion.is_false(kv_ec.end_result())
                End If
                If kv_ec.end_result() Then
                    assertion.is_false(Object.ReferenceEquals(+kv_r, sentinel_kv))
                    assertion.is_true(async_sync((+kv_r).stop()))
                Else
                    assertion.reference_equal(+kv_r, sentinel_kv)
                End If
            Next

            ' Late cancel after successful ctor/create must keep the handed-off instance open.
            For Each use_create As Boolean In {False, True}
                Dim live_fi As New ref(Of file_index)()
                Dim ok_fi_ec As event_comb = If(use_create,
                                                file_index.create(New osi.service.argument.var(dir, cfg), live_fi),
                                                file_index.ctor(live_fi, dir))
                assertion.is_true(async_sync(ok_fi_ec))
                ok_fi_ec.cancel()
                Try
                    Dim kc As New ref(Of Int64)()
                    assertion.is_true(async_sync((+live_fi).keycount(kc)))
                    assertion.equal(+kc, 16L)
                Finally
                    assertion.is_true(async_sync((+live_fi).stop()))
                End Try

                Dim live_kv As New ref(Of istrkeyvt)()
                Dim ok_kv_ec As event_comb = If(use_create,
                                                file_index.create(New osi.service.argument.var(dir, cfg), live_kv),
                                                file_index.ctor(live_kv, dir))
                assertion.is_true(async_sync(ok_kv_ec))
                ok_kv_ec.cancel()
                Try
                    Dim kc As New ref(Of Int64)()
                    assertion.is_true(async_sync((+live_kv).keycount(kc)))
                    assertion.equal(+kc, 16L)
                Finally
                    assertion.is_true(async_sync((+live_kv).stop()))
                End Try
            Next
        Finally
            assertion.is_true(async_sync(sentinel_fi.stop()))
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
