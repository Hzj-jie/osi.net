
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Text
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.resource

<test>
Public NotInheritable Class file_resource_test
    <test>
    Private Shared Sub nested_relative_path()
        Dim root_name As String = strcat("file_resource_test_", guid_str())
        Dim root_dir As String = Path.Combine(application_directory, root_name)
        Dim nested_dir As String = Path.Combine(root_dir, "sub")
        Dim rel_path As String = Path.Combine(root_name, "sub", "sample.txt")
        Dim full_path As String = Path.Combine(nested_dir, "sample.txt")
        Dim content As String = strcat("line1", Environment.NewLine, "line2")

        Try
            Directory.CreateDirectory(nested_dir)
            File.WriteAllText(full_path, content, Encoding.UTF8)

            assertion.equal(+file_resource.text(rel_path), content)
            assertion.array_equal(+file_resource.lines(rel_path), New String() {"line1", "line2"})
            assertion.array_equal(+file_resource.bytes(rel_path), File.ReadAllBytes(full_path))
        Finally
            If Directory.Exists(root_dir) Then
                Directory.Delete(root_dir, True)
            End If
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
