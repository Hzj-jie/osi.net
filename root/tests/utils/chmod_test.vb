
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

Public NotInheritable Class chmod_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.disable_not_on_windows("embedded test binary is Windows PE .exe")
        ' TODO: Enable chmod execution test on Linux when native Unix file permissions are integrated in modern .NET.
        If os.is_nix Then
            Dim file_name As String = Path.Combine(osi.root.utils.deploys.temp_folder,
                                     strcat(guid_str(),
                                            filesystem.extension_prefix,
                                            filesystem.extensions.executable_file))
            If assertion.is_true(chmod_test_exe.sync_export(file_name)) AndAlso
               assertion.is_true(File.Exists(file_name)) AndAlso
               assertion.is_true(chmod_exe(file_name)) Then
                Dim p As New shell_less_process()
                Dim s1 As String = guid_str()
                Dim s2 As String = guid_str()
                p.start_info().FileName() = file_name
                p.start_info().Arguments() = strcat(s1, character.blank, s2)
                Dim ex As Exception = Nothing
                assertion.is_true(p.start(ex))
                assertion.is_null(ex, If(ex Is Nothing, Nothing, ex.Message()))
                p.wait_for_exit()
                ' the output contains an \r\n
                assertion.equal(p.stdout_str(),
                             strcat(s1, newline.incode(), s2, newline.incode()))
                p.dispose()
            End If
        End If
        Return True
    End Function
End Class

<test>
Public NotInheritable Class chmod_exe_test
    <test>
    Private Shared Sub chmod_exe_keeps_owner_writable()
        If Not os.is_nix Then
            Return
        End If
        Dim file_name As String = Path.Combine(osi.root.utils.deploys.temp_folder, guid_str())
        Try
            File.WriteAllText(file_name, "v1")
            assertion.is_true(chmod_exe(file_name))
#If NET8_0_OR_GREATER Then
            If Not OperatingSystem.IsWindows() Then
                assertion.equal(File.GetUnixFileMode(file_name),
                                UnixFileMode.UserRead Or UnixFileMode.UserWrite Or UnixFileMode.UserExecute)
            End If
#End If
            File.WriteAllText(file_name, "v2")
            assertion.equal(File.ReadAllText(file_name), "v2")
        Finally
            If File.Exists(file_name) Then
                File.Delete(file_name)
            End If
        End Try
    End Sub
End Class
