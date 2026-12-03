
Option Explicit On
Option Infer Off
Option Strict On

<attributes.test>
Public NotInheritable Class host_execute_case_test
    Private NotInheritable Class tracked_case
        Inherits [case]

        Public prepare_exception As Exception
        Public run_exception As Exception
        Public prepares As Int32
        Public runs As Int32
        Public finishes As Int32

        Public Overrides Function prepare() As Boolean
            prepares += 1
            If Not prepare_exception Is Nothing Then
                Throw prepare_exception
            End If
            Return True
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

    Private Sub New()
    End Sub
End Class
