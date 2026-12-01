
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.configuration

<test>
Public NotInheritable Class rule_test
    Private NotInheritable Class recording_rule
        Inherits rule

        Public ReadOnly commands As New vector(Of pair(Of String, String))()
        Private ReadOnly mapping As New map(Of String, Func(Of String, Boolean))()

        Public Sub New()
            mapping("SET") = Function(ByVal s As String) As Boolean
                                 commands.emplace_back(pair.emplace_of("SET", s))
                                 Return True
                             End Function
        End Sub

        Protected Overrides Function command_mapping() As map(Of String, Func(Of String, Boolean))
            Return mapping
        End Function

        Protected Overrides Function [default](ByVal s As String, ByVal f As String) As Boolean
            commands.emplace_back(pair.emplace_of(f, s))
            Return True
        End Function
    End Class

    <test>
    Private Shared Sub parse_does_not_mutate_input_array()
        Dim lines() As String = {"   SET alpha   ",
                                 "   # indented comment   ",
                                 vbTab + "CUSTOM beta" + vbTab,
                                 "   ",
                                 "   NOARG   "}
        Dim expected() As String = DirectCast(lines.Clone(), String())
        Dim r As New recording_rule()
        assertion.is_true(r.parse(lines))
        assertion.array_equal(lines, expected)
        assertion.equal(r.commands.size(), CUInt(3))
        assertion.equal(r.commands(0), pair.emplace_of("SET", "alpha"))
        assertion.equal(r.commands(1), pair.emplace_of("CUSTOM", "beta"))
        assertion.equal(r.commands(2), pair.emplace_of("NOARG", DirectCast(Nothing, String)))
    End Sub

    <test>
    Private Shared Sub parse_file_detects_direct_and_mutual_circular_includes()
        Dim dir As String = Path.Combine(deploys.temp_folder, guid_str())
        Dim sub_dir As String = Path.Combine(dir, "sub")
        Directory.CreateDirectory(sub_dir)
        Try
            Dim self_file As String = Path.Combine(dir, "self.rule")
            File.WriteAllLines(self_file, New String() {"SET before", "INCLUDE self.rule"})
            Dim r_self As New recording_rule()
            assertion.is_false(r_self.parse_file(self_file))
            assertion.equal(r_self.commands.size(), CUInt(1))

            Dim a_file As String = Path.Combine(dir, "a.rule")
            Dim b_file As String = Path.Combine(sub_dir, "b.rule")
            File.WriteAllLines(a_file, New String() {"SET from_a", "INCLUDE sub/b.rule"})
            File.WriteAllLines(b_file, New String() {"SET from_b", "INCLUDE ../a.rule"})
            Dim r_mutual As New recording_rule()
            assertion.is_false(r_mutual.parse_file(a_file))
            assertion.equal(r_mutual.commands.size(), CUInt(2))
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub parse_file_allows_non_circular_diamond_includes()
        Dim dir As String = Path.Combine(deploys.temp_folder, guid_str())
        Directory.CreateDirectory(dir)
        Try
            Dim root_file As String = Path.Combine(dir, "root.rule")
            Dim left_file As String = Path.Combine(dir, "left.rule")
            Dim right_file As String = Path.Combine(dir, "right.rule")
            Dim shared_file As String = Path.Combine(dir, "shared.rule")
            File.WriteAllLines(root_file, New String() {"INCLUDE left.rule", "INCLUDE right.rule"})
            File.WriteAllLines(left_file, New String() {"SET left", "INCLUDE shared.rule"})
            File.WriteAllLines(right_file, New String() {"SET right", "INCLUDE shared.rule"})
            File.WriteAllLines(shared_file, New String() {"SET shared"})

            Dim r As New recording_rule()
            assertion.is_true(r.parse_file(root_file))
            assertion.equal(r.commands.size(), CUInt(4))
            assertion.equal(r.commands(0), pair.emplace_of("SET", "left"))
            assertion.equal(r.commands(1), pair.emplace_of("SET", "shared"))
            assertion.equal(r.commands(2), pair.emplace_of("SET", "right"))
            assertion.equal(r.commands(3), pair.emplace_of("SET", "shared"))
        Finally
            If Directory.Exists(dir) Then
                Directory.Delete(dir, True)
            End If
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
