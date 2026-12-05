
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class event_comb_repeat_test2
    <test>
    Private Shared Sub shared_repeat_should_repeat()
        Dim c As Int32 = 0
        assertion.is_true(async_sync(event_comb.repeat(100, Function(ByVal i As UInt32) As event_comb
                                                                Return event_comb.succeeded(Sub()
                                                                                                c += 1
                                                                                            End Sub)
                                                            End Function)))
        assertion.equal(c, 100)
    End Sub

    <test>
    Private Shared Sub shared_repeat_should_stop_after_failure()
        Dim c As Int32 = 0
        assertion.is_false(async_sync(event_comb.repeat(100, Function(ByVal i As UInt32) As event_comb
                                                                 Return event_comb.one_step(Function() As Boolean
                                                                                                c += 1
                                                                                                Return False
                                                                                            End Function)
                                                             End Function)))
        assertion.equal(c, 1)
    End Sub

    <test>
    Private Shared Sub shared_repeat_cancels_in_flight_iteration()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each block_at As UInt32 In New UInt32() {0UI, 1UI}
                Dim gate As New osi.root.event.signal_event()
                Try
                    Dim started As New osi.root.event.signal_event()
                    Dim inner As New osi.root.connector.ref(Of event_comb)()
                    Dim calls As New osi.root.lock.atomic_int()
                    Dim outer As event_comb = event_comb.repeat(
                        10UI,
                        Function(ByVal i As UInt32) As event_comb
                            calls.increment()
                            If i < block_at Then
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
                        End Function)
                    assert_begin(outer)
                    assertion.is_true(started.wait(2000))
                    assertion.is_true(osi.root.connector.sleep_wait_until(
                        Function() Not (+inner) Is Nothing AndAlso (+inner).pending(), 1, 2000))
                    If use_timeout Then
                        outer.cancellation_control.timeout(30)
                    Else
                        outer.cancel()
                    End If
                    assertion.is_true(osi.root.connector.sleep_wait_until(Function() outer.end(), 1, 2000))
                    assertion.is_false(outer.end_result())
                    assertion.is_true(osi.root.connector.sleep_wait_until(Function() (+inner).end(), 1, 2000))
                    assertion.is_false((+inner).end_result())
                    assertion.equal(+calls, CInt(block_at) + 1)
                Finally
                    gate.mark()
                End Try
            Next
        Next
        osi.root.connector.sleep_wait_until(
            Function() osi.root.utils.queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
