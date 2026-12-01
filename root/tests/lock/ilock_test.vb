
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utt

Public Class ilock_test(Of T As {ilock, Structure})
    Inherits islimlock_test(Of T)

    Protected Sub New(Optional ByVal small_size As Boolean = False)
        MyBase.New(New ilock_case(), small_size)
    End Sub

    Protected Class ilock_case
        Inherits islimlock_case

        Protected Overrides Sub before_wait(ByRef l As T)
            MyBase.before_wait(l)
            assertion.is_false(l.held_in_thread())
        End Sub

        Protected Overrides Sub after_wait(ByRef l As T)
            MyBase.after_wait(l)
            assertion.is_true(l.held())
            assertion.is_true(l.held_in_thread())
        End Sub

        Protected Overrides Sub before_release(ByRef l As T)
            MyBase.before_release(l)
            assertion.is_true(l.held())
            assertion.is_true(l.held_in_thread())
        End Sub

        Protected Overrides Sub after_release(ByRef l As T)
            MyBase.after_release(l)
            assertion.is_false(l.held_in_thread())
        End Sub
    End Class
End Class

<attributes.test>
Public NotInheritable Class lock_owner_visibility_test
    <attributes.test>
    Private Shared Sub cross_thread_held_and_held_in_thread()
        Dim l As New ref(Of lock(Of slimlock.spinlock))()
        assertion.is_false(l.p.held())
        assertion.is_false(l.p.held_in_thread())

        Using acquired As New ManualResetEvent(False)
            Using release_now As New ManualResetEvent(False)
                Dim holder_held As Boolean = False
                Dim holder_in_thread As Boolean = False
                Dim holder_after_release As Boolean = True
                Dim t As New Thread(Sub()
                                        l.p.wait()
                                        holder_held = l.p.held()
                                        holder_in_thread = l.p.held_in_thread()
                                        acquired.Set()
                                        release_now.WaitOne()
                                        l.p.release()
                                        holder_after_release = l.p.held_in_thread()
                                    End Sub)
                t.Start()
                assertion.is_true(acquired.WaitOne(5000))
                assertion.is_true(holder_held)
                assertion.is_true(holder_in_thread)
                assertion.is_true(l.p.held())
                assertion.is_false(l.p.held_in_thread())
                release_now.Set()
                t.Join()
                assertion.is_false(holder_after_release)
                assertion.is_false(l.p.held())
                assertion.is_false(l.p.held_in_thread())
            End Using
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
