
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utt

Public NotInheritable Class lock_eventlock_test
    Inherits ilock_test(Of lock(Of slimlock.eventlock))

    Public Sub New()
        MyBase.New(True)
    End Sub
End Class

Public NotInheritable Class lock_lazylock_test
    Inherits ilock_test(Of lock(Of slimlock.lazylock))
End Class

Public NotInheritable Class lock_monitorlock_islimlock_test
    Inherits ilock_test(Of lock(Of slimlock.monitorlock))
End Class

Public NotInheritable Class monitorlock_ilock_test
    Inherits ilock_test(Of monitorlock)
End Class

Public NotInheritable Class lock_sequentiallock_test
    Inherits ilock_test(Of lock(Of slimlock.sequentiallock))

    Public Sub New()
        MyBase.New(True)
    End Sub
End Class

Public NotInheritable Class lock_simplelock_test
    Inherits ilock_test(Of lock(Of slimlock.simplelock))
End Class

Public NotInheritable Class lock_spinlock_test
    Inherits ilock_test(Of lock(Of slimlock.spinlock))

    Public Sub New()
        MyBase.New(True)
    End Sub
End Class

Public NotInheritable Class lock_spinlock2_test
    Inherits ilock_test(Of lock(Of slimlock.spinlock2))

    Public Sub New()
        MyBase.New(True)
    End Sub
End Class

<attributes.test>
Public NotInheritable Class monitorlock_behavior_test
    <attributes.test>
    Private Shared Sub default_reentrant_and_cross_thread_ownership()
        Dim l As New ref(Of monitorlock)()
        assertion.is_false(l.p.held())
        assertion.is_false(l.p.held_in_thread())

        l.p.wait()
        assertion.is_true(l.p.held())
        assertion.is_true(l.p.held_in_thread())
        l.p.wait()
        assertion.is_true(l.p.held())
        assertion.is_true(l.p.held_in_thread())
        l.p.release()
        assertion.is_true(l.p.held())
        assertion.is_true(l.p.held_in_thread())
        l.p.release()
        assertion.is_false(l.p.held())
        assertion.is_false(l.p.held_in_thread())

        Using acquired As New ManualResetEvent(False)
            Using release_now As New ManualResetEvent(False)
                Dim t As New Thread(Sub()
                                        l.p.wait()
                                        acquired.Set()
                                        release_now.WaitOne()
                                        l.p.release()
                                    End Sub)
                t.Start()
                assertion.is_true(acquired.WaitOne(5000))
                assertion.is_true(l.p.held())
                assertion.is_false(l.p.held_in_thread())
                release_now.Set()
                t.Join()
                assertion.is_false(l.p.held())
                assertion.is_false(l.p.held_in_thread())
            End Using
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
