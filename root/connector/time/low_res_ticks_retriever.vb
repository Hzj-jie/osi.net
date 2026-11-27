
Option Explicit On
Option Infer Off
Option Strict On

Imports System.DateTime
Imports System.Threading
Imports osi.root.constants

Public Class low_res_ticks_retriever
    Private Const revise_interval_ms As Int64 = 30 * minute_second * second_milli
    Private Shared ReadOnly sync As New Object()
    Private Shared last_revise_ms As Int64
    Private Shared offset As Int64

    Private Shared Function read_int64(ByRef v As Int64) As Int64
#If NET8_0_OR_GREATER Then
        Return Volatile.Read(v)
#Else
        Return Interlocked.Read(v)
#End If
    End Function

    Private Shared Function monotonic_ms() As Int64
#If NET8_0_OR_GREATER Then
        Return Environment.TickCount64()
#Else
        Return environment_milliseconds_uint32()
#End If
    End Function

    'force revise the offset during next high_res_ticks() call.
    Public Shared Sub force_revise()
        Interlocked.Exchange(offset, 0)
    End Sub

    Public Shared Function ticks() As Int64
        Return milliseconds_to_ticks(milliseconds())
    End Function

    Public Shared Function milliseconds() As Int64
        Dim c As Int64 = monotonic_ms()
        Dim o As Int64 = read_int64(offset)
        Dim lrs As Int64 = read_int64(last_revise_ms)
        If o = 0 OrElse c < lrs OrElse c - lrs >= revise_interval_ms Then
            SyncLock sync
                c = monotonic_ms()
                o = read_int64(offset)
                lrs = read_int64(last_revise_ms)
                If o = 0 OrElse c < lrs OrElse c - lrs >= revise_interval_ms Then
                    Dim next_offset As Int64 = 0
                    For i As Int32 = 0 To 1
                        Dim this As Int64 = (((Now().milliseconds() - monotonic_ms()) -
                                              (monotonic_ms() - Now().milliseconds())) >> 1)
                        assert(this > 0)
                        If i = 0 OrElse this < next_offset Then
                            next_offset = this
                        End If
                    Next
                    c = monotonic_ms()
                    Interlocked.Exchange(last_revise_ms, c)
                    Interlocked.Exchange(offset, next_offset)
                    o = next_offset
                End If
            End SyncLock
        End If
        assert(o > 0)
        Return o + c
    End Function

    Public Shared Function to_date(ByVal environment_milliseconds As UInt32) As Date
        Dim n As Int64 = (CLng(environment_milliseconds_uint32()) - CLng(environment_milliseconds)) And max_uint32
        Return New Date(milliseconds_to_ticks(Now().milliseconds() - n))
    End Function

    Private Sub New()
    End Sub
End Class
