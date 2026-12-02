
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils

'public for test purpose only
Public Class agent_status
    Public Event down_action(ByVal c As [case])
    Public Event up_action(ByVal c As [case])
    Public Event press_action(ByVal c As [case])
    Public Event issue(ByVal c As [case])
    Private ReadOnly is_down As [set](Of Int32)
    Private ReadOnly mode As mode

    Public Sub New(ByVal mode As mode)
        Me.mode = mode
        Me.is_down = New [set](Of Int32)()
    End Sub

    Private Function new_case(ByVal a As action, ByVal code As Int32) As [case]
        If mode = mode.keyboard Then
            Return keyboard_case(a, code)
        End If
        Return New [case](mode, a, int32_bytes(code))
    End Function

    Public Sub new_status(ByVal ParamArray inputs() As Int32)
        up_to(inputs)
        down_to(inputs)
    End Sub

    Public Sub down_to(ByVal ParamArray inputs() As Int32)
        For i As Int32 = 0 To array_size_i(inputs) - 1
            If is_down.find(inputs(i)) = is_down.end() Then
                assert(is_down.insert(inputs(i)) <> is_down.end())
                Dim c2 As [case] = new_case(action.down, inputs(i))
                RaiseEvent issue(c2)
                RaiseEvent down_action(c2)
            End If

            Dim c As [case] = new_case(action.press, inputs(i))
            RaiseEvent issue(c)
            RaiseEvent press_action(c)
        Next
    End Sub

    Public Sub up_to(ByVal ParamArray inputs() As Int32)
        Dim it As [set](Of Int32).iterator = Nothing
        Dim es As New vector(Of Int32)()
        it = is_down.begin()
        While it <> is_down.end()
            If Not inputs.has(+it) Then
                Dim c As [case] = new_case(action.up, +it)
                RaiseEvent issue(c)
                RaiseEvent up_action(c)
                es.emplace_back(+it)
            End If
            it += 1
        End While
        Dim i As UInt32 = uint32_0
        While i < es.size()
            assert(is_down.erase(es(i)))
            i += uint32_1
        End While
    End Sub
End Class
