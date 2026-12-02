
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.input
Imports input_case = osi.service.input.case
Imports utt_case = osi.root.utt.case

Public Class text_line_receiver_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New text_line_receiver_case(), 64)
    End Sub

    Private Shared Function is_modifier_press(ByVal ic As input_case) As Boolean
        Dim kc As Int32 = 0
        assertion.is_true(ic.keyboard_code(kc))
        Return ic.action = action.press AndAlso
               (kc = constants.keyboard.shift OrElse
                kc = constants.keyboard.caps_lock OrElse
                kc = constants.keyboard.num_lock OrElse
                kc = constants.keyboard.ctrl OrElse
                kc = constants.keyboard.alt)
    End Function

    Private Shared Sub send_key(ByVal r As text_line_receiver, ByVal k As ConsoleKey)
        assertion.is_true(async_sync(r.receive(keyboard_down_case(k))))
        assertion.is_true(async_sync(r.receive(keyboard_press_case(k))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(k))))
    End Sub

    Private Shared Sub send_string(ByVal r As text_line_receiver, ByVal s As String)
        Dim v As vector(Of input_case) = Nothing
        If assertion.is_true(s.keyboard_case(v)) AndAlso
           assertion.is_not_null(v) AndAlso
           assertion.is_false(v.empty()) Then
            For j As UInt32 = 0 To v.size() - uint32_1
                assertion.equal(async_sync(r.receive(v(j))), Not is_modifier_press(v(j)))
            Next
        End If
    End Sub

    Private Class text_line_receiver_case
        Inherits utt_case

        Private ReadOnly r As text_line_receiver
        Private s As String
        Private received_count As Int32

        Public Sub New()
            r = New text_line_receiver()
            AddHandler r.line, AddressOf line
        End Sub

        Private Sub line(ByVal s As String, ByRef ec As event_comb)
            assertion.equal(Me.s, s)
            assertion.is_null(ec)
            received_count += 1
        End Sub

        Public Overrides Function run() As Boolean
            received_count = 0
            s = rnd_ascii_display_chars(rnd_int(10, 100))
            send_string(r, s)
            assertion.equal(received_count, 0)
            send_key(r, ConsoleKey.Enter)
            assertion.equal(received_count, 1)
            Return True
        End Function
    End Class

    <test>
    Public NotInheritable Class backspace_test
        <test>
        Private Shared Sub backspace_on_empty_and_non_empty()
            Dim r As New text_line_receiver()
            Dim lines As New vector(Of String)()
            AddHandler r.line, Sub(ByVal s As String, ByRef ec As event_comb)
                                   lines.emplace_back(s)
                               End Sub

            send_key(r, ConsoleKey.Backspace)
            send_key(r, ConsoleKey.Enter)
            assertion.equal(lines.size(), uint32_1)
            assertion.equal(lines(0), "")

            send_string(r, "abc")
            send_key(r, ConsoleKey.Backspace)
            send_string(r, "d")
            send_key(r, ConsoleKey.Enter)
            assertion.equal(lines.size(), uint32_2)
            assertion.equal(lines(1), "abd")

            send_string(r, "x")
            send_key(r, ConsoleKey.Backspace)
            send_key(r, ConsoleKey.Backspace)
            send_key(r, ConsoleKey.Enter)
            assertion.equal(lines.size(), CUInt(3))
            assertion.equal(lines(2), "")
        End Sub

        Private Sub New()
        End Sub
    End Class
End Class

<test>
Public NotInheritable Class agent_status_keyboard_test
    <test>
    Private Shared Sub keyboard_mode_emits_uint16_cases_for_receivers()
        Dim st As New agent_status(mode.keyboard)
        Dim emitted As New vector(Of input_case)()
        Dim downs As Int32 = 0
        Dim presses As Int32 = 0
        Dim ups As Int32 = 0
        AddHandler st.issue, Sub(ByVal c As input_case)
                                 emitted.emplace_back(c)
                             End Sub
        AddHandler st.down_action, Sub(ByVal c As input_case)
                                       downs += 1
                                   End Sub
        AddHandler st.press_action, Sub(ByVal c As input_case)
                                        presses += 1
                                    End Sub
        AddHandler st.up_action, Sub(ByVal c As input_case)
                                     ups += 1
                                 End Sub

        st.new_status(CInt(ConsoleKey.A))
        st.new_status(CInt(ConsoleKey.A))
        st.new_status()
        st.new_status(constants.keyboard.shift, CInt(ConsoleKey.B))
        st.new_status()
        st.new_status(CInt(ConsoleKey.Enter))
        st.new_status()

        assertion.equal(downs, 4)
        assertion.equal(presses, 5)
        assertion.equal(ups, 4)
        assertion.equal(emitted.size(), CUInt(13))

        Dim cr As New char_receiver()
        Dim chars As New vector(Of Char)()
        AddHandler cr.character, Sub(ByVal ch As Char, ByRef ec As event_comb)
                                     chars.emplace_back(ch)
                                 End Sub
        Dim tlr As New text_line_receiver()
        Dim lines As New vector(Of String)()
        AddHandler tlr.line, Sub(ByVal s As String, ByRef ec As event_comb)
                                 lines.emplace_back(s)
                             End Sub

        Dim i As UInt32 = uint32_0
        While i < emitted.size()
            Dim c As input_case = emitted(i)
            assertion.is_true(c.valid_keyboard_case())
            assertion.equal(array_size(c.meta), sizeof_uint16)
            Dim kc As Int32 = 0
            assertion.is_true(c.keyboard_code(kc))
            Dim is_shift_press As Boolean = (c.action = action.press AndAlso kc = constants.keyboard.shift)
            assertion.equal(async_sync(tlr.receive(c)), Not is_shift_press)
            If kc <> CInt(ConsoleKey.Enter) Then
                assertion.equal(async_sync(cr.receive(c)), Not is_shift_press)
            End If
            i += uint32_1
        End While

        If assertion.equal(chars.size(), CUInt(3)) Then
            assertion.equal(chars(0), "a"c)
            assertion.equal(chars(1), "a"c)
            assertion.equal(chars(2), "B"c)
        End If
        If assertion.equal(lines.size(), uint32_1) Then
            assertion.equal(lines(0), "aaB")
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
