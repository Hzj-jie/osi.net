
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class event_comb_flip_event_test
    <test>
    Private Shared Sub repeat_when_high_with_stoppable_event_comb()
        Dim c As New atomic_int()
        Dim e As event_comb = New event_comb(Function() As Boolean
                                                 c.increment()
                                                 Return goto_end()
                                             End Function)
        Dim f As flip_events.manual_flip_event = e.repeat_when_high(flip_events.manual())
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return (+c) > 0
                                                 End Function,
                                           100))
        f.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() As Boolean
                                                    Return (+c) > 0
                                                End Function,
                                          1000))
        f.raise_to_low()
        sleep(20)
        Dim now As Int32 = +c
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return (+c) <> now
                                                 End Function,
                                           100))
    End Sub

    <test>
    Private Shared Sub repeat_when_high_with_non_stoppable_event_comb()
        Dim c As New atomic_int()
        Dim e As event_comb = New event_comb(Function() As Boolean
                                                 c.increment()
                                                 Return waitfor_yield()
                                             End Function)
        Dim f As flip_events.manual_flip_event = e.repeat_when_high(flip_events.manual())
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return (+c) > 0
                                                 End Function,
                                           100))
        f.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() As Boolean
                                                    Return (+c) > 0
                                                End Function,
                                          1000))
        f.raise_to_low()
        sleep(20)
        Dim now As Int32 = +c
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return (+c) <> now
                                                 End Function,
                                           100))
    End Sub

    <test>
    Private Shared Sub cancel_stops_repeat_when_high_for_manual_and_timeout_flip_events()
        Dim cm As New atomic_int()
        Dim em As New event_comb(Function() As Boolean
                                     cm.increment()
                                     Return waitfor_yield()
                                 End Function)
        Dim fm As flip_events.manual_flip_event = em.repeat_when_high(flip_events.manual())
        assertion.is_false(fm.is_cancelled())
        fm.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() (+cm) > 0, 1000))
        fm.cancel()
        assertion.is_true(fm.is_cancelled())
        sleep(50)
        Dim after_manual_cancel As Int32 = +cm
        assertion.is_false(lazy_sleep_wait_until(Function() (+cm) <> after_manual_cancel, 100))
        fm.raise_to_high()
        assertion.is_false(lazy_sleep_wait_until(Function() (+cm) <> after_manual_cancel, 100))
        fm.raise_to_low()

        Dim ct As New atomic_int()
        Dim et As New event_comb(Function() As Boolean
                                     ct.increment()
                                     Return waitfor_yield()
                                 End Function)
        Dim ft As osi.root.event.flip_event = et.repeat_when_high(flip_events.timeout(1000UI))
        assertion.is_false(ft.is_cancelled())
        assertion.is_true(lazy_sleep_wait_until(Function() (+ct) > 0, 1000))
        Using assertion.timelimited_operation(0, 500)
            ft.cancel()
            assertion.is_true(ft.is_cancelled())
            sleep(50)
            Dim after_timeout_cancel As Int32 = +ct
            assertion.is_false(lazy_sleep_wait_until(Function() (+ct) <> after_timeout_cancel, 100))
        End Using

        ' Pre-cancelled flip_event returned by factory must also terminate immediately.
        Dim cp As New atomic_int()
        Dim ep As New event_comb(Function() As Boolean
                                     cp.increment()
                                     Return waitfor_yield()
                                 End Function)
        Dim fp As flip_events.manual_flip_event = ep.repeat_when_high(
            Function(ByVal ev As osi.root.event.flip_event.events) As flip_events.manual_flip_event
                Dim m As New flip_events.manual_flip_event(ev)
                m.raise_to_high()
                m.cancel()
                Return m
            End Function)
        assertion.is_true(fp.is_cancelled())
        sleep(50)
        Dim after_pre_cancel As Int32 = +cp
        assertion.is_false(lazy_sleep_wait_until(Function() (+cp) <> after_pre_cancel, 100))

        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub repeated_raise_to_high_and_multiple_cycles_do_not_leak()
        Dim c As New atomic_int()
        Dim e As New event_comb(Function() As Boolean
                                    c.increment()
                                    Return waitfor_yield()
                                End Function)
        Dim f As flip_events.manual_flip_event = e.repeat_when_high(flip_events.manual())
        f.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() (+c) > 0, 1000))
        f.raise_to_high()
        Dim before_second As Int32 = +c
        assertion.is_true(lazy_sleep_wait_until(Function() (+c) > before_second, 1000))
        f.raise_to_low()
        sleep(50)
        Dim after_first_stop As Int32 = +c
        assertion.is_false(lazy_sleep_wait_until(Function() (+c) <> after_first_stop, 100))

        f.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() (+c) > after_first_stop, 1000))
        f.raise_to_low()
        sleep(50)
        Dim after_second_stop As Int32 = +c
        assertion.is_false(lazy_sleep_wait_until(Function() (+c) <> after_second_stop, 100))
    End Sub

    Private Sub New()
    End Sub
End Class
