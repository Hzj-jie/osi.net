
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class flip_events_combiner_test
    <test>
    Private Shared Sub run()
        Dim to_high As UInt32 = 0
        Dim to_low As UInt32 = 0
        Dim f As flip_events.combiner_flip_event = flip_events.combiner()(flip_event.events.of(Sub()
                                                                                                   to_high += uint32_1
                                                                                               End Sub,
                                                        Sub()
                                                            to_low += uint32_1
                                                        End Sub))
        Dim m1 As flip_events.manual_flip_event = Nothing
        Dim m2 As flip_events.manual_flip_event = Nothing
        m1 = f.attach(flip_events.manual())
        m2 = f.attach(flip_events.manual())

        m1.raise_to_high()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        m2.raise_to_high()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        m1.raise_to_low()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        m2.raise_to_low()
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_1)

        m1.raise_to_high()
        assertion.equal(to_high, uint32_2)
        assertion.equal(to_low, uint32_1)
        m1.raise_to_low()
        assertion.equal(to_high, uint32_2)
        assertion.equal(to_low, uint32_2)
        m2.raise_to_high()
        assertion.equal(to_high, uint32_3)
        assertion.equal(to_low, uint32_2)
        m2.raise_to_low()
        assertion.equal(to_high, uint32_3)
        assertion.equal(to_low, uint32_3)
    End Sub

    <test>
    Private Shared Sub cancel_cancels_children_and_late_attachments()
        Dim to_high As UInt32 = 0
        Dim to_low As UInt32 = 0
        Dim m1_cancelled As UInt32 = 0
        Dim t1_cancelled As UInt32 = 0
        Dim f As flip_events.combiner_flip_event = flip_events.combiner()(flip_event.events.of(Sub()
                                                                                                   to_high += uint32_1
                                                                                               End Sub,
                                                                                               Sub()
                                                                                                   to_low += uint32_1
                                                                                               End Sub))
        Dim m1 As flip_events.manual_flip_event = f.attach(flip_events.manual())
        Dim t1 As flip_event = f.attach(flip_events.timeout(50))
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
        AddHandler m1.cancelled, Sub()
                                     m1_cancelled += uint32_1
                                 End Sub
        AddHandler t1.cancelled, Sub()
                                     t1_cancelled += uint32_1
                                 End Sub

        f.cancel()
        assertion.equal(m1_cancelled, uint32_1)
        assertion.equal(t1_cancelled, uint32_1)
        m1.raise_to_high()
        m1.raise_to_low()

        Dim late_cancelled As Boolean = False
        Dim m2 As flip_events.manual_flip_event = f.attach(Function(ByVal e As flip_event.events) As flip_events.manual_flip_event
                                                               Dim r As flip_events.manual_flip_event = flip_events.manual()(e)
                                                               AddHandler r.cancelled, Sub()
                                                                                           late_cancelled = True
                                                                                       End Sub
                                                               Return r
                                                           End Function)
        assertion.is_true(late_cancelled)
        m2.raise_to_high()
        m2.raise_to_low()
        sleep(100)
        assertion.equal(to_high, uint32_1)
        assertion.equal(to_low, uint32_0)
    End Sub

    Private Sub New()
    End Sub
End Class
