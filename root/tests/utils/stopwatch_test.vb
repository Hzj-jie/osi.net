
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.utils
Imports osi.root.utils.stopwatch
Imports osi.root.utt
Imports osi.root.utt.attributes

Public NotInheritable Class stopwatch_test
    Inherits [case]

    Private Shared ReadOnly acceptable_latency_ms As Int64 = 16 * timeslice_length_ms

    Public Sub New()
        'make sure stopwatch has been initialized
        Dim finished As Boolean = False
        stopwatch.push(100,
                       Sub()
                           finished = True
                       End Sub)
        timeslice_sleep_wait_until(Function() finished)
    End Sub

    Public Overrides Function reserved_processors() As Int16
        Return CShort(Environment.ProcessorCount())
    End Function

    Public Overrides Function run() As Boolean
        Dim count As Int32 = rnd_int(100, 1000)
        Dim finished As Int64 = 0
        Dim wait_until_ms As Int64 = 0
        Dim sws() As stopwatch.[event] = Nothing
        ReDim sws(count - 1)
        For i As Int32 = 0 To count - 1
            Dim waitms As Int64 = rnd_int(300, 3000)
            Dim low As Int64 = nowadays.milliseconds() + waitms
            Dim high As Int64 = low + acceptable_latency_ms
            wait_until_ms = max(wait_until_ms, high)
            sws(i) = stopwatch.push(waitms,
                                    Sub()
                                        assertion.less_or_equal(nowadays.milliseconds(), high)
                                        assertion.more_or_equal(nowadays.milliseconds(), low)
                                        Interlocked.Increment(finished)
                                    End Sub)
        Next
        timeslice_sleep_wait_when(Function() finished < count AndAlso nowadays.milliseconds() < wait_until_ms)
        assertion.equal(finished, count)
        Return True
    End Function
End Class

<test>
Public NotInheritable Class stopwatch_event_test
    <test>
    Private Shared Sub cancel_resume_and_fire()
        Dim fired As New atomic_int()
        Dim current_matched As New atomic_bool()
        Using done As New ManualResetEventSlim(False)
            Dim e As stopwatch.[event] = Nothing
            e = New stopwatch.[event](CUInt(20),
                                      Sub()
                                          current_matched.set(Object.ReferenceEquals(stopwatch.[event].current(), e))
                                          fired.increment()
                                          done.Set()
                                      End Sub)
            assertion.is_false(e.canceled())
            e.cancel()
            assertion.is_true(e.canceled())
            assertion.is_false(stopwatch.push(e))

            e.[resume]()
            assertion.is_false(e.canceled())
            assertion.is_true(stopwatch.push(e))
            assertion.is_true(done.Wait(5000))
            assertion.equal(+fired, 1)
            assertion.is_true(+current_matched)
        End Using
    End Sub

    <test>
    Private Shared Sub cancel_prevents_scheduled_fire()
        Dim fired As New atomic_int()
        Dim e As stopwatch.[event] = stopwatch.push(CUInt(150),
                                                    Sub()
                                                        fired.increment()
                                                    End Sub)
        assertion.is_not_null(e)
        e.cancel()
        assertion.is_true(e.canceled())
        sleep(300)
        assertion.equal(+fired, 0)
    End Sub

    <test>
    Private Shared Sub restart_postpones_firing()
        Dim fired_ms As Int64 = 0
        Using done As New ManualResetEventSlim(False)
            Dim e As stopwatch.[event] = stopwatch.push(CUInt(400),
                                                        Sub()
                                                            atomic.eva(fired_ms, nowadays.milliseconds())
                                                            done.Set()
                                                        End Sub)
            assertion.is_not_null(e)
            sleep(30)
            Dim restarted_at As Int64 = nowadays.milliseconds()
            e.restart()
            assertion.is_true(done.Wait(5000))
            assertion.more_or_equal(atomic.read(fired_ms), restarted_at + 400)
        End Using
    End Sub

    <test>
    Private Shared Sub cancel_and_resume_are_idempotent()
        Dim fired As New atomic_int()
        Using done As New ManualResetEventSlim(False)
            Dim e As New stopwatch.[event](CUInt(20),
                                           Sub()
                                               fired.increment()
                                               done.Set()
                                           End Sub)
            e.cancel()
            e.cancel()
            assertion.is_true(e.canceled())
            e.[resume]()
            assertion.is_false(e.canceled())
            assertion.is_true(stopwatch.push(e))
            assertion.is_true(done.Wait(5000))
            assertion.equal(+fired, 1)
        End Using

        Dim canceled_fired As New atomic_int()
        Dim scheduled As stopwatch.[event] = stopwatch.push(CUInt(120),
                                                            Sub()
                                                                canceled_fired.increment()
                                                            End Sub)
        assertion.is_not_null(scheduled)
        scheduled.[resume]()
        scheduled.[resume]()
        assertion.is_false(scheduled.canceled())
        scheduled.cancel()
        assertion.is_true(scheduled.canceled())
        sleep(250)
        assertion.equal(+canceled_fired, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
