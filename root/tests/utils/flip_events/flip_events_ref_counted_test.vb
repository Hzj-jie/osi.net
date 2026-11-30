
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class flip_events_ref_counted_test
    <test>
    Private Shared Sub manual_start()
        Dim to_high As UInt32 = 0
        Dim to_low As UInt32 = 0
        Dim f As flip_events.ref_counted_flip_event = flip_events.ref_counted()(flip_event.events.of(Sub()
                                                                                                         to_high += uint32_1
                                                                                                     End Sub,
                                                           Sub()
                                                               to_low += uint32_1
                                                           End Sub))
        f.ref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.ref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.unref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.unref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_1)
        f.ref()
        assertion.equal(to_high, uint32_2)
        assertion.equal(to_low, uint32_1)
        f.unref()
        assertion.equal(to_high, uint32_2)
        assertion.equal(to_low, uint32_2)
    End Sub

    <test>
    Private Shared Sub auto_start()
        Dim to_high As UInt32 = 0
        Dim to_low As UInt32 = 0
        Dim f As flip_events.ref_counted_flip_event = flip_events.ref_counted(1)(flip_event.events.of(Sub()
                                                                                                          to_high += uint32_1
                                                                                                      End Sub,
                                                            Sub()
                                                                to_low += uint32_1
                                                            End Sub))
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.ref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.ref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.unref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.unref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        f.unref()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_1)
        f.ref()
        assertion.equal(to_high, uint32_2)
        assertion.equal(to_low, uint32_1)
        f.unref()
        assertion.equal(to_high, uint32_2)
        assertion.equal(to_low, uint32_2)
    End Sub

    <test>
    Private Shared Sub concurrent_ref_unref_events_alternate_strictly()
        Dim state As Int32 = 0
        Dim high_count As Int32 = 0
        Dim low_count As Int32 = 0
        Dim f As flip_events.ref_counted_flip_event = flip_events.ref_counted()(flip_event.events.of(
            Sub()
                assertion.equal(state, 0)
                state = 1
                high_count += 1
            End Sub,
            Sub()
                assertion.equal(state, 1)
                state = 0
                low_count += 1
            End Sub))
        Const thread_count As Int32 = 4
        Const iterations As Int32 = 1000
        Dim threads(thread_count - 1) As Thread
        For i As Int32 = 0 To thread_count - 1
            threads(i) = New Thread(Sub()
                                        For j As Int32 = 0 To iterations - 1
                                            f.ref()
                                            f.unref()
                                        Next
                                    End Sub)
            threads(i).Start()
        Next
        For i As Int32 = 0 To thread_count - 1
            threads(i).Join()
        Next
        assertion.equal(state, 0)
        assertion.equal(high_count, low_count)
        assertion.more(high_count, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
