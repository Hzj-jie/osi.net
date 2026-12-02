
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.output
Imports output_case = osi.service.output.case

<test>
Public NotInheritable Class text_agent_test
    <test>
    Private Shared Sub text_case_extractors_check_action()
        Dim s As String = Nothing
        Dim x As UInt32 = 0
        Dim y As UInt32 = 0
        Dim r As Byte = 0
        Dim g As Byte = 0
        Dim b As Byte = 0
        Dim a As Byte = 0

        Dim out_c As output_case = text_output_case("hello")
        assertion.is_true(out_c.valid_text_case())
        assertion.is_true(out_c.text(s))
        assertion.equal(s, "hello")
        assertion.is_false(out_c.error_text(s))
        assertion.is_false(out_c.cursor_position(x, y))
        assertion.is_false(out_c.foreground_color(r, g, b, a))
        assertion.is_false(out_c.background_color(r, g, b, a))

        Dim err_c As output_case = text_error_output_case("boom")
        assertion.is_true(err_c.valid_text_case())
        assertion.is_false(err_c.text(s))
        assertion.is_true(err_c.error_text(s))
        assertion.equal(s, "boom")
        assertion.is_false(err_c.cursor_position(x, y))
        assertion.is_false(err_c.foreground_color(r, g, b, a))
        assertion.is_false(err_c.background_color(r, g, b, a))

        Dim pos_c As output_case = text_cursor_position_case(12, 34)
        assertion.is_true(pos_c.valid_text_case())
        assertion.is_false(pos_c.text(s))
        assertion.is_false(pos_c.error_text(s))
        assertion.is_true(pos_c.cursor_position(x, y))
        assertion.equal(x, CUInt(12))
        assertion.equal(y, CUInt(34))
        assertion.is_false(pos_c.foreground_color(r, g, b, a))
        assertion.is_false(pos_c.background_color(r, g, b, a))

        Dim fg_c As output_case = text_change_foreground_color_case(10, 20, 30, 40)
        assertion.is_true(fg_c.valid_text_case())
        assertion.is_false(fg_c.text(s))
        assertion.is_false(fg_c.error_text(s))
        assertion.is_false(fg_c.cursor_position(x, y))
        assertion.is_true(fg_c.foreground_color(r, g, b, a))
        assertion.equal(r, CByte(10))
        assertion.equal(g, CByte(20))
        assertion.equal(b, CByte(30))
        assertion.equal(a, CByte(40))
        assertion.is_false(fg_c.background_color(r, g, b, a))

        Dim bg_c As output_case = text_change_background_color_case(50, 60, 70, 80)
        assertion.is_true(bg_c.valid_text_case())
        assertion.is_false(bg_c.text(s))
        assertion.is_false(bg_c.error_text(s))
        assertion.is_false(bg_c.cursor_position(x, y))
        assertion.is_false(bg_c.foreground_color(r, g, b, a))
        assertion.is_true(bg_c.background_color(r, g, b, a))
        assertion.equal(r, CByte(50))
        assertion.equal(g, CByte(60))
        assertion.equal(b, CByte(70))
        assertion.equal(a, CByte(80))

        Dim null_c As output_case = Nothing
        assertion.is_false(null_c.valid_text_case())
        assertion.is_false(null_c.text(s))
        assertion.is_false(null_c.error_text(s))
        assertion.is_false(null_c.cursor_position(x, y))
        assertion.is_false(null_c.foreground_color(r, g, b, a))
        assertion.is_false(null_c.background_color(r, g, b, a))

        Dim invalid_c As New output_case(mode.signal, action.exit, Nothing)
        assertion.is_false(invalid_c.valid_text_case())
        assertion.is_false(invalid_c.text(s))
        assertion.is_false(invalid_c.error_text(s))
        Dim cr As New console_receiver()
        assertion.is_false(async_sync(cr.receive(invalid_c)))
        assertion.is_false(async_sync(cr.receive(Nothing)))
    End Sub

    <test>
    Private Shared Sub text_agent_emits_expected_cases()
        Dim agent As New text_agent()
        Dim delivered As New vector(Of output_case)()
        AddHandler agent.deliver, Sub(ByVal c As output_case, ByRef failed As Boolean)
                                      delivered.emplace_back(c)
                                  End Sub

        agent.output("stdout line")
        agent.error_output("stderr line")
        agent.cursor_position(3, 5)
        agent.change_foreground_color(1, 2, 3, 4)
        agent.change_background_color(5, 6, 7, 8)

        assertion.equal(delivered.size(), CUInt(5))
        Dim s As String = Nothing
        assertion.is_true(delivered(0).text(s))
        assertion.equal(s, "stdout line")
        assertion.is_true(delivered(1).error_text(s))
        assertion.equal(s, "stderr line")
        Dim x As UInt32 = 0
        Dim y As UInt32 = 0
        assertion.is_true(delivered(2).cursor_position(x, y))
        assertion.equal(x, CUInt(3))
        assertion.equal(y, CUInt(5))
        Dim r As Byte = 0
        Dim g As Byte = 0
        Dim b As Byte = 0
        Dim a As Byte = 0
        assertion.is_true(delivered(3).foreground_color(r, g, b, a))
        assertion.equal(r, CByte(1))
        assertion.equal(g, CByte(2))
        assertion.equal(b, CByte(3))
        assertion.equal(a, CByte(4))
        assertion.is_true(delivered(4).background_color(r, g, b, a))
        assertion.equal(r, CByte(5))
        assertion.equal(g, CByte(6))
        assertion.equal(b, CByte(7))
        assertion.equal(a, CByte(8))
    End Sub

    <test>
    Private Shared Sub bytes_serializer_round_trip_and_truncated_stream()
        Dim samples() As output_case = {
            text_output_case("hello"),
            text_error_output_case("boom"),
            text_cursor_position_case(12, 34),
            text_change_foreground_color_case(10, 20, 30, 40),
            text_change_background_color_case(50, 60, 70, 80),
            New output_case(mode.signal, action.exit, New Byte() {}),
            New output_case(mode.void, action.void, Nothing)
        }
        For Each sample As output_case In samples
            Dim encoded() As Byte = bytes_serializer.to_bytes(sample)
            Dim decoded As output_case = Nothing
            assertion.is_true(bytes_serializer.from_bytes(encoded, decoded))
            If assertion.is_not_null(decoded) Then
                assertion.equal(decoded.mode, sample.mode)
                assertion.equal(decoded.action, sample.action)
                If isemptyarray(sample.meta) Then
                    assertion.is_true(isemptyarray(decoded.meta))
                Else
                    assertion.array_equal(decoded.meta, sample.meta)
                End If
            End If
        Next

        Dim full() As Byte = bytes_serializer.to_bytes(text_output_case("hello"))
        Dim truncated(full.Length() - 2) As Byte
        arrays.copy(truncated, full, CUInt(truncated.Length()))
        Dim keep As output_case = text_output_case("keep")
        Dim out_c As output_case = keep
        assertion.is_false(bytes_serializer.from_bytes(truncated, out_c))
        assertion.reference_equal(out_c, keep)
    End Sub

    Private Sub New()
    End Sub
End Class
