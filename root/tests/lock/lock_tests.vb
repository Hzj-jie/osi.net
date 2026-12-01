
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

<attributes.test>
Public NotInheritable Class type_lock_test
    Private NotInheritable Class class_lock
        Implements slimlock.islimlock

        Private l As monitorlock

        Public Sub wait() Implements slimlock.islimlock.wait
            l.wait()
        End Sub

        Public Sub release() Implements slimlock.islimlock.release
            l.release()
        End Sub

        Public Function can_cross_thread() As Boolean Implements slimlock.islimlock.can_cross_thread
            Return l.can_cross_thread()
        End Function

        Public Function can_thread_owned() As Boolean Implements slimlock.islimlock.can_thread_owned
            Return l.can_thread_owned()
        End Function
    End Class

    Private NotInheritable Class class_tag
    End Class

    Private NotInheritable Class ref_tag
    End Class

    Private NotInheritable Class val_tag
    End Class

    <attributes.test>
    Private Shared Sub reference_and_value_type_locks_work_under_contention()
        Dim cls_sample As New class_lock()
        assertion.equal(type_lock(Of class_lock, class_tag).can_cross_thread(), cls_sample.can_cross_thread())
        assertion.equal(type_lock(Of class_lock, class_tag).can_thread_owned(), cls_sample.can_thread_owned())

        Dim ref_sample As New monitorlock()
        assertion.equal(type_lock(Of monitorlock, ref_tag).can_cross_thread(), ref_sample.can_cross_thread())
        assertion.equal(type_lock(Of monitorlock, ref_tag).can_thread_owned(), ref_sample.can_thread_owned())

        Dim val_sample As slimlock.monitorlock
        assertion.equal(type_lock(Of slimlock.monitorlock, val_tag).can_cross_thread(), val_sample.can_cross_thread())
        assertion.equal(type_lock(Of slimlock.monitorlock, val_tag).can_thread_owned(), val_sample.can_thread_owned())

        Dim cls_count As Int32 = 0
        Dim cls_threads(3) As Thread
        For i As Int32 = 0 To cls_threads.Length - 1
            cls_threads(i) = New Thread(Sub()
                                            For j As Int32 = 1 To 5000
                                                type_lock(Of class_lock, class_tag).wait()
                                                cls_count += 1
                                                type_lock(Of class_lock, class_tag).release()
                                            Next
                                        End Sub)
            cls_threads(i).Start()
        Next
        For i As Int32 = 0 To cls_threads.Length - 1
            cls_threads(i).Join()
        Next
        assertion.equal(cls_count, 20000)

        Dim ref_count As Int32 = 0
        Dim ref_threads(3) As Thread
        For i As Int32 = 0 To ref_threads.Length - 1
            ref_threads(i) = New Thread(Sub()
                                            For j As Int32 = 1 To 5000
                                                type_lock(Of monitorlock, ref_tag).wait()
                                                ref_count += 1
                                                type_lock(Of monitorlock, ref_tag).release()
                                            Next
                                        End Sub)
            ref_threads(i).Start()
        Next
        For i As Int32 = 0 To ref_threads.Length - 1
            ref_threads(i).Join()
        Next
        assertion.equal(ref_count, 20000)

        Dim val_count As Int32 = 0
        Dim val_threads(3) As Thread
        For i As Int32 = 0 To val_threads.Length - 1
            val_threads(i) = New Thread(Sub()
                                            For j As Int32 = 1 To 5000
                                                type_lock(Of slimlock.monitorlock, val_tag).wait()
                                                val_count += 1
                                                type_lock(Of slimlock.monitorlock, val_tag).release()
                                            Next
                                        End Sub)
            val_threads(i).Start()
        Next
        For i As Int32 = 0 To val_threads.Length - 1
            val_threads(i).Join()
        Next
        assertion.equal(val_count, 20000)
    End Sub

    Private Sub New()
    End Sub
End Class
