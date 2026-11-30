
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.utt

Public NotInheritable Class reference_count_runner_test2
    Inherits [case]

    Public Overrides Function run() As Boolean
        Dim are As New AutoResetEvent(False)
        Dim r As reference_count_runner = New reference_count_runner(Sub(ByVal this As reference_count_runner)
                                                                         assert(are.force_set())
                                                                         this.mark_started()
                                                                         sleep(10)
                                                                     End Sub)
#If NET8_0_OR_GREATER Then
        ' Thread.Abort() is not supported on .NET 8+ / CoreCLR and unconditionally throws
        ' PlatformNotSupportedException. Terminate the background thread cooperatively.
        Dim stop_thread As Boolean = False
#End If
        Dim t As Thread = New Thread(Sub()
#If NET8_0_OR_GREATER Then
                           While Not stop_thread
                               If are.wait(50) Then
                                   r.mark_stopped()
                               End If
                           End While
#Else
                                         While True
                                             assert(are.wait())
                                             r.mark_stopped()
                                         End While
#End If
                                     End Sub)
        t.Start()
        For i As Int32 = 0 To 1000
            assertion.is_true(r.bind())
            assertion.is_true(r.release())
        Next
#If NET8_0_OR_GREATER Then
        stop_thread = True
#Else
        t.Abort()
#End If
        t.Join()
        are.Close()
        Return True
    End Function
End Class

<attributes.test>
Public NotInheritable Class reference_count_runner_dispose_test
    <attributes.test>
    Private Shared Sub dispose_stops_when_bound_and_noop_when_unbound()
        Dim starts As Int32 = 0
        Dim stops As Int32 = 0
        Dim unbound As New reference_count_runner(Sub(ByVal this As reference_count_runner)
                                                      starts += 1
                                                      this.mark_started()
                                                  End Sub,
                                                  Sub(ByVal this As reference_count_runner)
                                                      stops += 1
                                                      this.mark_stopped()
                                                  End Sub)
        unbound.Dispose()
        assertion.equal(starts, 0)
        assertion.equal(stops, 0)

        Dim multi As New reference_count_runner(Sub(ByVal this As reference_count_runner)
                                                    starts += 1
                                                    this.mark_started()
                                                End Sub,
                                                Sub(ByVal this As reference_count_runner)
                                                    stops += 1
                                                    this.mark_stopped()
                                                End Sub)
        assertion.is_true(multi.bind())
        assertion.is_false(multi.bind())
        assertion.is_false(multi.bind())
        assertion.equal(starts, 1)
        assertion.equal(stops, 0)
        assertion.equal(multi.binding_count(), CUInt(3))
        multi.Dispose()
        assertion.equal(stops, 1)
        assertion.equal(multi.binding_count(), CUInt(0))
        multi.Dispose()
        assertion.equal(stops, 1)
    End Sub

    <attributes.test>
    Private Shared Sub dispose_concurrent_with_release_and_bind_stops_once_without_hanging()
        For iter As Int32 = 0 To 19
            Dim stop_count As Int32 = 0
            Dim entered_stop As New ManualResetEvent(False)
            Dim r As New reference_count_runner(Sub(ByVal this As reference_count_runner)
                                                    this.mark_started()
                                                End Sub,
                                                Sub(ByVal this As reference_count_runner)
                                                    Interlocked.Increment(stop_count)
                                                    assert(entered_stop.force_set())
                                                    sleep(5)
                                                    this.mark_stopped()
                                                End Sub)
            assertion.is_true(r.bind())
            Dim disposer_thread As New Thread(Sub()
                                                  assert(entered_stop.wait())
                                                  r.Dispose()
                                              End Sub)
            disposer_thread.Start()
            assertion.is_true(r.release())
            assertion.is_true(disposer_thread.Join(5000))
            assertion.equal(stop_count, 1)
            assertion.equal(r.binding_count(), CUInt(0))
            entered_stop.Close()

            Dim start_stop_count As Int32 = 0
            Dim entered_start As New ManualResetEvent(False)
            Dim r2 As New reference_count_runner(Sub(ByVal this As reference_count_runner)
                                                     assert(entered_start.force_set())
                                                     sleep(5)
                                                     this.mark_started()
                                                 End Sub,
                                                 Sub(ByVal this As reference_count_runner)
                                                     Interlocked.Increment(start_stop_count)
                                                     this.mark_stopped()
                                                 End Sub)
            Dim disposer_thread2 As New Thread(Sub()
                                                   assert(entered_start.wait())
                                                   r2.Dispose()
                                               End Sub)
            disposer_thread2.Start()
            assertion.is_true(r2.bind())
            assertion.is_true(disposer_thread2.Join(5000))
            assertion.equal(start_stop_count, 1)
            assertion.equal(r2.binding_count(), CUInt(0))
            entered_start.Close()
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
