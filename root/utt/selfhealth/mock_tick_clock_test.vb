
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants

Public NotInheritable Class mock_tick_clock_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        Dim c As New mock_tick_clock()
        Dim start_ticks As UInt64 = c.ticks()

        c.advance(TimeSpan.Zero)
        assertion.equal(c.ticks(), start_ticks)

        Dim ts_ticks As TimeSpan = TimeSpan.FromTicks(123)
        c.advance(ts_ticks)
        assertion.equal(c.ticks(), start_ticks + CULng(ts_ticks.Ticks()))

        Dim ts_ms As TimeSpan = TimeSpan.FromMilliseconds(1)
        c.advance(ts_ms)
        assertion.equal(c.ticks(), start_ticks + CULng(ts_ticks.Ticks()) + CULng(ts_ms.Ticks()))

        Dim ts_sec As TimeSpan = TimeSpan.FromSeconds(2)
        c.advance(ts_sec)
        assertion.equal(c.ticks(),
                        start_ticks + CULng(ts_ticks.Ticks()) + CULng(ts_ms.Ticks()) + CULng(ts_sec.Ticks()))

        Return True
    End Function
End Class
