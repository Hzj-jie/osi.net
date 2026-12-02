
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils

Public NotInheritable Class isolate_case_wrapper_test
    Inherits [case]

    Private Shared ReadOnly suc_cases() As [case] = {New success_case(), New success_event_comb_case()}
    Private Shared ReadOnly fail_cases() As [case] = {
        New failure_case(),
        New failure_case2(),
        New failure_event_comb_case(),
        New failure_event_comb_case2()
    }
    Private Shared ReadOnly dead_cases() As isolate_case_wrapper = {
        New assert_failed_case()
    }

    Private Shared Function exec_case(ByVal c As [case], ByVal exp As Boolean) As Boolean
        Dim cc As commandline_specified_case_wrapper = cast(Of commandline_specified_case_wrapper).from(c)
        Dim i As [case] = isolated(cc)
        assertion.is_true(i.prepare())
        assertion.is_true(i.run())
        assertion.equal(i.finish(), exp)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        For i As Int32 = 0 To suc_cases.array_size_i() - 1
            If Not exec_case(suc_cases(i), True) Then
                Return False
            End If
        Next
        For i As Int32 = 0 To fail_cases.array_size_i() - 1
            If Not exec_case(fail_cases(i), False) Then
                Return False
            End If
        Next
        For i As Int32 = 0 To dead_cases.array_size_i() - 1
            Dim c As isolate_case_wrapper = dead_cases(i)
            For r As Int32 = 0 To 1
                assertion.is_true(c.prepare())
                assertion.is_true(c.run())
                assertion.is_true(c.finish())
                assertion.is_true(c.assert_death_msg().Contains(type_info(Of assert_failed_case).name))
            Next
        Next

        Dim ue As isolate_case_wrapper = isolated(New unsatisfied_expectation_case())
        assertion.is_true(ue.prepare())
        assertion.is_true(ue.run())
        assertion.is_true(ue.finish())
        assertion.equal(ue.assertion_failures(), uint32_0)
        assertion.equal(ue.unsatisfied_expectations(), uint32_2)

        Dim re As New repeat_env_stripped_executor()
        assertion.is_true(re.prepare())
        assertion.is_true(re.run())
        assertion.is_true(re.finish())

        Return True
    End Function

    Public NotInheritable Class success_case
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_case(Sub()
                                         End Sub))
        End Sub
    End Class

    Public NotInheritable Class failure_case
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_case(Sub()
                                             assertion.is_true(False)
                                         End Sub))
        End Sub
    End Class

    Public NotInheritable Class failure_case2
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_case(Function() As Boolean
                                             Return False
                                         End Function))
        End Sub
    End Class

    Public NotInheritable Class success_event_comb_case
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_event_comb_case(AddressOf event_comb.succeeded))
        End Sub
    End Class

    Public NotInheritable Class failure_event_comb_case
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_event_comb_case(Function() As event_comb
                                                        Return New event_comb(Function() As Boolean
                                                                                  assertion.is_true(False)
                                                                                  Return goto_end()
                                                                              End Function)
                                                    End Function))
        End Sub
    End Class

    Public NotInheritable Class failure_event_comb_case2
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_event_comb_case(AddressOf event_comb.failed))
        End Sub
    End Class

    Public NotInheritable Class assert_failed_case
        Inherits isolate_case_wrapper

        Public Sub New()
            MyBase.New(New assert_failed_case_executor())
        End Sub

        Protected Overrides Function expected_return() As Int32
#If NET8_0_OR_GREATER Then
            If Not OperatingSystem.IsWindows() Then
                ' Environment.FailFast raises SIGABRT (signal 6) on Linux, resulting in exit code 128 + 6 = 134.
                Return 134
            End If
#End If
            Return constants.exit_code.assertion_failure
        End Function

        Protected Overrides Function check_results() As Boolean
            Return assertion.is_true(case_started()) AndAlso
                   assertion.is_false(case_finished()) AndAlso
                   assertion.equal(assertion_failures(), uint32_0)
        End Function

        Public NotInheritable Class assert_failed_case_executor
            Inherits commandline_specified_case_wrapper

            Public Sub New()
                MyBase.New(New delegate_case(Sub()
                                                 assert(False)
                                             End Sub))
            End Sub
        End Class
    End Class

    Public NotInheritable Class unsatisfied_expectation_case
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_case(Sub()
                                             expectation.is_true(False)
                                             expectation.equal(0, 1)
                                         End Sub))
        End Sub
    End Class

    Public NotInheritable Class repeat_env_stripped_case
        Inherits commandline_specified_case_wrapper

        Public Sub New()
            MyBase.New(New delegate_case(Sub()
                                             assertion.equal(env_vars.repeat_per_case, uint32_2)
                                             Dim ue As isolate_case_wrapper = isolated(New unsatisfied_expectation_case())
                                             assertion.is_true(ue.prepare())
                                             assertion.is_true(ue.run())
                                             assertion.is_true(ue.finish())
                                             assertion.equal(ue.assertion_failures(), uint32_0)
                                             assertion.equal(ue.unsatisfied_expectations(), uint32_2)
                                         End Sub))
        End Sub
    End Class

    Private NotInheritable Class repeat_env_stripped_executor
        Inherits osi.root.utt.exec_case

        Private ReadOnly c As [case]
        Private ReadOnly failures As atomic_int
        Private ReadOnly finished_runs As atomic_int

        Public Sub New()
            Me.New(New repeat_env_stripped_case())
        End Sub

        Private Sub New(ByVal c As [case])
            MyBase.New(envs.application_full_path,
                       String.Concat("""", c.full_name, """"),
                       ignore_error:=True,
                       expected_return:=If(envs.os.windows_major = envs.os.windows_major_t._5, 128, 0))
            Me.c = c
            Me.failures = New atomic_int()
            Me.finished_runs = New atomic_int()
            AddHandler receive_output, AddressOf received
            AddHandler receive_error, AddressOf received
        End Sub

        Public Overrides Function prepare() As Boolean
            failures.set(0)
            finished_runs.set(0)
            Return MyBase.prepare()
        End Function

        Private Sub received(ByVal s As String)
            If Not error_message.is_message_line(s, error_type.other, constants.utt.errortype_char) Then
                Return
            End If
            If s.Contains(String.Concat(", finish running ", c.full_name)) Then
                finished_runs.increment()
            ElseIf s.Contains(" assertion failure, ") Then
                failures.increment()
            End If
        End Sub

        Protected Overrides Function init_process(ByVal p As shell_less_process) As Boolean
            For Each k As String In envs.env_keys("utt", "repeat")
                p.start_info().EnvironmentVariables().Remove(k)
            Next
            p.start_info().EnvironmentVariables()("no_file_log") = "1"
            p.start_info().EnvironmentVariables()("utt_report_case_name") = "1"
            p.start_info().EnvironmentVariables()("strong_assert") = "1"
            p.start_info().EnvironmentVariables()("utt_repeat") = "2"
            p.start_info().EnvironmentVariables()("UTTREPEAT") = "2"
            Return MyBase.init_process(p)
        End Function

        Protected Overrides Function inputs() As IEnumerable(Of String)
            Return const_array.elements(newline.incode(), newline.incode()).as_array()
        End Function

        Public Overrides Function finish() As Boolean
            Return assertion.equal(finished_runs.get(), 1) And
                   assertion.equal(failures.get(), 0) AndAlso
                   MyBase.finish()
        End Function
    End Class
End Class
