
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
End Class
