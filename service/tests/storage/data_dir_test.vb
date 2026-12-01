
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

<test>
Public NotInheritable Class data_dir_test
    <test>
    Private Shared Sub temp_subdir_with_and_without_trailing_separator()
        Dim temp_root As String = Path.Combine(Path.GetTempPath(), strcat("osi_data_dir_test_", guid_str()))
        Try
            Dim d1 As New data_dir(temp_root)
            assertion.is_true(d1.valid())
            assertion.equal(d1.base_directory(), temp_root)
            Dim fp1 As String = d1.fullpath("a/b")
            assertion.equal(fp1, Path.Combine(temp_root, "a/b"))
            assertion.equal(d1.relative_path(fp1), "a/b")

            Dim sep As String = Convert.ToString(Path.DirectorySeparatorChar)
            Dim d2 As New data_dir(strcat(temp_root, sep))
            assertion.is_true(d2.valid())
            assertion.equal(d2.base_directory(), temp_root)
            Dim fp2 As String = d2.fullpath("a/b")
            assertion.equal(fp2, Path.Combine(temp_root, "a/b"))
            assertion.equal(d2.relative_path(fp2), "a/b")

            Dim d3 As New data_dir(strcat(temp_root, sep, sep))
            assertion.is_true(d3.valid())
            assertion.equal(d3.base_directory(), temp_root)

            Dim sample_file As String = d1.fullpath("sample.txt")
            File.WriteAllText(sample_file, "hello")
            assertion.is_true(File.Exists(sample_file))
            assertion.is_true(d1.clear())
            assertion.is_true(Directory.Exists(temp_root))
            assertion.is_false(File.Exists(sample_file))
        Finally
            If Directory.Exists(temp_root) Then
                Directory.Delete(temp_root, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub filesystem_root_preserves_separator_and_relative_path()
        Dim root As String = Path.GetPathRoot(Environment.CurrentDirectory)
        Dim d As New data_dir(root)
        assertion.is_true(d.valid())
        assertion.equal(d.base_directory(), root)
        Dim fp As String = d.fullpath("foo/bar")
        assertion.equal(fp, Path.Combine(root, "foo/bar"))
        assertion.equal(d.relative_path(fp), "foo/bar")
    End Sub

    Private Sub New()
    End Sub
End Class
