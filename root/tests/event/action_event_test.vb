
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.event
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class action_event_test
    Private NotInheritable Class action0
        Implements iaction

        Public count As Int32

        Public Function valid() As Boolean Implements iaction.valid
            Return True
        End Function

        Public Sub run() Implements iaction.run
            count += 1
        End Sub
    End Class

    Private NotInheritable Class toggle_action0
        Implements iaction

        Public is_valid As Boolean = True
        Public count As Int32

        Public Function valid() As Boolean Implements iaction.valid
            Return is_valid
        End Function

        Public Sub run() Implements iaction.run
            count += 1
        End Sub
    End Class

    Private NotInheritable Class action1
        Implements iaction(Of Int32)

        Public count As Int32
        Public last1 As Int32

        Public Function valid() As Boolean Implements iaction(Of Int32).valid
            Return True
        End Function

        Public Sub run(ByVal v1 As Int32) Implements iaction(Of Int32).run
            count += 1
            last1 = v1
        End Sub
    End Class

    Private NotInheritable Class action2
        Implements iaction(Of Int32, String)

        Public count As Int32
        Public last1 As Int32
        Public last2 As String

        Public Function valid() As Boolean Implements iaction(Of Int32, String).valid
            Return True
        End Function

        Public Sub run(ByVal v1 As Int32, ByVal v2 As String) Implements iaction(Of Int32, String).run
            count += 1
            last1 = v1
            last2 = v2
        End Sub
    End Class

    Private NotInheritable Class action3
        Implements iaction(Of Int32, String, Boolean)

        Public count As Int32
        Public last1 As Int32
        Public last2 As String
        Public last3 As Boolean

        Public Function valid() As Boolean Implements iaction(Of Int32, String, Boolean).valid
            Return True
        End Function

        Public Sub run(ByVal v1 As Int32,
                       ByVal v2 As String,
                       ByVal v3 As Boolean) Implements iaction(Of Int32, String, Boolean).run
            count += 1
            last1 = v1
            last2 = v2
            last3 = v3
        End Sub
    End Class

    Private NotInheritable Class receiver
        Public count As Int32
        Public last1 As Int32
        Public last2 As String
        Public last3 As Boolean
    End Class

    <test>
    Private Shared Sub attach_and_raise_zero_to_three_args()
        Dim e0 As New action_event(Of _false)()
        Dim a0 As New action0()
        assertion.is_true(e0.attach(a0))
        assertion.is_true(e0.attached())
        assertion.equal(e0.attached_count(), uint32_1)
        e0.raise()
        e0.raise()
        assertion.equal(a0.count, 2)

        Dim e1 As New action_event(Of _false, Int32)()
        Dim a1 As New action1()
        assertion.is_true(e1.attach(a1))
        e1.raise(7)
        assertion.equal(a1.count, 1)
        assertion.equal(a1.last1, 7)

        Dim e2 As New action_event(Of _false, Int32, String)()
        Dim a2 As New action2()
        assertion.is_true(e2.attach(a2))
        e2.raise(11, "two")
        assertion.equal(a2.count, 1)
        assertion.equal(a2.last1, 11)
        assertion.equal(a2.last2, "two")

        Dim e3 As New action_event(Of _false, Int32, String, Boolean)()
        Dim a3 As New action3()
        assertion.is_true(e3.attach(a3))
        assertion.is_true(e3.attached())
        assertion.equal(e3.attached_count(), uint32_1)
        e3.raise(42, "three", True)
        assertion.equal(a3.count, 1)
        assertion.equal(a3.last1, 42)
        assertion.equal(a3.last2, "three")
        assertion.is_true(a3.last3)
        e3.raise(99, "again", False)
        assertion.equal(a3.count, 2)
        assertion.equal(a3.last1, 99)
        assertion.equal(a3.last2, "again")
        assertion.is_false(a3.last3)
        e3.clear()
        assertion.is_false(e3.attached())
    End Sub

    <test>
    Private Shared Sub weak_event_and_once_weak_event_three_args()
        Dim r1 As New receiver()
        Dim r2 As New receiver()
        Dim we As New weak_event(Of Int32, String, Boolean)()
        assertion.is_true(we.attach(r1, Sub(ByVal v1 As Int32, ByVal v2 As String, ByVal v3 As Boolean)
                                            r1.count += 1
                                            r1.last1 = v1
                                            r1.last2 = v2
                                            r1.last3 = v3
                                        End Sub))
        assertion.is_true(we.attach(r2, Sub(ByVal target As receiver,
                                            ByVal v1 As Int32,
                                            ByVal v2 As String,
                                            ByVal v3 As Boolean)
                                            target.count += 1
                                            target.last1 = v1
                                            target.last2 = v2
                                            target.last3 = v3
                                        End Sub))
        assertion.equal(we.attached_count(), CUInt(2))
        we.raise(1, "a", True)
        we.raise(2, "b", False)
        assertion.equal(r1.count, 2)
        assertion.equal(r1.last1, 2)
        assertion.equal(r1.last2, "b")
        assertion.is_false(r1.last3)
        assertion.equal(r2.count, 2)
        assertion.equal(r2.last1, 2)
        assertion.equal(r2.last2, "b")
        assertion.is_false(r2.last3)
        GC.KeepAlive(r1)
        GC.KeepAlive(r2)

        Dim r3 As New receiver()
        Dim owe As New once_weak_event(Of Int32, String, Boolean)()
        assertion.is_true(owe.attach(r3, Sub(ByVal target As receiver,
                                             ByVal v1 As Int32,
                                             ByVal v2 As String,
                                             ByVal v3 As Boolean)
                                             target.count += 1
                                             target.last1 = v1
                                             target.last2 = v2
                                             target.last3 = v3
                                         End Sub))
        assertion.equal(owe.attached_count(), uint32_1)
        owe.raise(5, "once", True)
        owe.raise(6, "ignored", False)
        assertion.equal(r3.count, 1)
        assertion.equal(r3.last1, 5)
        assertion.equal(r3.last2, "once")
        assertion.is_true(r3.last3)
        assertion.is_false(owe.attached())
        GC.KeepAlive(r3)
    End Sub

    <test>
    Private Shared Sub raise_one_skips_invalid_handlers_and_returns_false_when_none_valid()
        Dim e As New action_event(Of _true)()
        Dim a1 As New toggle_action0()
        Dim a2 As New toggle_action0()
        Dim a3 As New toggle_action0()
        assertion.is_true(e.attach(a1))
        assertion.is_true(e.attach(a2))
        assertion.is_true(e.attach(a3))
        a1.is_valid = False
        a2.is_valid = False

        assertion.is_true(e.raise_one())
        assertion.equal(a1.count, 0)
        assertion.equal(a2.count, 0)
        assertion.equal(a3.count, 1)
        assertion.is_false(e.attached())

        Dim b1 As New toggle_action0()
        Dim b2 As New toggle_action0()
        assertion.is_true(e.attach(b1))
        assertion.is_true(e.attach(b2))
        b1.is_valid = False
        b2.is_valid = False

        assertion.is_false(e.raise_one())
        assertion.equal(b1.count, 0)
        assertion.equal(b2.count, 0)
        assertion.is_false(e.attached())
    End Sub

    <test>
    Private Shared Sub repeating_raise_and_raise_one_handle_invalid_handlers_once()
        Dim e As New action_event(Of _false)()
        Dim inv As New toggle_action0()
        Dim v As New toggle_action0()
        assertion.is_true(e.attach(inv))
        assertion.is_true(e.attach(v))
        inv.is_valid = False

        e.raise()
        assertion.equal(inv.count, 0)
        assertion.equal(v.count, 1)
        assertion.equal(e.attached_count(), uint32_1)

        Dim e2 As New action_event(Of _false)()
        Dim inv1 As New toggle_action0()
        Dim inv2 As New toggle_action0()
        Dim v1 As New toggle_action0()
        Dim inv3 As New toggle_action0()
        Dim v2 As New toggle_action0()
        assertion.is_true(e2.attach(inv1))
        assertion.is_true(e2.attach(inv2))
        assertion.is_true(e2.attach(v1))
        assertion.is_true(e2.attach(inv3))
        assertion.is_true(e2.attach(v2))
        inv1.is_valid = False
        inv2.is_valid = False
        inv3.is_valid = False

        e2.raise()
        assertion.equal(inv1.count, 0)
        assertion.equal(inv2.count, 0)
        assertion.equal(inv3.count, 0)
        assertion.equal(v1.count, 1)
        assertion.equal(v2.count, 1)
        assertion.equal(e2.attached_count(), uint32_2)

        Dim e3 As New action_event(Of _false)()
        Dim r_inv As New toggle_action0()
        Dim r_v1 As New toggle_action0()
        Dim r_v2 As New toggle_action0()
        assertion.is_true(e3.attach(r_inv))
        assertion.is_true(e3.attach(r_v1))
        assertion.is_true(e3.attach(r_v2))
        r_inv.is_valid = False

        assertion.is_true(e3.raise_one())
        assertion.equal(r_inv.count, 0)
        assertion.equal(r_v1.count, 1)
        assertion.equal(r_v2.count, 0)
        assertion.equal(e3.attached_count(), uint32_2)

        assertion.is_true(e3.raise_one())
        assertion.equal(r_v1.count, 1)
        assertion.equal(r_v2.count, 1)
    End Sub

    <test>
    Private Shared Sub repeating_listener_remains_attached_after_exception()
        Dim e As New action_event(Of _false)()
        Dim calls As Int32 = 0
        Dim should_throw As Boolean = True
        assertion.is_true(e.attach(Sub()
                                       calls += 1
                                       If should_throw Then
                                           Throw New InvalidOperationException("listener boom")
                                       End If
                                   End Sub))
        assertion.thrown(Of InvalidOperationException)(Sub()
                                                           e.raise()
                                                       End Sub)
        assertion.equal(calls, 1)
        assertion.is_true(e.attached())
        assertion.equal(e.attached_count(), uint32_1)

        should_throw = False
        e.raise()
        assertion.equal(calls, 2)
        assertion.equal(e.attached_count(), uint32_1)
    End Sub

    Private Sub New()
    End Sub
End Class
