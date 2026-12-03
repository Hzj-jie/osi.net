
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class async_result_destructor_test
    <test>
    Private Shared Sub queued_actions_run_exactly_once()
        Dim spaced_counts(2) As atomic_int
        For i As Int32 = 0 To spaced_counts.Length - 1
            Dim idx As Int32 = i
            spaced_counts(idx) = New atomic_int()
            Using done As New ManualResetEvent(False)
                async_result_destructor.queue(Sub()
                                                  spaced_counts(idx).increment()
                                                  done.Set()
                                              End Sub)
                assertion.is_true(done.WaitOne(5000))
            End Using
            sleep(20)
            assertion.equal(+spaced_counts(idx), 1)
        Next

        Const burst_size As Int32 = 16
        Dim burst_counts(burst_size - 1) As atomic_int
        For i As Int32 = 0 To burst_size - 1
            Dim idx As Int32 = i
            burst_counts(idx) = New atomic_int()
            async_result_destructor.queue(Sub()
                                              burst_counts(idx).increment()
                                          End Sub)
        Next
        Using burst_done As New ManualResetEvent(False)
            async_result_destructor.queue(Sub()
                                              burst_done.Set()
                                          End Sub)
            assertion.is_true(burst_done.WaitOne(5000))
        End Using
        sleep(20)

        Dim probe_count As New atomic_int()
        Using probe_done As New ManualResetEvent(False)
            async_result_destructor.queue(Sub()
                                              probe_count.increment()
                                              probe_done.Set()
                                          End Sub)
            assertion.is_true(probe_done.WaitOne(5000))
        End Using
        sleep(20)

        Dim throw_count As New atomic_int()
        Dim after_throw_count As New atomic_int()
        Using throw_done As New ManualResetEvent(False)
            Using after_throw_done As New ManualResetEvent(False)
                async_result_destructor.queue(Sub()
                                                  throw_count.increment()
                                                  throw_done.Set()
                                                  Throw New InvalidOperationException("expected")
                                              End Sub)
                async_result_destructor.queue(Sub()
                                                  after_throw_count.increment()
                                                  after_throw_done.Set()
                                              End Sub)
                assertion.is_true(throw_done.WaitOne(5000))
                assertion.is_true(after_throw_done.WaitOne(5000))
            End Using
        End Using
        sleep(20)

        Using fence As New ManualResetEvent(False)
            async_result_destructor.queue(Sub()
                                              fence.Set()
                                          End Sub)
            assertion.is_true(fence.WaitOne(5000))
        End Using

        For i As Int32 = 0 To spaced_counts.Length - 1
            assertion.equal(+spaced_counts(i), 1)
        Next
        For i As Int32 = 0 To burst_size - 1
            assertion.equal(+burst_counts(i), 1)
        Next
        assertion.equal(+probe_count, 1)
        assertion.equal(+throw_count, 1)
        assertion.equal(+after_throw_count, 1)
    End Sub

    Private Sub New()
    End Sub
End Class
