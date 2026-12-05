
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.resource
Imports envs = osi.root.envs

Public MustInherit Class compiler_self_test_runner
    Private Shared filter As argument(Of String)
    Private ReadOnly data() As Byte

    Protected Sub New(ByVal data() As Byte)
        assert(Not data.null_or_empty())
        Me.data = data
    End Sub

    Friend Shared Function matches_filter(ByVal name As String, ByVal filter_arg As argument(Of String)) As Boolean
        Dim pattern As String = (filter_arg Or "*")
        Return name.match_pattern(pattern) OrElse name.match_pattern(pattern + ".txt")
    End Function

    <reserved_processors(max_int16)>
    <test>
    Private Sub run()
        Dim a As New vector(Of Action)()
        tar.gen.reader_of(data).foreach(
            Sub(ByVal name As String,
                ByVal enc_precision As Double,
                ByVal content As StreamReader)
                Dim text As String = content.ReadToEnd()
                a.emplace_back(current_case.forward(
                    Sub()
                        If Not matches_filter(name, filter) Then
                            If envs.deploys.dev_env Then
                                raise_error(error_type.user, "Ignore test case ", name, " through the filter.")
                            End If
                            Return
                        End If
                        If ignore_case(name) Then
                            If envs.deploys.dev_env Then
                                raise_error(error_type.user, "Ignore test case ", name)
                            End If
                            Return
                        End If
                        If envs.deploys.dev_env Then
                            raise_error(error_type.user, "Execute test case ", name)
                        End If
                        Using with_current_file(name)
                            catch_assertion_failure(
                                Sub()
                                    Try
                                        execute(name, text)
                                    Catch ex As Exception
                                        ignore_assertion_break(ex)
                                        assertion.not_reach("Exception caught when running ", name, ", ", ex)
                                    End Try
                                End Sub,
                                Sub(ByVal msg As String)
                                    assertion.not_reach("Assertion failure happened when running ", name, ", ", msg)
                                End Sub)
                        End Using
                    End Sub))
            End Sub)
        assertions.of(a).not_empty()
        concurrency_runner.execute(+a)
    End Sub

    Protected MustOverride Sub execute(ByVal name As String, ByVal text As String)
    Protected MustOverride Function with_current_file(ByVal filename As String) As IDisposable

    Protected Overridable Function ignore_case(ByVal name As String) As Boolean
        Return False
    End Function
End Class

<test>
Public NotInheritable Class compiler_self_test_runner_filter_test
    Private Shared Function make_arg(ByVal v As Object) As argument(Of String)
        Return DirectCast(Activator.CreateInstance(GetType(argument(Of String)),
                                                   BindingFlags.Instance Or BindingFlags.NonPublic,
                                                   Nothing,
                                                   New Object() {v},
                                                   Nothing),
                          argument(Of String))
    End Function

    <test>
    Private Shared Sub matches_filter_appends_txt_after_or_default()
        Dim unset As argument(Of String) = make_arg(Nothing)
        assertion.is_true(compiler_self_test_runner.matches_filter("anything.txt", unset))
        assertion.is_true(compiler_self_test_runner.matches_filter("anything", unset))

        Dim foo As argument(Of String) = make_arg("foo")
        assertion.is_true(compiler_self_test_runner.matches_filter("foo.txt", foo))
        assertion.is_true(compiler_self_test_runner.matches_filter("foo", foo))
        assertion.is_false(compiler_self_test_runner.matches_filter("bar.txt", foo))
        assertion.is_false(compiler_self_test_runner.matches_filter("foo.txt.bak", foo))

        Dim wild As argument(Of String) = make_arg("bar_*")
        assertion.is_true(compiler_self_test_runner.matches_filter("bar_baz.txt", wild))
        assertion.is_true(compiler_self_test_runner.matches_filter("bar_baz", wild))
        assertion.is_false(compiler_self_test_runner.matches_filter("qux.txt", wild))
    End Sub

    <test>
    Private Shared Sub all_compiler_self_tests_reserve_all_processors()
        For Each t As Type In {
            GetType(b2style_self_test),
            GetType(b2style_self_compile_error_test),
            GetType(b3style_b2style_self_test),
            GetType(b3style_b2style_b3style_self_test),
            GetType(b3style_runnable_test),
            GetType(b3style_nlp_tests.b2style_self),
            GetType(b3style_nlp_tests.b2style_self_compile)
        }
            Dim cases As vector(Of [case]) = osi.root.utt.case2.create(t)
            If assertion.is_false(cases.null_or_empty(), t.FullName()) Then
                Dim i As UInt32 = 0
                While i < cases.size()
                    assertion.equal(cases(i).reserved_processors(), max_int16, t.FullName())
                    i += uint32_1
                End While
            End If
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
