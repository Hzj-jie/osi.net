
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

    Private Sub New()
    End Sub
End Class
