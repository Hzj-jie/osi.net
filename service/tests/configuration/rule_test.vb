
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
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

    Private Sub New()
    End Sub
End Class
