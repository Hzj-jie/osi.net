
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes

Public NotInheritable Class promise_event_comb_reject_test
    Inherits osi.root.utt.event_comb_case

    Public Overrides Function create() As event_comb
        Dim start_ms As Int64 = nowadays.milliseconds()
        Dim ec As event_comb = New promise(Function() As Object
                                               Return CType(New event_comb(Function() As Boolean
                                                                               Return waitfor(10) AndAlso
                                                                               goto_next()
                                                                           End Function,
                                                                           Function() As Boolean
                                                                               Return False
                                                                           End Function), promise)
                                           End Function)
        Return New event_comb(Function() As Boolean
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  assertion.is_false(ec.end_result())
                                  assertion.more_or_equal(nowadays.milliseconds() - start_ms, 10)
                                  Return goto_end()
                              End Function)
    End Function
End Class

<test>
Public NotInheritable Class promise_event_comb_edge_test
    <test>
    Private Shared Sub from_consumed_promise_and_type_mismatch_fail_without_hanging()
        Dim consumed As promise = promise.resolve(123)
        assertion.is_not_null(consumed.then(Sub(ByVal v As Object)
                                            End Sub))
        Dim r As New ref(Of Int32)(99)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_false(async_sync(event_comb.from(consumed, r)))
        End Using

        r.set(99)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_false(async_sync(event_comb.from(promise.resolve("not-an-int"), r)))
        End Using
        assertion.equal(+r, 0)

        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(async_sync(event_comb.from(promise.resolve(42), r)))
        End Using
        assertion.equal(+r, 42)

        Dim s As New ref(Of String)("stale")
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_true(async_sync(event_comb.from(promise.resolve(Nothing), s)))
        End Using
        assertion.is_null(+s)
    End Sub

    <test>
    Private Shared Sub unwaitable_event_comb_rejects_promise_without_hanging()
        Dim ended_ec As New event_comb(Function() As Boolean
                                           Return goto_end()
                                       End Function)
        assertion.is_true(async_sync(ended_ec))
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_false(async_sync(CType(CType(ended_ec, promise), event_comb)))
        End Using

        Dim gate As New Threading.ManualResetEvent(False)
        Dim busy_ec As New event_comb(Function() As Boolean
                                          Return waitfor(gate) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return goto_end()
                                      End Function)
        assert_begin(busy_ec)
        Try
            Using assertion.timelimited_operation(0, 2000)
                assertion.is_false(async_sync(CType(CType(busy_ec, promise), event_comb)))
            End Using
        Finally
            gate.Set()
            assertion.is_true(sleep_wait_until(Function() As Boolean
                                                   Return busy_ec.end()
                                               End Function,
                                               1,
                                               2000))
            gate.Dispose()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
