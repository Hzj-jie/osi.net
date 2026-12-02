
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.input
Imports input_case = osi.service.input.case
Imports utt_case = osi.root.utt.case

Public Class char_receiver_test
    Inherits utt_case

    Private ReadOnly r As char_receiver
    Private c As Char
    Private received_count As Int32

    Public Sub New()
        r = New char_receiver()
        AddHandler r.character, AddressOf receive_character
    End Sub

    Private Sub receive_character(ByVal c As Char, ByRef ec As event_comb)
        assertion.equal(Me.c, c)
        assertion.is_null(ec)
        received_count += 1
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

    Public Overrides Function run() As Boolean
        received_count = 0
        Dim expected_count As Int32 = 0
        For i As Int32 = character.ascii_lower_bound To character.ascii_upper_bound
            c = Convert.ToChar(i)
            If Not Char.IsControl(c) Then
                Dim v As vector(Of input_case) = Nothing
                If assertion.is_true(c.keyboard_case(v)) AndAlso
                   assertion.is_not_null(v) AndAlso
                   assertion.is_false(v.empty()) Then
                    expected_count += 1
                    For j As UInt32 = 0 To v.size() - uint32_1
                        assertion.equal(async_sync(r.receive(v(j))), Not is_modifier_press(v(j)))
                    Next
                    assertion.equal(received_count, expected_count)
                End If
            End If
        Next
        assertion.more(expected_count, 0)
        assertion.equal(received_count, expected_count)
        Return True
    End Function
End Class

<attributes.test>
Public NotInheritable Class input_case_serializer_test
    <attributes.test>
    Private Shared Sub bytes_serializer_round_trip_and_truncated_stream()
        Dim samples() As input_case = {
            keyboard_down_case(ConsoleKey.A),
            New input_case(mode.keyboard, action.press, New Byte() {1, 2, 3, 4}),
            New input_case(mode.keyboard, action.up, New Byte() {}),
            New input_case(mode.void, action.void, Nothing)
        }
        For Each sample As input_case In samples
            Dim encoded() As Byte = bytes_serializer.to_bytes(sample)
            Dim decoded As input_case = Nothing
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

        Dim full() As Byte = bytes_serializer.to_bytes(keyboard_down_case(ConsoleKey.A))
        Dim truncated(full.Length() - 2) As Byte
        arrays.copy(truncated, full, CUInt(truncated.Length()))
        Dim keep As input_case = keyboard_up_case(ConsoleKey.Z)
        Dim out_c As input_case = keep
        assertion.is_false(bytes_serializer.from_bytes(truncated, out_c))
        assertion.reference_equal(out_c, keep)
    End Sub

    <attributes.test>
    Private Shared Sub keyboard_code_and_keyboard_case_preserve_outputs_on_failure()
        Dim kc As Int32 = 999
        assertion.is_false((New input_case(mode.keyboard, action.down, New Byte() {65})).keyboard_code(kc))
        assertion.equal(kc, 999)
        assertion.is_false((New input_case(mode.keyboard, action.down, New Byte() {65, 0, 99})).keyboard_code(kc))
        assertion.equal(kc, 999)

        Dim sentinel_case As input_case = keyboard_up_case(ConsoleKey.Z)
        Dim sentinel_vec As New vector(Of input_case)()
        sentinel_vec.emplace_back(sentinel_case)
        Dim out_vec As vector(Of input_case) = sentinel_vec

        assertion.is_false(ChrW(1).keyboard_case(out_vec))
        assertion.reference_equal(out_vec, sentinel_vec)
        assertion.equal(out_vec.size(), uint32_1)
        assertion.reference_equal(out_vec(0), sentinel_case)

        assertion.is_false(("a" & ChrW(1)).keyboard_case(out_vec))
        assertion.reference_equal(out_vec, sentinel_vec)
        assertion.equal(out_vec.size(), uint32_1)
        assertion.reference_equal(out_vec(0), sentinel_case)
    End Sub

    Private Sub New()
    End Sub
End Class
