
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
        Dim c As UInt32 = 0
        Dim e As event_comb = New event_comb(Function() As Boolean
                                                 c += uint32_1
                                                 Return goto_end()
                                             End Function)
        Dim f As flip_events.manual_flip_event = e.repeat_when_high(flip_events.manual())
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return c > uint32_0
                                                 End Function,
                                           100))
        f.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() As Boolean
                                                    Return c > uint32_0
                                                End Function,
                                          1000))
        f.raise_to_low()
        Dim now As UInt32 = c
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return c <> now
                                                 End Function,
                                           100))
    End Sub

    <test>
    Private Shared Sub repeat_when_high_with_non_stoppable_event_comb()
        Dim c As UInt32 = 0
        Dim e As event_comb = New event_comb(Function() As Boolean
                                                 c += uint32_1
                                                 Return waitfor_yield()
                                             End Function)
        Dim f As flip_events.manual_flip_event = e.repeat_when_high(flip_events.manual())
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return c > uint32_0
                                                 End Function,
                                           100))
        f.raise_to_high()
        assertion.is_true(lazy_sleep_wait_until(Function() As Boolean
                                                    Return c > uint32_0
                                                End Function,
                                          1000))
        f.raise_to_low()
        Dim now As UInt32 = c
        assertion.is_false(lazy_sleep_wait_until(Function() As Boolean
                                                     Return c <> now
                                                 End Function,
                                           100))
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
