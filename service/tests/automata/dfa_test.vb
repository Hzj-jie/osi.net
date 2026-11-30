
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata

<test>
Public NotInheritable Class dfa_test
    <test>
    Private Shared Sub parse_handles_empty_out_of_range_and_resets_ended()
        Dim d As New dfa(Of Byte, _256, _byte_to_uint32, Object)()
        Dim mid As UInt32 = dfa(Of Byte, _256, _byte_to_uint32, Object).first_user_status
        assertion.is_true(d.insert(dfa(Of Byte, _256, _byte_to_uint32, Object).start_status, CByte(AscW("a"c)), mid))
        assertion.is_true(d.insert(mid, CByte(AscW("b"c)), dfa(Of Byte, _256, _byte_to_uint32, Object).end_status))

        Dim ended As Boolean = True
        assertion.equal(d.parse(New Byte(-1) {}, uint32_0, uint32_0, Nothing, ended), uint32_0)
        assertion.is_false(ended)

        ended = True
        assertion.equal(d.parse(New Byte() {CByte(AscW("a"c))}, CUInt(5), Nothing, ended), uint32_0)
        assertion.is_false(ended)

        ended = True
        assertion.equal(d.parse(New Byte() {CByte(AscW("a"c))}, Nothing, ended), uint32_1)
        assertion.is_false(ended)

        ended = False
        assertion.equal(d.parse(New Byte() {CByte(AscW("a"c)), CByte(AscW("b"c))}, Nothing, ended), CUInt(2))
        assertion.is_true(ended)
    End Sub

    Private Sub New()
    End Sub
End Class
