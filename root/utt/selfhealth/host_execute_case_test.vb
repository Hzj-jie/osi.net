
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation

<attributes.test>
Public NotInheritable Class host_execute_case_test
    Private NotInheritable Class tracked_case
        Inherits [case]

        Public prepare_result As Boolean = True
        Public prepare_exception As Exception
        Public run_exception As Exception
        Public finish_action As Action
        Public prepares As Int32
        Public runs As Int32
        Public finishes As Int32

        Public Overrides Function prepare() As Boolean
            prepares += 1
            If Not prepare_exception Is Nothing Then
                Throw prepare_exception
            End If
            Return prepare_result
        End Function

        Public Overrides Function run() As Boolean
            runs += 1
            If Not run_exception Is Nothing Then
                Throw run_exception
            End If
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            finishes += 1
            If Not finish_action Is Nothing Then
                finish_action()
            End If
            Return True
        End Function
    End Class

    <attributes.test>
    Private Shared Sub run_throwing_exception_calls_finish_and_returns_false()
        Dim c As New tracked_case() With {.run_exception = New InvalidOperationException("run failed")}
        assertion.is_false(host.execute_case(c))
        assertion.equal(c.prepares, 1)
        assertion.equal(c.runs, 1)
        assertion.equal(c.finishes, 1)
    End Sub

    <attributes.test>
    Private Shared Sub run_throwing_disabled_calls_finish_and_returns_true()
        Dim c As New tracked_case() With {.run_exception = New utt_test_disabled("disabled in run")}
        assertion.is_true(host.execute_case(c))
        assertion.equal(c.prepares, 1)
        assertion.equal(c.runs, 1)
        assertion.equal(c.finishes, 1)
    End Sub

    <attributes.test>
    Private Shared Sub prepare_throwing_exception_skips_run_and_finish()
        Dim c As New tracked_case() With {.prepare_exception = New InvalidOperationException("prepare failed")}
        assertion.is_false(host.execute_case(c))
        assertion.equal(c.prepares, 1)
        assertion.equal(c.runs, 0)
        assertion.equal(c.finishes, 0)
    End Sub

    <attributes.test>
    Private Shared Sub prepare_throwing_disabled_skips_run_and_finish()
        Dim c As New tracked_case() With {.prepare_exception = New utt_test_disabled("disabled in prepare")}
        assertion.is_true(host.execute_case(c))
        assertion.equal(c.prepares, 1)
        assertion.equal(c.runs, 0)
        assertion.equal(c.finishes, 0)
    End Sub

    <attributes.test>
    Private Shared Sub chained_prepare_rolls_back_earlier_cases_on_false()
        Dim order As String = ""
        Dim c0 As New tracked_case() With {.finish_action = Sub()
                                                                order &= "0"
                                                            End Sub}
        Dim c1 As New tracked_case() With {.finish_action = Sub()
                                                                order &= "1"
                                                            End Sub}
        Dim c2 As New tracked_case() With {.prepare_result = False}
        Dim c3 As New tracked_case()
        assertion.is_false((New chained_case_wrapper(c0, c1, c2, c3)).prepare())
        assertion.equal(order, "10")
        assertion.equal(c0.prepares, 1)
        assertion.equal(c0.finishes, 1)
        assertion.equal(c1.prepares, 1)
        assertion.equal(c1.finishes, 1)
        assertion.equal(c2.prepares, 1)
        assertion.equal(c2.finishes, 0)
        assertion.equal(c3.prepares, 0)
        assertion.equal(c3.finishes, 0)

        Dim r0 As New tracked_case()
        Dim r1 As New tracked_case() With {.prepare_result = False}
        Dim r2 As New tracked_case()
        assertion.is_false((New rinne_case_wrapper(New chained_case_wrapper(r0, r1, r2), 2)).run())
        assertion.equal(r0.prepares, 1)
        assertion.equal(r0.runs, 0)
        assertion.equal(r0.finishes, 1)
        assertion.equal(r1.prepares, 1)
        assertion.equal(r1.runs, 0)
        assertion.equal(r1.finishes, 0)
        assertion.equal(r2.prepares, 0)
        assertion.equal(r2.runs, 0)
        assertion.equal(r2.finishes, 0)
    End Sub

    <attributes.test>
    Private Shared Sub chained_prepare_rolls_back_earlier_cases_on_exception_and_disabled()
        Dim d0 As New tracked_case()
        Dim d1 As New tracked_case() With {.prepare_exception = New InvalidOperationException("prepare failed")}
        Dim d2 As New tracked_case()
        Dim threw As Boolean = False
        Try
            Call (New chained_case_wrapper(d0, d1, d2)).prepare()
        Catch ex As InvalidOperationException
            threw = True
        End Try
        assertion.is_true(threw)
        assertion.equal(d0.prepares, 1)
        assertion.equal(d0.finishes, 1)
        assertion.equal(d1.prepares, 1)
        assertion.equal(d1.finishes, 0)
        assertion.equal(d2.prepares, 0)
        assertion.equal(d2.finishes, 0)

        Dim h0 As New tracked_case()
        Dim h1 As New tracked_case() With {.prepare_exception = New InvalidOperationException("prepare failed")}
        Dim h2 As New tracked_case()
        assertion.is_false(host.execute_case(New chained_case_wrapper(h0, h1, h2)))
        assertion.equal(h0.prepares, 1)
        assertion.equal(h0.runs, 0)
        assertion.equal(h0.finishes, 1)
        assertion.equal(h1.prepares, 1)
        assertion.equal(h1.runs, 0)
        assertion.equal(h1.finishes, 0)
        assertion.equal(h2.prepares, 0)
        assertion.equal(h2.runs, 0)
        assertion.equal(h2.finishes, 0)

        Dim s0 As New tracked_case()
        Dim s1 As New tracked_case() With {.prepare_exception = New utt_test_disabled("disabled in prepare")}
        Dim s2 As New tracked_case()
        Dim disabled_threw As Boolean = False
        Try
            Call (New chained_case_wrapper(s0, s1, s2)).prepare()
        Catch ex As utt_test_disabled
            disabled_threw = True
        End Try
        assertion.is_true(disabled_threw)
        assertion.equal(s0.prepares, 1)
        assertion.equal(s0.finishes, 1)
        assertion.equal(s1.prepares, 1)
        assertion.equal(s1.finishes, 0)
        assertion.equal(s2.prepares, 0)
        assertion.equal(s2.finishes, 0)

        Dim hs0 As New tracked_case()
        Dim hs1 As New tracked_case() With {.prepare_exception = New utt_test_disabled("disabled in prepare")}
        Dim hs2 As New tracked_case()
        assertion.is_true(host.execute_case(New chained_case_wrapper(hs0, hs1, hs2)))
        assertion.equal(hs0.prepares, 1)
        assertion.equal(hs0.runs, 0)
        assertion.equal(hs0.finishes, 1)
        assertion.equal(hs1.prepares, 1)
        assertion.equal(hs1.runs, 0)
        assertion.equal(hs1.finishes, 0)
        assertion.equal(hs2.prepares, 0)
        assertion.equal(hs2.runs, 0)
        assertion.equal(hs2.finishes, 0)
    End Sub

    <attributes.test>
    Private Shared Sub chained_all_succeed_prepares_runs_and_finishes_all()
        Dim c0 As New tracked_case()
        Dim c1 As New tracked_case()
        Dim c2 As New tracked_case()
        assertion.is_true(host.execute_case(New chained_case_wrapper(c0, c1, c2)))
        For Each c As tracked_case In {c0, c1, c2}
            assertion.equal(c.prepares, 1)
            assertion.equal(c.runs, 1)
            assertion.equal(c.finishes, 1)
        Next
    End Sub

    Private NotInheritable Class named_case
        Inherits [case]

        Public Sub New(ByVal full_name As String,
                       ByVal assembly_qualified_name As String,
                       ByVal name As String)
            MyBase.New(full_name, assembly_qualified_name, name)
        End Sub

        Public Overrides Function run() As Boolean
            Return True
        End Function
    End Class

    <attributes.test>
    Private Shared Sub select_respects_cross_name_pattern_order()
        Dim c As New named_case("osi.tests.service.bar.foo_test",
                                "osi.tests.service.bar.foo_test, osi.tests.service.bar, Version=1.0.0.0",
                                "foo_test")
        Dim info As New case_info(c.name, c)
        assertion.is_true(host.[select](Nothing, info))
        assertion.is_true(host.[select](New vector(Of String)(), info))
        assertion.is_false(host.[select](vector.of("*foo_test*", "-*service.bar.*"), info))
        assertion.is_true(host.[select](vector.of("-*foo_test*", "+osi.tests.service.bar.foo_test"), info))
        assertion.is_false(host.[select](vector.of("*foo_test*", "-*Version=1.0.0.0*"), info))
        assertion.is_false(host.[select](vector.of("*Version=1.0.0.0*", "-foo_test"), info))
        assertion.is_false(host.[select](vector.of("*other_test*", "-*unrelated*"), info))
    End Sub

    Private Sub New()
    End Sub
End Class
