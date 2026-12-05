
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

Public NotInheritable Class file_key_test
    Inherits temp_drive_istrkeyvt_case

    Private NotInheritable Class should_use_low_res_timestamp
        Inherits _boolean

        Protected Overrides Function at() As Boolean
            Return vmware_virtual_machine
        End Function
    End Class

    Public Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Sub New()
        MyBase.New(New default_istrkeyvt_case(Of should_use_low_res_timestamp)())
    End Sub

    Protected Overrides Function create_valid_istrkeyvt() As istrkeyvt
        Return file_key.ctor(data_dir)
    End Function
End Class

Public NotInheritable Class file_key_specified_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(New file_key_test(New default_istrkeyvt_case2()))
    End Sub
End Class

<test>
Public NotInheritable Class localfile_test
    <test>
    Private Shared Sub missing_file_and_dir_fail_cleanly()
        Dim missing_path As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Dim read_out As New ref(Of Byte())()
        assertion.is_false(async_sync(_localfile.read_file(missing_path, read_out)))

        Dim dir_size As New ref(Of Int64)()
        assertion.is_false(async_sync(_localfile.directory_size(missing_path, dir_size)))

        Dim ts As New ref(Of Int64)(123456L)
        assertion.is_false(async_sync(_localfile.get_timestamp(missing_path, ts)))
        assertion.equal(+ts, 123456L)

        Dim tmp_file As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Try
            Dim payload() As Byte = {1, 2, 3, 4, 5}
            Dim write_ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(_localfile.write_file(tmp_file, payload, write_ok, False)))
            assertion.is_true(+write_ok)
            assertion.is_true(async_sync(_localfile.read_file(tmp_file, read_out)))
            assertion.array_equal(+read_out, payload)
            assertion.is_true(async_sync(_localfile.get_timestamp(tmp_file, ts)))
            assertion.equal(+ts, File.GetLastWriteTimeUtc(tmp_file).to_timestamp())
        Finally
            If File.Exists(tmp_file) Then
                File.Delete(tmp_file)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub file_key_seek_checks_existing_and_missing()
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim fk As istrkeyvt = file_key.ctor(tmp_dir)
            Dim exists As New ref(Of Boolean)()
            assertion.is_true(async_sync(fk.seek("k1", exists)))
            assertion.is_false(+exists)

            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(fk.unique_write("k1", New Byte() {1, 2, 3}, 100, ok)))
            assertion.is_true(+ok)

            assertion.is_true(async_sync(fk.seek("k1", exists)))
            assertion.is_true(+exists)

            assertion.is_true(async_sync(fk.delete("k1", ok)))
            assertion.is_true(+ok)

            assertion.is_true(async_sync(fk.seek("k1", exists)))
            assertion.is_false(+exists)
        Finally
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub empty_file_and_zero_byte_value_return_non_null_empty_array()
        Dim tmp_file As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim write_ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(_localfile.write_file(tmp_file, New Byte() {}, write_ok, False)))
            assertion.is_true(+write_ok)

            Dim read_out As New ref(Of Byte())()
            assertion.is_true(async_sync(_localfile.read_file(tmp_file, read_out)))
            assertion.is_not_null(+read_out)
            assertion.equal(array_size(+read_out), uint32_0)

            Dim raw_fk As New file_key(tmp_dir)
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(raw_fk.write_new(str_bytes("empty_key"), New Byte() {}, ok)))
            assertion.is_true(+ok)

            Dim fk As istrkeyvt = file_key.ctor(tmp_dir)
            Dim val As New ref(Of Byte())()
            Dim ts As New ref(Of Int64)()
            assertion.is_true(async_sync(fk.read("empty_key", val, ts)))
            assertion.is_not_null(+val)
            assertion.equal(array_size(+val), uint32_0)
            assertion.more_or_equal(+ts, 0)

            Dim missing_val As New ref(Of Byte())()
            Dim missing_ts As New ref(Of Int64)()
            assertion.is_true(async_sync(fk.read("missing_key", missing_val, missing_ts)))
            assertion.is_null(+missing_val)
            assertion.equal(+missing_ts, npos)
        Finally
            If File.Exists(tmp_file) Then
                File.Delete(tmp_file)
            End If
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub write_file_and_file_key_normalize_null_value_to_empty()
        Dim tmp_file As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim write_ok As New ref(Of Boolean)(False)
            assertion.is_true(async_sync(_localfile.write_file(tmp_file, Nothing, write_ok, False)))
            assertion.is_true(+write_ok)
            assertion.equal((New FileInfo(tmp_file)).Length(), 0L)

            Dim read_out As New ref(Of Byte())()
            assertion.is_true(async_sync(_localfile.read_file(tmp_file, read_out)))
            assertion.is_not_null(+read_out)
            assertion.equal(array_size(+read_out), uint32_0)

            write_ok.set(False)
            assertion.is_true(async_sync(_localfile.write_file(tmp_file, New Byte() {1, 2, 3}, write_ok, False)))
            assertion.is_true(+write_ok)
            write_ok.set(False)
            assertion.is_true(async_sync(_localfile.write_file(tmp_file, Nothing, write_ok, True)))
            assertion.is_true(+write_ok)
            read_out.clear()
            assertion.is_true(async_sync(_localfile.read_file(tmp_file, read_out)))
            assertion.array_equal(+read_out, New Byte() {1, 2, 3})

            Dim raw_fk As New file_key(tmp_dir)
            Dim ok As New ref(Of Boolean)(False)
            Dim null_key() As Byte = str_bytes("null_key")
            assertion.is_true(async_sync(raw_fk.write_new(null_key, Nothing, ok)))
            assertion.is_true(+ok)

            Dim key_path As New ref(Of String)()
            Dim exists As New ref(Of Boolean)()
            assertion.is_true(async_sync(raw_fk.seek(null_key, key_path, exists)))
            assertion.is_true(+exists)
            read_out.clear()
            assertion.is_true(async_sync(raw_fk.read_existing(+key_path, read_out)))
            assertion.is_not_null(+read_out)
            assertion.equal(array_size(+read_out), uint32_0)

            ok.set(False)
            assertion.is_true(async_sync(raw_fk.append_existing(+key_path, Nothing, ok)))
            assertion.is_true(+ok)
            read_out.clear()
            assertion.is_true(async_sync(raw_fk.read_existing(+key_path, read_out)))
            assertion.is_not_null(+read_out)
            assertion.equal(array_size(+read_out), uint32_0)

            Dim nonempty_key() As Byte = str_bytes("nonempty_key")
            ok.set(False)
            assertion.is_true(async_sync(raw_fk.write_new(nonempty_key, New Byte() {4, 5}, ok)))
            assertion.is_true(+ok)
            assertion.is_true(async_sync(raw_fk.seek(nonempty_key, key_path, exists)))
            assertion.is_true(+exists)
            ok.set(False)
            assertion.is_true(async_sync(raw_fk.append_existing(+key_path, Nothing, ok)))
            assertion.is_true(+ok)
            read_out.clear()
            assertion.is_true(async_sync(raw_fk.read_existing(+key_path, read_out)))
            assertion.array_equal(+read_out, New Byte() {4, 5})
        Finally
            If File.Exists(tmp_file) Then
                File.Delete(tmp_file)
            End If
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub file_exists_async_stages_output_ref()
        Dim tmp_file As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Dim missing_file As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Try
            File.WriteAllText(tmp_file, "x")
            Dim exists As New ref(Of Boolean)(False)
            assertion.is_true(async_sync(_localfile.file_exists(tmp_file, exists)))
            assertion.is_true(+exists)

            assertion.is_true(async_sync(_localfile.file_exists(missing_file, exists)))
            assertion.is_false(+exists)

            assertion.is_true(async_sync(_localfile.file_exists(tmp_file, Nothing)))
            assertion.is_true(async_sync(_localfile.file_exists(missing_file, Nothing)))

            Dim cancelled_refs As New System.Collections.Generic.List(Of ref(Of Boolean))()
            For i As Int32 = 0 To 19
                Dim r As New ref(Of Boolean)(False)
                Dim ec As event_comb = _localfile.file_exists(tmp_file, r)
                assert_begin(ec)
                ec.cancellation_control.cancel()
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5))) Then
                    If Not ec.end_result() Then
                        assertion.is_false(+r)
                        cancelled_refs.Add(r)
                    End If
                End If
            Next
            sleep(50)
            For Each r As ref(Of Boolean) In cancelled_refs
                assertion.is_false(+r)
            Next
        Finally
            If File.Exists(tmp_file) Then
                File.Delete(tmp_file)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub file_key_seek_and_writes_stage_output_refs()
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim fk As New file_key(tmp_dir)
            Dim k_exist() As Byte = str_bytes("exist")
            Dim k_missing() As Byte = str_bytes("missing")
            Dim k_dir() As Byte = str_bytes("dir_conflict")

            Dim ok As New ref(Of Boolean)(False)
            assertion.is_true(async_sync(fk.write_new(k_exist, New Byte() {1, 2, 3}, ok)))
            assertion.is_true(+ok)
            ok.set(False)
            assertion.is_true(async_sync(fk.write_new_timestamp(k_exist, 1000L, ok)))
            assertion.is_true(+ok)

            Dim path_ref As New ref(Of String)("sentinel")
            Dim exists_ref As New ref(Of Boolean)(False)
            assertion.is_true(async_sync(fk.seek(k_exist, path_ref, exists_ref)))
            assertion.is_true(+exists_ref)
            assertion.is_false((+path_ref).null_or_empty())
            assertion.not_equal(+path_ref, "sentinel")

            assertion.is_true(async_sync(fk.seek(k_missing, path_ref, exists_ref)))
            assertion.is_false(+exists_ref)
            assertion.is_false((+path_ref).null_or_empty())

            assertion.is_true(async_sync(fk.seek(k_exist, Nothing, Nothing)))
            assertion.is_true(async_sync(fk.write_new(str_bytes("null_ref_key"), New Byte() {4}, Nothing)))
            assertion.is_true(async_sync(fk.write_new_timestamp(str_bytes("null_ref_key"), 2000L, Nothing)))

            Dim conflict_path As New ref(Of String)()
            assertion.is_true(async_sync(fk.seek(k_dir, conflict_path, exists_ref)))
            Directory.CreateDirectory(+conflict_path)
            ok.set(True)
            assertion.is_false(async_sync(fk.write_new(k_dir, New Byte() {9}, ok)))
            assertion.is_true(+ok)

            ok.set(True)
            assertion.is_true(async_sync(fk.write_new_timestamp(k_missing, 1000L, ok)))
            assertion.is_false(+ok)

            Dim cancelled_seek As New System.Collections.Generic.List(Of System.Tuple(Of ref(Of String), ref(Of Boolean)))()
            Dim cancelled_bools As New System.Collections.Generic.List(Of ref(Of Boolean))()
            For i As Int32 = 0 To 19
                Dim sp As New ref(Of String)("sentinel")
                Dim se As New ref(Of Boolean)(False)
                Dim sec As event_comb = fk.seek(k_exist, sp, se)
                assert_begin(sec)
                sec.cancellation_control.cancel()
                If assertion.is_true(sleep_wait_until(Function() sec.end(), 1, seconds_to_milliseconds(5))) Then
                    If Not sec.end_result() Then
                        assertion.equal(+sp, "sentinel")
                        assertion.is_false(+se)
                        cancelled_seek.Add(System.Tuple.Create(sp, se))
                    Else
                        assertion.not_equal(+sp, "sentinel")
                        assertion.is_true(+se)
                    End If
                End If

                Dim wr As New ref(Of Boolean)(False)
                Dim wec As event_comb = fk.write_new(str_bytes(strcat("cw_", i)), New Byte() {CByte(i)}, wr)
                assert_begin(wec)
                wec.cancellation_control.cancel()
                If assertion.is_true(sleep_wait_until(Function() wec.end(), 1, seconds_to_milliseconds(5))) Then
                    If Not wec.end_result() Then
                        assertion.is_false(+wr)
                        cancelled_bools.Add(wr)
                    End If
                End If

                Dim tr As New ref(Of Boolean)(False)
                Dim tec As event_comb = fk.write_new_timestamp(k_exist, 3000L + i, tr)
                assert_begin(tec)
                tec.cancellation_control.cancel()
                If assertion.is_true(sleep_wait_until(Function() tec.end(), 1, seconds_to_milliseconds(5))) Then
                    If Not tec.end_result() Then
                        assertion.is_false(+tr)
                        cancelled_bools.Add(tr)
                    End If
                End If
            Next
            sleep(50)
            For Each pair_ref As System.Tuple(Of ref(Of String), ref(Of Boolean)) In cancelled_seek
                assertion.equal(+pair_ref.Item1, "sentinel")
                assertion.is_false(+pair_ref.Item2)
            Next
            For Each br As ref(Of Boolean) In cancelled_bools
                assertion.is_false(+br)
            Next
        Finally
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
    End Sub
End Class

<test>
Public NotInheritable Class localfile_cancel_test
    Private Shared Function can_open_exclusive(ByVal p As String) As Boolean
        Try
            Using fs As FileStream = File.Open(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
                GC.KeepAlive(fs)
            End Using
            Return True
        Catch ex As IOException
            Return False
        End Try
    End Function

    <test>
    Private Shared Sub write_file_and_read_file_release_handle_and_preserve_sentinel_on_cancel_or_timeout()
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, strcat("lf_cancel_", guid_str()))
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim payload(1024 * 1024 - 1) As Byte
            payload(0) = 11
            payload(payload.Length - 1) = 22
            Dim src_file As String = Path.Combine(tmp_dir, "src.bin")
            Dim init_ok As New ref(Of Boolean)(False)
            assertion.is_true(async_sync(_localfile.write_file(src_file, payload, init_ok, False)))
            assertion.is_true(+init_ok)

            Dim read_back As New ref(Of Byte())()
            assertion.is_true(async_sync(_localfile.read_file(src_file, read_back)))
            assertion.equal(array_size(+read_back), array_size(payload))

            For Each use_timeout As Boolean In New Boolean() {False, True}
                For i As Int32 = 0 To 3
                    Dim dst_file As String = Path.Combine(tmp_dir, strcat("w_", use_timeout, "_", i, ".bin"))
                    Dim wok As New ref(Of Boolean)(False)
                    Dim wec As event_comb = _localfile.write_file(dst_file, payload, wok, False)
                    assert_begin(wec)
                    If use_timeout Then
                        wec.cancellation_control.timeout(1)
                    Else
                        wec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() wec.end(), 1, 5000))
                    If Not wec.end_result() Then
                        assertion.is_false(+wok)
                    End If
                    If File.Exists(dst_file) Then
                        assertion.is_true(sleep_wait_until(Function() can_open_exclusive(dst_file), 5, 2000))
                        File.Delete(dst_file)
                    End If

                    Dim sentinel() As Byte = {99}
                    Dim rref As New ref(Of Byte())(sentinel)
                    Dim rec As event_comb = _localfile.read_file(src_file, rref)
                    assert_begin(rec)
                    If use_timeout Then
                        rec.cancellation_control.timeout(1)
                    Else
                        rec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() rec.end(), 1, 5000))
                    If Not rec.end_result() Then
                        assertion.reference_equal(+rref, sentinel)
                    End If
                    assertion.is_true(sleep_wait_until(Function() can_open_exclusive(src_file), 5, 2000))
                Next
            Next
        Finally
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class file_key_capacity_clamp_test
    <test>
    Private Shared Sub capacity_clamps_to_max_int64_and_allows_null_result()
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, strcat("fk_cap_", guid_str()))
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim fk As New file_key(tmp_dir)
            assertion.is_true(async_sync(fk.capacity(Nothing)))

            Dim ci_field As System.Reflection.FieldInfo =
                GetType(file_key).GetField("ci", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
            Dim di_field As System.Reflection.FieldInfo =
                GetType(capinfo).GetField("di", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
            assertion.is_not_null(ci_field)
            assertion.is_not_null(di_field)

            Dim ci_max As New capinfo(tmp_dir, CULng(max_int64))
            ci_field.SetValue(fk, ci_max)
            Dim cap As New ref(Of Int64)(-1L)
            assertion.is_true(async_sync(fk.capacity(cap)))
            assertion.is_true((+cap) = int64_0 OrElse (+cap) = max_int64)

            If Directory.Exists("/proc") Then
                Dim proc_di As New DriveInfo("/proc")
                If proc_di.TotalFreeSpace() = 0 Then
                    di_field.SetValue(ci_max, proc_di)
                    assertion.equal(ci_max.capacity(), CULng(max_int64) + uint64_1)
                    cap.set(-1L)
                    assertion.is_true(async_sync(fk.capacity(cap)))
                    assertion.equal(+cap, max_int64)
                End If
            End If
        Finally
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class file_key_read_cancel_test
    <test>
    Private Shared Sub empty_keycount_list_and_seek_handle_cancel_and_timeout()
        Dim tmp_dir As String = Path.Combine(osi.root.utils.deploys.temp_folder, strcat("fk_rcancel_", guid_str()))
        Directory.CreateDirectory(tmp_dir)
        Try
            Dim fk As New file_key(tmp_dir)
            Dim ok As New ref(Of Boolean)()
            For i As Int32 = 0 To 63
                assertion.is_true(async_sync(fk.write_new(str_bytes(strcat("k_", i)), New Byte() {CByte(i)}, ok)))
                assertion.is_true(+ok)
            Next

            Dim sentinel_list As New osi.root.formation.vector(Of Byte())()
            Dim target_key() As Byte = str_bytes("k_0")
            For i As Int32 = 0 To 23
                Dim er As New ref(Of Boolean)(True)
                Dim e_ec As event_comb = fk.empty(er)
                Dim kr As New ref(Of Int64)(-11L)
                Dim k_ec As event_comb = fk.keycount(kr)
                Dim lr As New ref(Of osi.root.formation.vector(Of Byte()))(sentinel_list)
                Dim l_ec As event_comb = fk.list(lr)
                Dim sp As New ref(Of String)("sentinel-path")
                Dim sf As New ref(Of Boolean)(False)
                Dim s_ec As event_comb = fk.seek(target_key, sp, sf)

                If i < 4 Then
                    e_ec.cancel()
                    k_ec.cancel()
                    l_ec.cancel()
                    s_ec.cancel()
                    assert_begin(e_ec)
                    assert_begin(k_ec)
                    assert_begin(l_ec)
                    assert_begin(s_ec)
                Else
                    assert_begin(e_ec)
                    assert_begin(k_ec)
                    assert_begin(l_ec)
                    assert_begin(s_ec)
                    If (i And 1) = 0 Then
                        e_ec.cancel()
                        k_ec.cancel()
                        l_ec.cancel()
                        s_ec.cancel()
                    Else
                        e_ec.cancellation_control.timeout(1)
                        k_ec.cancellation_control.timeout(1)
                        l_ec.cancellation_control.timeout(1)
                        s_ec.cancellation_control.timeout(1)
                    End If
                End If

                assertion.is_true(sleep_wait_until(Function() e_ec.end() AndAlso
                                                              k_ec.end() AndAlso
                                                              l_ec.end() AndAlso
                                                              s_ec.end(),
                                                   1,
                                                   5000))
                If i < 4 Then
                    assertion.is_false(e_ec.end_result())
                    assertion.is_false(k_ec.end_result())
                    assertion.is_false(l_ec.end_result())
                    assertion.is_false(s_ec.end_result())
                End If
                If Not e_ec.end_result() Then
                    assertion.is_true(+er)
                Else
                    assertion.is_false(+er)
                End If
                If Not k_ec.end_result() Then
                    assertion.equal(+kr, -11L)
                Else
                    assertion.equal(+kr, 64L)
                End If
                If Not l_ec.end_result() Then
                    assertion.reference_equal(+lr, sentinel_list)
                Else
                    assertion.equal((+lr).size(), 64UI)
                End If
                If Not s_ec.end_result() Then
                    assertion.equal(+sp, "sentinel-path")
                    assertion.is_false(+sf)
                Else
                    assertion.is_true(+sf)
                    assertion.is_false((+sp).null_or_empty())
                End If
            Next

            Dim er_ok As New ref(Of Boolean)(True)
            Dim kr_ok As New ref(Of Int64)(-1L)
            Dim lr_ok As New ref(Of osi.root.formation.vector(Of Byte()))()
            Dim sp_ok As New ref(Of String)()
            Dim sf_ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(fk.empty(er_ok)))
            assertion.is_false(+er_ok)
            assertion.is_true(async_sync(fk.keycount(kr_ok)))
            assertion.equal(+kr_ok, 64L)
            assertion.is_true(async_sync(fk.list(lr_ok)))
            assertion.equal((+lr_ok).size(), 64UI)
            assertion.is_true(async_sync(fk.seek(target_key, sp_ok, sf_ok)))
            assertion.is_true(+sf_ok)
            assertion.is_false((+sp_ok).null_or_empty())
        Finally
            If Directory.Exists(tmp_dir) Then
                Directory.Delete(tmp_dir, True)
            End If
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
