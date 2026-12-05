
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.interpreter.primitive

Namespace primitive
    Public MustInherit Class exportable_test(Of T As {exportable, IComparable(Of T)})
        Inherits [case]

        Protected MustOverride Function create() As T

        Public NotOverridable Overrides Function run() As Boolean
            For i As UInt32 = 0 To 65535
                Dim x As T = create()
                assert(Not x Is Nothing)
                Dim b() As Byte = Nothing
                assertion.is_true(x.export(b))
                Dim y As T = create()
                Dim p As UInt32 = 0
                assertion.is_true(y.import(b, p))
                assertion.equal(p, array_size(b))
                assertion.equal(x, y)
                Dim s As String = Nothing
                assertion.is_true(x.export(s))
                y = create()
                assertion.is_true(DirectCast(y, exportable).import(s))
                assertion.equal(x, y)
            Next
            Return True
        End Function
    End Class

    <test>
    Public NotInheritable Class exportable_import_test
        <test>
        Private Shared Sub import_rejects_empty_whitespace_and_comment_only_strings()
            Dim e As exportable = New osi.service.interpreter.primitive.instructions.[push]()
            Dim sim As exportable = New simulator()
            For Each s As String In {Nothing,
                                     "",
                                     "   ",
                                     vbTab & vbCrLf,
                                     "## comment",
                                     "## comment" & vbLf & "   ",
                                     "## comment" & vbCrLf & "   "}
                assertion.is_false(e.import(s))
                assertion.is_false(sim.import(s))
            Next
            assertion.is_true(e.import("## comment" & vbLf & "push"))
        End Sub

        <test>
        Private Shared Sub import_preserves_line_breaks_when_stripping_inline_comments()
            Dim push_inst As exportable = New osi.service.interpreter.primitive.instructions.[push]()
            assertion.is_true(push_inst.import("push## eof"))

            For Each code As String In {
                "push## comment" & vbLf & "stop",
                "push## comment" & vbCrLf & "stop",
                "push## eof",
                "push## c1" & vbLf & "## c2" & vbLf & "stop",
                "push## c1" & vbCrLf & "## c2" & vbCrLf & "stop## eof"
            }
                Dim sim As New simulator()
                If assertion.is_true(DirectCast(sim, exportable).import(code), code) Then
                    sim.execute()
                    assertion.is_false(sim.halt(), code)
                End If
            Next
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
