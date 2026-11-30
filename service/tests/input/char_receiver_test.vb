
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
