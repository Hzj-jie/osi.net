
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class scale_timing_counter_test
    Private NotInheritable Class fake_scale_timing_counter
        Inherits scale_timing_counter

        <ThreadStatic>
        Public Shared current_tick As Int64

        Public Sub New(ByVal p As ref(Of Int64), ByVal scale As Int64)
            MyBase.New(p, scale)
        End Sub

        Protected Overrides Function unscaled_now() As Int64
            Return current_tick
        End Function
    End Class

    <test>
    Private Shared Sub records_scaled_elapsed_when_clock_starts_at_zero_and_nonzero()
        Dim p As New ref(Of Int64)()
        fake_scale_timing_counter.current_tick = 0
        Using New fake_scale_timing_counter(p, 1000)
            fake_scale_timing_counter.current_tick = 7
        End Using
        assertion.equal(+p, 7000L)

        p.clear()
        fake_scale_timing_counter.current_tick = 0
        Using New fake_scale_timing_counter(p, 1000)
        End Using
        assertion.equal(+p, 0L)

        p.clear()
        fake_scale_timing_counter.current_tick = 50
        Using New fake_scale_timing_counter(p, 250)
            fake_scale_timing_counter.current_tick = 62
        End Using
        assertion.equal(+p, 3000L)
    End Sub

    Private Sub New()
    End Sub
End Class
