
Option Explicit On
Option Infer Off
Option Strict On

Imports System.DateTime
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt

Friend NotInheritable Class callback_case
    Inherits count_case

    Private ReadOnly busy_wait_ms As Int32
    Private ReadOnly sleep_wait_ms As Int32
    Private ReadOnly check_pass_ms As Int32
    Private ReadOnly strict_time_limited As Boolean

    Public Sub New(ByVal busy_wait_ms As Int32,
                   ByVal sleep_wait_ms As Int32,
                   ByVal check_pass_ms As Int32,
                   ByVal strict_time_limited As Boolean)
        MyBase.New()
        Me.busy_wait_ms = busy_wait_ms
        Me.sleep_wait_ms = sleep_wait_ms
        Me.check_pass_ms = check_pass_ms
        Me.strict_time_limited = strict_time_limited
    End Sub

    Private Sub wait()
        Dim start_ms As Int64 = Now().milliseconds()
        strict_wait_when(Function() Now().milliseconds() - start_ms < busy_wait_ms)
        sleep(sleep_wait_ms)
    End Sub

    Private Function create_callback_action() As callback_action
        Dim i As Int32 = rnd_int(0, 2)
        Dim start_ms As Int64 = 0
        Dim rtn As callback_action = Nothing
        rtn = New callback_action(Function() As Boolean
                                                             If i = 0 Then
                                                                 wait()
                                                             End If
                                                             start_ms = nowadays.milliseconds()
                                                             Return True
                                                         End Function,
                                  Function() As Boolean
                                      Return callback_action.true_to_pass(
                                                 nowadays.milliseconds() - start_ms >= check_pass_ms)
                                  End Function,
                                  Function() As Boolean
                                      assertion.more_or_equal(nowadays.milliseconds() - start_ms,
                                                              If(os.is_nix, check_pass_ms \ 2, check_pass_ms))
                                      If strict_time_limited Then
                                          expectation.less(nowadays.milliseconds() - start_ms,
                                                           check_pass_ms + 16 * timeslice_length_ms)
                                      End If
                                      assertion.more_or_equal(ticks_to_milliseconds(rtn.check_ticks()) +
                                                              If(os.is_nix, 2, 0), start_ms)
                                      If strict_time_limited Then
                                          expectation.less(ticks_to_milliseconds(rtn.check_ticks()),
                                                           start_ms + 2 * timeslice_length_ms)
                                      End If
                                      assertion.less_or_equal(ticks_to_milliseconds(rtn.begin_ticks()),
                                                              If(os.is_nix, start_ms + 2, start_ms))
                                      assertion.more_or_equal(ticks_to_milliseconds(rtn.end_ticks()) +
                                                              If(os.is_nix, 2, 0), start_ms)

                                      assertion.more_or_equal(rtn.check_ticks() +
                                                              If(os.is_nix, timeslice_length_ticks, 0),
                                                              rtn.begin_ticks())
                                      assertion.more_or_equal(rtn.end_ticks() +
                                                              If(os.is_nix, timeslice_length_ticks, 0),
                                                              rtn.check_ticks())

                                      assertion.is_true(rtn.begin_result().true_())
                                      assertion.is_true(rtn.check_result().true_())

                                      If i = 1 Then
                                          wait()
                                      End If
                                      trigger()
                                      Return True
                                  End Function)
        Return rtn
    End Function

    Private Function timeout_ms() As Int64
        If Not strict_time_limited Then
            Return max_int64
        End If
        Dim normalize As _do(Of Int64, Int64) =
                Function(ByRef i As Int64) As Int64
                    If i < 0 Then
                        Return 0
                    End If
                    If i = 0 Then
                        Return timeslice_length_ms
                    End If
                    Return (1 + CLng(Math.Ceiling(i / timeslice_length_ms))) * timeslice_length_ms
                End Function
        Return normalize(busy_wait_ms) +
               normalize(sleep_wait_ms) +
               normalize(check_pass_ms) +
               16 * timeslice_length_ms
    End Function

    Public Overrides Function reserved_processors() As Int16
        If strict_time_limited Then
            Return CShort(Environment.ProcessorCount())
        End If
        Return 1
    End Function

    Protected Overrides Function run_case() As Boolean
        Dim this As Int32 = trigger_times()
        assertion.is_true(async_sync(create_callback_action(), timeout_ms()))
        assertion.more(trigger_times(), this)
        Return True
    End Function
End Class
