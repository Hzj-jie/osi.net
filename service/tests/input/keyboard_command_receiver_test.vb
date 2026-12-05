
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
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

<test>
Public NotInheritable Class status_receiver_cancel_test
    Private NotInheritable Class blocking_status_receiver
        Inherits status_receiver(Of keyboard_status)

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Sub New()
            MyBase.New(New keyboard_status())
        End Sub

        Protected Overrides Function handle(ByVal c As osi.service.input.[case], ByRef ec As event_comb) As Boolean
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            ec = ie
            Return True
        End Function
    End Class

    <test>
    Private Shared Sub receive_forwards_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim r As New blocking_status_receiver()
            Dim ec As event_comb = r.receive(keyboard_press_case(ConsoleKey.A))
            Try
                assert_begin(ec)
                assertion.is_true(r.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+r.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+r.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+r.inner_ec).end_result())
                End If
            Finally
                r.gate.mark()
                If Not (+r.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+r.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class keyboard_command_receiver_cancel_test
    <test>
    Private Shared Sub raise_events_forwards_cancel_and_timeout_and_skips_later_stages()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim r As New keyboard_command_receiver()
            Dim started As New signal_event()
            Dim gate As New signal_event()
            Dim inner_ec As New ref(Of event_comb)()
            Dim alt_runs As Int32 = 0
            Dim ctrl_alt_runs As Int32 = 0
            Dim command_runs As Int32 = 0
            AddHandler r.ctrl_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                           Dim ie As New event_comb(Function() As Boolean
                                                                        started.mark()
                                                                        Return waitfor(gate) AndAlso goto_next()
                                                                    End Function,
                                                                    Function() As Boolean
                                                                        Return goto_end()
                                                                    End Function)
                                           inner_ec.set(ie)
                                           ec = ie
                                       End Sub
            AddHandler r.alt_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                          alt_runs += 1
                                      End Sub
            AddHandler r.ctrl_alt_command, Sub(ByVal kc As Int32, ByRef ec As event_comb)
                                               ctrl_alt_runs += 1
                                           End Sub
            AddHandler r.command, Sub(ByVal kc As Int32, ByVal ctrl As Boolean, ByVal alt As Boolean, ByRef ec As event_comb)
                                      command_runs += 1
                                  End Sub

            assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.ctrl))))
            assertion.is_true(async_sync(r.receive(keyboard_down_case(constants.keyboard.alt))))
            Dim ec_press As event_comb = r.receive(keyboard_press_case(ConsoleKey.C))
            Try
                assert_begin(ec_press)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec_press.cancellation_control.timeout(30)
                Else
                    ec_press.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec_press.end(), 1, 2000)) Then
                    assertion.is_false(ec_press.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+inner_ec).end_result())
                End If
                assertion.equal(alt_runs, 0)
                assertion.equal(ctrl_alt_runs, 0)
                assertion.equal(command_runs, 0)
            Finally
                gate.mark()
                If Not (+inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                End If
                assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.alt))))
                assertion.is_true(async_sync(r.receive(keyboard_up_case(constants.keyboard.ctrl))))
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
