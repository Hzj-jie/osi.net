
Option Explicit On
Option Infer Off
Option Strict On

Imports System.DateTime
Imports System.Diagnostics
Imports System.Threading
Imports osi.root.constants

Public NotInheritable Class high_res_ticks_retriever
    Private Const revise_interval_ticks As Int64 = CLng(15) * minute_second * second_milli * milli_tick
    Private Shared ReadOnly perf_freq As Double =
        Function() As Double
            If Stopwatch.IsHighResolution Then
                Dim perf_freq As Double = Stopwatch.Frequency
                ' Convert long to double first.
                perf_freq /= milli_tick
                perf_freq /= second_milli
                assert(perf_freq <> 0)
                Return perf_freq
            End If
            raise_error(error_type.system, "high-resolution performance counter is not supported.")
            Return 0
        End Function()
    Private Shared distance As Int64
    Private Shared last_revise_ticks As Int64

    'force revise the distance during next high_res_ticks() call.
    Public Shared Sub force_revise()
        Interlocked.Exchange(distance, 0)
    End Sub

    Public Shared Function ticks() As Int64
        If Not Stopwatch.IsHighResolution Then
            Return Now().Ticks()
        End If
        Dim c As Int64 = qpc()
        Dim d As Int64 = Interlocked.Read(distance)
        'looks like the QueryPerformanceCounter is not consistent with Now().Ticks()
        If d = 0 OrElse c - Interlocked.Read(last_revise_ticks) >= revise_interval_ticks Then
            Dim best As Int64 = 0
            For i As Int32 = 0 To 1
                Dim this As Int64 = (((Now().Ticks() - qpc()) -
                             (qpc() - Now().Ticks())) >> 1)
                assert(this > 0)
                If i = 0 OrElse this < best Then
                    best = this
                End If
            Next
            Interlocked.Exchange(distance, best)
            d = best
            c = qpc()
            Interlocked.Exchange(last_revise_ticks, c)
        End If
        assert(d > 0)
        Return c + d
    End Function

    Public Shared Function query_performance_count() As Int64
        If Stopwatch.IsHighResolution Then
            Return qpc()
        End If
        Return Now().Ticks()
    End Function

    Private Shared Function qpc() As Int64
        assert(perf_freq > 0)
        Return CLng(Stopwatch.GetTimestamp() / perf_freq)
    End Function

    Private Sub New()
    End Sub
End Class
