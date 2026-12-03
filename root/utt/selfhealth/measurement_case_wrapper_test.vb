
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock

<attributes.test>
Public NotInheritable Class measurement_case_wrapper_test
    Private NotInheritable Class fixed_measurement_case
        Inherits measurement_case_wrapper

        Private ReadOnly v As atomic_int

        Public Sub New(ByVal interval_ms As Int64)
            MyBase.New(New delegate_case(Sub()
                                         End Sub),
                       interval_ms)
            v = New atomic_int()
        End Sub

        Public Sub set_value(ByVal x As Int32)
            v.set(x)
        End Sub

        Protected Overrides Function sample() As Int64
            Return +v
        End Function
    End Class

    <attributes.test>
    Private Shared Sub resets_state_and_handles_fast_case()
        Dim c As New fixed_measurement_case(50)
        c.set_value(100)
        assertion.is_true(c.run())
        assertion.more_or_equal(c.sample_count(), CLng(1))
        assertion.equal(c.max_sample(), CLng(100))
        assertion.equal(c.min_sample(), CLng(100))
        assertion.equal(c.average_sample(), CLng(100))

        c.set_value(10)
        assertion.is_true(c.run())
        assertion.more_or_equal(c.sample_count(), CLng(1))
        assertion.equal(c.max_sample(), CLng(10))
        assertion.equal(c.min_sample(), CLng(10))
        assertion.equal(c.average_sample(), CLng(10))
    End Sub

    Private NotInheritable Class delegate_measurement_case
        Inherits measurement_case_wrapper

        Private ReadOnly sampler As Func(Of Int64)

        Public Sub New(ByVal body As Action, ByVal sampler As Func(Of Int64), ByVal interval_ms As Int64)
            MyBase.New(New delegate_case(body), interval_ms)
            Me.sampler = sampler
        End Sub

        Protected Overrides Function sample() As Int64
            Return sampler()
        End Function
    End Class

    <attributes.test>
    Private Shared Sub throwing_case_stops_sampling_timer()
        Using sampled As New ManualResetEvent(False)
            Dim calls As Int32 = 0
            Dim c As New delegate_measurement_case(
                Sub()
                    assertion.is_true(sampled.WaitOne(5000))
                    Throw New InvalidOperationException("inner case failed")
                End Sub,
                Function() As Int64
                    If Interlocked.Increment(calls) >= 2 Then
                        assert(sampled.Set())
                    End If
                    Return 10L
                End Function,
                5)
            assertion.thrown(Of InvalidOperationException)(Sub()
                                                               c.run()
                                                           End Sub)
            Dim after_throw As Int32 = Thread.VolatileRead(calls)
            Thread.Sleep(100)
            assertion.equal(Thread.VolatileRead(calls), after_throw)
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub average_avoids_per_step_rounding_drift()
        Using five_samples As New ManualResetEvent(False)
            Dim calls As Int32 = 0
            Dim c As New delegate_measurement_case(
                Sub()
                    assertion.is_true(five_samples.WaitOne(5000))
                End Sub,
                Function() As Int64
                    Dim n As Int32 = Interlocked.Increment(calls)
                    If n = 1 Then
                        Return 0L
                    End If
                    If n = 2 Then
                        Return 2L
                    End If
                    If n >= 6 Then
                        assert(five_samples.Set())
                    End If
                    Return 1L
                End Function,
                5)
            assertion.is_true(c.run())
            assertion.more_or_equal(c.sample_count(), 5L)
            assertion.equal(c.max_sample(), 2L)
            assertion.equal(c.min_sample(), 1L)
            assertion.equal(c.average_sample(), 1L)
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub large_samples_near_max_int64_do_not_overflow_or_deadlock()
        Using enough_samples As New ManualResetEvent(False)
            Dim calls As Int32 = 0
            Dim large_value As Int64 = max_int64 - 10L
            Dim c As New delegate_measurement_case(
                Sub()
                    assertion.is_true(enough_samples.WaitOne(5000))
                End Sub,
                Function() As Int64
                    If Interlocked.Increment(calls) >= 5 Then
                        assert(enough_samples.Set())
                    End If
                    Return large_value
                End Function,
                5)
            assertion.is_true(c.run())
            assertion.more_or_equal(c.sample_count(), 4L)
            assertion.equal(c.max_sample(), large_value)
            assertion.equal(c.min_sample(), large_value)
            assertion.equal(c.average_sample(), large_value)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
