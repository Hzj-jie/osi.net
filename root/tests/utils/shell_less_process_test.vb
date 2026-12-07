
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.threadpool
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class shell_less_process_start_failure_test
    <test>
    Private Shared Sub start_failure_releases_started_state_for_retry()
        Using p As New shell_less_process(False)
            p.start_info().FileName() = strcat("/nonexistent-osi-executable-", guid_str())
            Dim ex1 As Exception = Nothing
            assertion.is_false(p.start(ex1))
            assertion.is_not_null(ex1)

            Dim ex2 As Exception = Nothing
            assertion.is_false(p.start(ex2))
            assertion.is_not_null(ex2)
        End Using
    End Sub

    Private Shared Sub configure_fast_exit(ByVal p As shell_less_process)
        If osi.root.envs.os.is_windows Then
            p.start_info().FileName() = "cmd.exe"
            p.start_info().Arguments() = "/c exit 0"
        Else
            p.start_info().FileName() = "/bin/sh"
            p.start_info().Arguments() = "-c ""exit 0"""
        End If
    End Sub

    <test>
    Private Shared Sub wait_for_exit_int64_handles_extreme_negative_and_positive_timeouts()
        Using p1 As New shell_less_process(False)
            configure_fast_exit(p1)
            assertion.is_true(p1.start())
            assertion.is_true(p1.wait_for_exit(min_int64))
        End Using
        Using p2 As New shell_less_process(False)
            configure_fast_exit(p2)
            assertion.is_true(p2.start())
            assertion.is_true(p2.wait_for_exit(CLng(min_int32) - 1))
        End Using
        Using p3 As New shell_less_process(False)
            configure_fast_exit(p3)
            assertion.is_true(p3.start())
            assertion.is_true(p3.wait_for_exit(max_int64))
        End Using
    End Sub

    Private Shared Function process_exited_by_id(ByVal pid As Int32) As Boolean
        Try
            Using proc As Process = Process.GetProcessById(pid)
                Return proc.HasExited()
            End Using
        Catch ex As ArgumentException
            Return True
        Catch ex As InvalidOperationException
            Return True
        End Try
    End Function

    <test>
    Private Shared Sub dispose_terminates_running_process_and_handles_unstarted()
        Using unstarted_false As New shell_less_process(False)
        End Using
        Using unstarted_true As New shell_less_process(True)
        End Using

        Dim p As New shell_less_process(False)
        If osi.root.envs.os.is_windows Then
            p.start_info().FileName() = "cmd.exe"
            p.start_info().Arguments() = "/c ping -n 60 127.0.0.1 >nul"
        Else
            p.start_info().FileName() = "/bin/sleep"
            p.start_info().Arguments() = "60"
        End If
        assertion.is_true(p.start())
        Dim pid As Int32 = (+p).Id()
        p.dispose()
        assertion.is_true(p.disposed())
        assertion.is_true(lazy_sleep_wait_until(Function() process_exited_by_id(pid), seconds_to_milliseconds(5)))
    End Sub

    <test>
    Private Shared Sub process_quit_handles_null_exited_and_extreme_wait_ms()
        assertion.is_false(DirectCast(Nothing, Process).quit())

        Using exited_proc As New shell_less_process(False)
            configure_fast_exit(exited_proc)
            assertion.is_true(exited_proc.start())
            assertion.is_true(exited_proc.wait_for_exit(seconds_to_milliseconds(5)))
            assertion.is_true((+exited_proc).quit(0))
        End Using

        For Each wait_ms As Int64 In New Int64() {0, -2, min_int64, max_int64}
            Using p As New shell_less_process(False)
                If osi.root.envs.os.is_windows Then
                    p.start_info().FileName() = "cmd.exe"
                    p.start_info().Arguments() = "/c ping -n 60 127.0.0.1 >nul"
                Else
                    p.start_info().FileName() = "/bin/sleep"
                    p.start_info().Arguments() = "60"
                End If
                assertion.is_true(p.start(), wait_ms)
                Dim pid As Int32 = (+p).Id()
                assertion.is_true((+p).quit(wait_ms), wait_ms)
                assertion.is_true(lazy_sleep_wait_until(Function() process_exited_by_id(pid),
                                                        seconds_to_milliseconds(5)),
                                  wait_ms)
            End Using
        Next
    End Sub

    Private Shared Sub configure_stdout_stderr_exit(ByVal p As shell_less_process)
        If osi.root.envs.os.is_windows Then
            p.start_info().FileName() = "cmd.exe"
            p.start_info().Arguments() = "/c echo out1& echo out2& echo out3& echo err1>&2& echo err2>&2"
        Else
            p.start_info().FileName() = "/bin/sh"
            p.start_info().Arguments() = "-c ""printf 'out1\nout2\nout3\n'; printf 'err1\nerr2\n' >&2"""
        End If
    End Sub

    <test>
    Private Shared Sub wait_for_exit_flushes_async_stdout_and_stderr_and_supports_restart()
        Dim expected_out() As String = {"out1", "out2", "out3"}
        Dim expected_err() As String = {"err1", "err2"}
        For i As Int32 = 0 To 49
            Using p As New shell_less_process(True)
                configure_stdout_stderr_exit(p)
                Dim outs As New List(Of String)()
                Dim errs As New List(Of String)()
                AddHandler p.receive_output, Sub(ByVal s As String)
                                                 SyncLock outs
                                                     outs.Add(s)
                                                 End SyncLock
                                             End Sub
                AddHandler p.receive_error, Sub(ByVal s As String)
                                                SyncLock errs
                                                    errs.Add(s)
                                                End SyncLock
                                            End Sub
                assertion.is_true(p.start())
                If (i And 1) = 0 Then
                    assertion.is_true(p.wait_for_exit(-1))
                Else
                    assertion.is_true(p.wait_for_exit(30000))
                End If
                SyncLock outs
                    assertion.array_equal(outs.ToArray(), expected_out)
                End SyncLock
                SyncLock errs
                    assertion.array_equal(errs.ToArray(), expected_err)
                End SyncLock
            End Using
        Next

        Using p As New shell_less_process(True)
            configure_stdout_stderr_exit(p)
            Dim outs As New List(Of String)()
            Dim errs As New List(Of String)()
            AddHandler p.receive_output, Sub(ByVal s As String)
                                             SyncLock outs
                                                 outs.Add(s)
                                             End SyncLock
                                         End Sub
            AddHandler p.receive_error, Sub(ByVal s As String)
                                            SyncLock errs
                                                errs.Add(s)
                                            End SyncLock
                                        End Sub
            For r As Int32 = 0 To 1
                SyncLock outs
                    outs.Clear()
                End SyncLock
                SyncLock errs
                    errs.Clear()
                End SyncLock
                assertion.is_true(p.start())
                assertion.is_true(p.wait_for_exit(If(r = 0, 30000, -1)))
                SyncLock outs
                    assertion.array_equal(outs.ToArray(), expected_out)
                End SyncLock
                SyncLock errs
                    assertion.array_equal(errs.ToArray(), expected_err)
                End SyncLock
                If r = 0 Then
                    assertion.is_true(lazy_sleep_wait_until(Function() p.exited(), seconds_to_milliseconds(5)))
                End If
            Next
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

Public NotInheritable Class shell_less_process_test
    Inherits [case]

    Private Shared ReadOnly shell_less_process_test_exe_full_path As String
    Private Shared ReadOnly shell_less_process_test_pdb_full_path As String
    Private Shared ReadOnly shell_less_process_test_name As String

    Shared Sub New()
        shell_less_process_test_name = guid_str()
        shell_less_process_test_exe_full_path = Path.Combine(deploys.temp_folder,
                                                             strcat(shell_less_process_test_name,
                                                                    filesystem.extension_prefix,
                                                                    filesystem.extensions.executable_file))
        shell_less_process_test_pdb_full_path = Path.Combine(deploys.temp_folder,
                                                             strcat(shell_less_process_test_name,
                                                                    filesystem.extension_prefix,
                                                                    filesystem.extensions.program_database))
        assert(shell_less_process_test_exe.sync_export_exec(shell_less_process_test_exe_full_path))
        assert(shell_less_process_test_pdb.sync_export(shell_less_process_test_pdb_full_path))
    End Sub

    Private Shared Function raise_on_invoke_case() As Boolean
        Dim t As New slimqless2_runner()
        Dim p As shell_less_process = New shell_less_process(
                    True,
                    implementation_of(Of ISynchronizeInvoke).from_instance(New slimqless2_runner_synchronize_invoke(t)))
        p.start_info().FileName() = shell_less_process_test_exe_full_path
        AddHandler p.receive_error, Sub()
                                        assertion.is_true(t.running_in_current_thread())
                                    End Sub
        AddHandler p.receive_output, Sub()
                                         assertion.is_true(t.running_in_current_thread())
                                     End Sub
        AddHandler p.process_exit, Sub()
                                       assertion.is_true(t.running_in_current_thread())
                                   End Sub
        If assertion.is_true(p.start()) Then
            For i As Int32 = 0 To 100
                p.stdin().WriteLine(Convert.ToString(i))
            Next
            assertion.is_true(p.queue_quit())
            p.wait_for_exit()
            ' wait_for_exit() won't guarantee the process_exit() event has been raised, since it may run in another
            ' thread.
            assertion.is_true(lazy_sleep_wait_until(Function() p.exited(), second_milli))
        End If
        assert(t.stop())
        Return True
    End Function

    Public Overrides Function run() As Boolean
        assertion.disable_not_on_windows("embedded test binary is Windows PE .exe")
        Return raise_on_invoke_case()
    End Function
End Class
