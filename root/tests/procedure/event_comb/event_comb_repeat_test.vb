
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root
Imports osi.root.procedure
Imports osi.root.utt

Public Class event_comb_repeat_test
    Inherits utt.event_comb_case

    Public Overrides Function create() As event_comb
        Const size As Int32 = 1024
        Dim i As Int32 = 0
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  i = 0
                                  ec = event_comb.succeeded(Sub()
                                                                i += 1
                                                            End Sub).repeat(size)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(i, size)
                                  i = 0
                                  ec = event_comb.one_step(Function() As Boolean
                                                               i += 1
                                                               Return False
                                                           End Function).repeat(size)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_false(ec.end_result())
                                  assertion.equal(i, 1)
                                  i = 0
                                  ec = event_comb.succeeded(Sub()
                                                                i += 1
                                                            End Sub).repeat(size)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_true(ec.end_result())
                                  assertion.equal(i, size)
                                  i = 0
                                  ec = event_comb.one_step(Function() As Boolean
                                                               i += 1
                                                               Return False
                                                           End Function).repeat(size)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_false(ec.end_result())
                                  assertion.equal(i, 1)
                                  Return goto_end()
                              End Function)
    End Function
End Class

<utt.attributes.test>
Public NotInheritable Class event_comb_repeat_cancel_test
    <utt.attributes.test>
    Private Shared Sub instance_repeat_cancels_in_flight_iteration()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each block_at As Int32 In New Int32() {1, 2}
                Dim gate As New [event].signal_event()
                Try
                    Dim started As New [event].signal_event()
                    Dim inner As New connector.ref(Of event_comb)()
                    Dim calls As New lock.atomic_int()
                    Dim outer As event_comb = event_comb.of(
                        Function() As event_comb
                            If calls.increment() < block_at Then
                                Return event_comb.succeeded()
                            End If
                            Dim ec As New event_comb(Function() As Boolean
                                                         started.mark()
                                                         Return waitfor(gate) AndAlso
                                                                goto_next()
                                                     End Function,
                                                     Function() As Boolean
                                                         Return goto_end()
                                                     End Function)
                            inner.set(ec)
                            Return ec
                        End Function).repeat(10UI)
                    assert_begin(outer)
                    assertion.is_true(started.wait(2000))
                    assertion.is_true(connector.sleep_wait_until(
                        Function() Not (+inner) Is Nothing AndAlso (+inner).pending(), 1, 2000))
                    If use_timeout Then
                        outer.cancellation_control.timeout(30)
                    Else
                        outer.cancel()
                    End If
                    assertion.is_true(connector.sleep_wait_until(Function() outer.end(), 1, 2000))
                    assertion.is_false(outer.end_result())
                    assertion.is_true(connector.sleep_wait_until(Function() (+inner).end(), 1, 2000))
                    assertion.is_false((+inner).end_result())
                    assertion.equal(+calls, block_at)
                Finally
                    gate.mark()
                End Try
            Next
        Next
        connector.sleep_wait_until(Function() utils.queue_runner.size() <= constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
