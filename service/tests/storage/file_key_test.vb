
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.envs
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

        Dim tmp_file As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Try
            Dim payload() As Byte = {1, 2, 3, 4, 5}
            Dim write_ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(_localfile.write_file(tmp_file, payload, write_ok, False)))
            assertion.is_true(+write_ok)
            assertion.is_true(async_sync(_localfile.read_file(tmp_file, read_out)))
            assertion.array_equal(+read_out, payload)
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
End Class
