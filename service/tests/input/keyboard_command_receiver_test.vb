
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.input

<test>
Public NotInheritable Class keyboard_command_receiver_test
    <test>
    Private Shared Sub dispatches_ctrl_alt_ctrl_alt_and_command_events()
        Dim r As New keyboard_command_receiver()
        Dim events As New vector(Of String)()
        AddHandler r.ctrl_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                       events.emplace_back("ctrl:" + kc.ToString())
                                   End Sub
        AddHandler r.alt_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                      events.emplace_back("alt:" + kc.ToString())
                                  End Sub
        AddHandler r.ctrl_alt_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                           events.emplace_back("ctrl_alt:" + kc.ToString())
                                       End Sub
        AddHandler r.command, Sub(ByVal kc As Int32, ByVal ctrl As Boolean, ByVal alt As Boolean, ByRef ec As event_comb)
                                  events.emplace_back("cmd:" + kc.ToString() + ":" + ctrl.ToString() + ":" + alt.ToString())
                              End Sub

        ' Plain key press without Ctrl or Alt is ignored.
        assertion.is_true(async_sync(r.receive(keyboard_down_case(ConsoleKey.A))))
        assertion.is_false(async_sync(r.receive(keyboard_press_case(ConsoleKey.A))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(ConsoleKey.A))))
        assertion.is_true(events.empty())

        ' Ctrl+A
        assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.ctrl))))
        assertion.is_true(async_sync(r.receive(keyboard_down_case(ConsoleKey.A))))
        assertion.is_true(async_sync(r.receive(keyboard_press_case(ConsoleKey.A))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(ConsoleKey.A))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.ctrl))))
        assertion.equal(events.size(), uint32_2)
        assertion.equal(events(0), "ctrl:" + CInt(ConsoleKey.A).ToString())
        assertion.equal(events(1), "cmd:" + CInt(ConsoleKey.A).ToString() + ":True:False")
        events.clear()

        ' Alt+B
        assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.alt))))
        assertion.is_true(async_sync(r.receive(keyboard_press_case(ConsoleKey.B))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.alt))))
        assertion.equal(events.size(), uint32_2)
        assertion.equal(events(0), "alt:" + CInt(ConsoleKey.B).ToString())
        assertion.equal(events(1), "cmd:" + CInt(ConsoleKey.B).ToString() + ":False:True")
        events.clear()

        ' Ctrl+Alt+C
        assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.ctrl))))
        assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.alt))))
        assertion.is_true(async_sync(r.receive(keyboard_press_case(ConsoleKey.C))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.alt))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.ctrl))))
        assertion.equal(events.size(), CUInt(4))
        assertion.equal(events(0), "ctrl:" + CInt(ConsoleKey.C).ToString())
        assertion.equal(events(1), "alt:" + CInt(ConsoleKey.C).ToString())
        assertion.equal(events(2), "ctrl_alt:" + CInt(ConsoleKey.C).ToString())
        assertion.equal(events(3), "cmd:" + CInt(ConsoleKey.C).ToString() + ":True:True")
    End Sub

    <test>
    Private Shared Sub async_handler_does_not_leak_ec_to_later_stages()
        Dim r As New keyboard_command_receiver()
        Dim ctrl_async_runs As Int32 = 0
        Dim command_runs As Int32 = 0
        AddHandler r.ctrl_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                       ec = New event_comb(Function() As Boolean
                                                               ctrl_async_runs += 1
                                                               Return goto_end()
                                                           End Function)
                                   End Sub
        AddHandler r.command, Sub(ByVal kc As Int32, ByVal ctrl As Boolean, ByVal alt As Boolean, ByRef ec As event_comb)
                                  assertion.is_null(ec)
                                  command_runs += 1
                              End Sub

        assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.ctrl))))
        assertion.is_true(async_sync(r.receive(keyboard_press_case(ConsoleKey.X))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.ctrl))))
        assertion.equal(ctrl_async_runs, 1)
        assertion.equal(command_runs, 1)
    End Sub

    <test>
    Private Shared Sub failing_async_handler_aborts_later_stages()
        Dim r As New keyboard_command_receiver()
        Dim command_runs As Int32 = 0
        AddHandler r.ctrl_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                       ec = New event_comb(Function() As Boolean
                                                               Return False
                                                           End Function)
                                   End Sub
        AddHandler r.command, Sub(ByVal kc As Int32, ByVal ctrl As Boolean, ByVal alt As Boolean, ByRef ec As event_comb)
                                  command_runs += 1
                              End Sub

        assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.ctrl))))
        assertion.is_false(async_sync(r.receive(keyboard_press_case(ConsoleKey.Y))))
        assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.ctrl))))
        assertion.equal(command_runs, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
