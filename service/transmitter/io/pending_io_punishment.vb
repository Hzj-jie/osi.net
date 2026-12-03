
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils

Public NotInheritable Class pending_io_punishment
    Inherits pending_io_punishment(Of _false)

    Public Sub New()
        MyBase.New()
    End Sub

    Public Sub New(ByVal idle_timeout_ms As Int64)
        MyBase.New(idle_timeout_ms)
    End Sub
End Class

Public Class pending_io_punishment(Of _THREAD_SAFE As _boolean)
    Private Shared ReadOnly thread_safe As Boolean = +alloc(Of _THREAD_SAFE)()
    Private ReadOnly idle_timeout_ms As Int64
    Private lock As slimlock.islimlock
    Private last_active_ms As Int64
    Private pending_counter As UInt32

    Public Sub New(ByVal idle_timeout_ms As Int64)
        Me.idle_timeout_ms = idle_timeout_ms
        If thread_safe Then
            lock = New slimlock.monitorlock()
        Else
            lock = New broken_lock()
        End If
        reset()
    End Sub

    Public Sub New()
        Me.New(npos)
    End Sub

    Default Public ReadOnly Property invoke(ByVal has_data_this_round As Boolean) As event_comb
        Get
            Return New event_comb(Function() As Boolean
                                      Dim pending_time_ms As Int64 = 0
                                      Dim last_ms As Int64 = 0
                                      If Not record(has_data_this_round, pending_time_ms, last_ms) Then
                                          Return goto_end()
                                      End If
                                      If idle_timeout_ms >= 0 Then
                                          Dim remaining_ms As Int64 = idle_timeout_ms - (nowadays.milliseconds() - last_ms)
                                          If remaining_ms <= 0 Then
                                              Return False
                                          End If
                                          pending_time_ms = min(pending_time_ms, remaining_ms)
                                      End If
                                      Return waitfor(pending_time_ms) AndAlso
                                                 goto_end()
                                  End Function)
        End Get
    End Property

    Private Function record(ByVal has_data_this_round As Boolean,
                            ByRef pending_time_ms As Int64,
                            ByRef last_ms As Int64) As Boolean
        If has_data_this_round Then
            reset()
            Return False
        End If
        lock.wait()
        last_ms = last_active_ms
        If suppress.pending_io_punishment.true_() Then
            pending_time_ms = 0
        Else
            If pending_counter < constants.max_pending_punishment Then
                pending_counter += uint32_1
            End If
            pending_time_ms = constants.io_pending_wait_ms
            If pending_counter > constants.min_pending_punishment Then
                pending_time_ms += (pending_counter - constants.min_pending_punishment) *
                                   max(timeslice_length_ms \ 2, 1)
            End If
        End If
        lock.release()
        Return True
    End Function

    Public Function record(ByVal has_data_this_round As Boolean,
                           ByRef pending_time_ms As Int64) As Boolean
        Dim last_ms As Int64 = 0
        Return record(has_data_this_round, pending_time_ms, last_ms)
    End Function

    Public Sub reset()
        lock.wait()
        pending_counter = 0
        last_active_ms = nowadays.milliseconds()
        lock.release()
    End Sub
End Class
