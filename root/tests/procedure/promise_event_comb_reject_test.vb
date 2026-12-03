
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

    <test>
    Private Shared Sub delayed_settlement_after_timeout_or_cancel_preserves_result()
        Dim res1 As Action(Of Object) = Nothing
        Dim rej1 As Action(Of Object) = Nothing
        Dim p1 As New promise(Sub(ByVal res As Action(Of Object), ByVal rej As Action(Of Object))
                                  res1 = res
                                  rej1 = rej
                              End Sub)
        Dim r1 As New ref(Of Int32)(77)
        assertion.is_false(async_sync(event_comb.from(p1, r1), 20))
        res1(123)
        sleep(30)
        assertion.equal(+r1, 77)

        Dim res2 As Action(Of Object) = Nothing
        Dim rej2 As Action(Of Object) = Nothing
        Dim p2 As New promise(Sub(ByVal res As Action(Of Object), ByVal rej As Action(Of Object))
                                  res2 = res
                                  rej2 = rej
                              End Sub)
        Dim r2 As New ref(Of Int32)(88)
        assertion.is_false(async_sync(event_comb.from(p2, r2), 20))
        rej2(New Exception("late"))
        sleep(30)
        assertion.equal(+r2, 88)

        Dim res3 As Action(Of Object) = Nothing
        Dim rej3 As Action(Of Object) = Nothing
        Dim p3 As New promise(Sub(ByVal res As Action(Of Object), ByVal rej As Action(Of Object))
                                  res3 = res
                                  rej3 = rej
                              End Sub)
        Dim r3 As New ref(Of String)("keep-resolve")
        Dim ec3 As event_comb = event_comb.from(p3, r3)
        assert_begin(ec3)
        assertion.is_true(sleep_wait_until(Function() ec3.pending(), 1, 2000))
        ec3.cancel()
        assertion.is_true(sleep_wait_until(Function() ec3.end(), 1, 2000))
        res3("overwrite")
        sleep(30)
        assertion.equal(+r3, "keep-resolve")

        Dim res4 As Action(Of Object) = Nothing
        Dim rej4 As Action(Of Object) = Nothing
        Dim p4 As New promise(Sub(ByVal res As Action(Of Object), ByVal rej As Action(Of Object))
                                  res4 = res
                                  rej4 = rej
                              End Sub)
        Dim r4 As New ref(Of String)("keep-reject")
        Dim ec4 As event_comb = event_comb.from(p4, r4)
        assert_begin(ec4)
        assertion.is_true(sleep_wait_until(Function() ec4.pending(), 1, 2000))
        ec4.cancel()
        assertion.is_true(sleep_wait_until(Function() ec4.end(), 1, 2000))
        rej4(New Exception("late"))
        sleep(30)
        assertion.equal(+r4, "keep-reject")

        Dim r_rej As New ref(Of Int32)(55)
        assertion.is_false(async_sync(event_comb.from(
            New promise(Sub(ByVal res As Action(Of Object), ByVal rej As Action(Of Object))
                            rej(New Exception("err"))
                        End Sub),
            r_rej)))
        assertion.equal(+r_rej, 0)

        assertion.is_true(async_sync(event_comb.from(Of Int32)(promise.resolve(9), Nothing)))
        assertion.is_false(async_sync(event_comb.from(Of Int32)(
            New promise(Sub(ByVal res As Action(Of Object), ByVal rej As Action(Of Object))
                            rej(New Exception("err"))
                        End Sub),
            Nothing)))
    End Sub

    Private Sub New()
    End Sub
End Class
