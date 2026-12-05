
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.dns

Public NotInheritable Class connectivity_test
    Inherits event_comb_case

    Private Shared ReadOnly bad_hosts() As String

    Shared Sub New()
        bad_hosts = {"this.is.not.a.domain", "this.is.also.not.a.domain"}
    End Sub

    Public Overrides Function create() As event_comb
        Dim r As ref(Of connectivity.result_t) = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  r.renew()
                                  ec = connectivity.check(r, bad_hosts)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(+r, connectivity.result_t.fail)

                                  ec = connectivity.check(r, bad_hosts.append(connectivity.golden_hosts.as_array()))
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(+r, connectivity.result_t.partial_accessible)

                                  ec = connectivity.check_if_needed(r)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(+r, connectivity.result_t.accessible)
                                  Return goto_end()
                              End Function)
    End Function
End Class

<attributes.test>
Public NotInheritable Class connectivity_host_validation_test
    <attributes.test>
    Private Shared Sub handles_empty_null_and_ipv6_hosts_without_throwing()
        Dim r As New ref(Of connectivity.result_t)()
        assertion.is_true(async_sync(connectivity.check(r, const_array.elements(""))))
        assertion.equal(+r, connectivity.result_t.fail)

        r.set(connectivity.result_t.accessible)
        assertion.is_true(async_sync(connectivity.check(r, const_array.elements(DirectCast(Nothing, String)))))
        assertion.equal(+r, connectivity.result_t.fail)

        r.set(connectivity.result_t.accessible)
        assertion.is_true(async_sync(connectivity.check(r, const_array.elements(Of String)())))
        assertion.equal(+r, connectivity.result_t.fail)

        assertion.is_true(async_sync(connectivity.check(r, const_array.elements("::1")), seconds_to_milliseconds(5)))
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class connectivity_cancel_test
    <attributes.test>
    Private Shared Sub check_and_check_if_needed_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim ops() As Func(Of ref(Of connectivity.result_t), event_comb) = {
                Function(ByVal r As ref(Of connectivity.result_t)) As event_comb
                    Return connectivity.check(r, const_array.elements(strcat(guid_str(), ".invalid")))
                End Function,
                Function(ByVal r As ref(Of connectivity.result_t)) As event_comb
                    Return connectivity.check(r)
                End Function,
                Function(ByVal r As ref(Of connectivity.result_t)) As event_comb
                    Return connectivity.check_if_needed(r, 0)
                End Function
            }
            For Each op As Func(Of ref(Of connectivity.result_t), event_comb) In ops
                Dim r As New ref(Of connectivity.result_t)(connectivity.result_t.partial_dns_resolvable)
                Dim ec As event_comb = op(r)
                Using assertion.timelimited_operation(0, 3000)
                    assert_begin(ec)
                    If use_timeout Then
                        ec.cancellation_control.timeout(10)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    If Not ec.end_result() Then
                        assertion.equal(+r, connectivity.result_t.partial_dns_resolvable)
                    End If
                End Using
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
