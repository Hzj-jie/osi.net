
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt

Public NotInheritable Class promise_test
    Inherits [case]

    Private Shared Function basic_case() As Boolean
        Const value As Int32 = 20
        Dim mre As New ManualResetEvent(False)
        Dim start_ms As Int64 = nowadays.milliseconds()
        Dim p As promise = promise.of(Sub(ByVal resolve As Action(Of Object))
                                          assert(Not stopwatch.push(20,
                                                      Sub()
                                                          resolve(value)
                                                      End Sub) Is Nothing)
                                      End Sub).
                                   then(Sub(v As Object)
                                            assertion.is_true(v.GetType().[is](Of Int32)())
                                            assertion.equal(v, value)
                                            assert(mre.force_set())
                                        End Sub)
        mre.wait_close()
        assertion.more_or_equal(nowadays.milliseconds() - start_ms, 20)
        Return True
    End Function

    Private Shared Function chain_more_case() As Boolean
        Const value1 As Int32 = 20
        Const value2 As Int32 = 30
        Dim ce As New count_event(2)
        Dim start_ms As Int64 = nowadays.milliseconds()
        Dim p As promise = promise.of(Sub(ByVal resolve As Action(Of Object))
                                          assert(Not stopwatch.push(10,
                                                      Sub()
                                                          resolve(value1)
                                                      End Sub) Is Nothing)
                                      End Sub).
                                   then(Function(v As Object) As Object
                                            assertion.is_true(v.GetType().[is](Of Int32)())
                                            assertion.equal(v, value1)
                                            assertion.equal(ce.decrement(), uint32_1)
                                            Return New promise(Sub(ByVal resolve As Action(Of Object))
                                                                   assert(Not stopwatch.push(10,
                                                                    Sub()
                                                                        resolve(value2)
                                                                    End Sub) Is Nothing)
                                                               End Sub)
                                        End Function).
                                   then(Sub(v As Object)
                                            assertion.is_true(v.GetType().[is](Of Int32)())
                                            assertion.equal(v, value2)
                                            assertion.equal(ce.decrement(), uint32_0)
                                        End Sub)
        assert(ce.wait())
        assertion.more_or_equal(nowadays.milliseconds() - start_ms, 20)
        Return True
    End Function

    Private Shared Function reject_case() As Boolean
        Const reason As Int32 = 20
        Using mre As New ManualResetEvent(False)
            Dim start_ms As Int64 = nowadays.milliseconds()
            Dim p As promise = promise.of(Sub(ByVal resolve As Action(Of Object), ByVal reject As Action(Of Object))
                                              assert(Not stopwatch.push(20,
                                                          Sub()
                                                              reject(reason)
                                                          End Sub) Is Nothing)
                                          End Sub).
                                       then(Sub(ByVal result As Object)
                                                assertion.is_true(False)
                                            End Sub,
                                            Sub(ByVal r As Object)
                                                assertion.is_true(r.GetType().[is](Of Int32)())
                                                assertion.equal(r, reason)
                                                assert(mre.force_set())
                                            End Sub)
            assert(mre.wait())
            assertion.more_or_equal(nowadays.milliseconds() - start_ms, 20)
        End Using
        Return True
    End Function

    Private Shared Function chain_more_rejects_case() As Boolean
        Const reason As Int32 = 20
        Dim ce As New count_event(2)
        Dim start_ms As Int64 = nowadays.milliseconds()
        Dim p As promise = promise.of(Sub(ByVal resolve As Action(Of Object), ByVal reject As Action(Of Object))
                                          assert(Not stopwatch.push(20,
                                                      Sub()
                                                          reject(reason)
                                                      End Sub) Is Nothing)
                                      End Sub).
                                   then(Sub(ByVal result As Object)
                                            assertion.is_true(False)
                                        End Sub,
                                        Sub(ByVal r As Object)
                                            assertion.is_true(r.GetType().[is](Of Int32)())
                                            assertion.equal(r, reason)
                                            assertion.equal(ce.decrement(), uint32_1)
                                        End Sub).
                                   then(Sub(ByVal result As Object)
                                            assertion.is_true(False)
                                        End Sub,
                                        Sub(ByVal r As Object)
                                            assertion.is_true(r.GetType().[is](Of Int32)())
                                            assertion.equal(r, reason)
                                            assertion.equal(ce.decrement(), uint32_0)
                                        End Sub)
        assert(ce.wait())
        assertion.more_or_equal(nowadays.milliseconds() - start_ms, 20)
        Return True
    End Function

    Private Shared Function share_resolve_case() As Boolean
        Const value As Int32 = 20
        Using mre As New ManualResetEvent(False)
            Dim start_ms As Int64 = nowadays.milliseconds()
            Dim p As promise = promise.of(Function() As Object
                                              Return promise.resolve(New promise(
                                                      Sub(ByVal resolve As Action(Of Object))
                                                          assert(Not stopwatch.push(10, Sub()
                                                                                            resolve(value)
                                                                                        End Sub) Is Nothing)
                                                      End Sub))
                                          End Function).
                                       then(Sub(ByVal result As Object)
                                                assertion.is_true(result.GetType().[is](Of Int32)())
                                                assertion.equal(result, value)
                                                assert(mre.force_set())
                                            End Sub)
            assert(mre.wait())
            assertion.more_or_equal(nowadays.milliseconds() - start_ms, 10)
        End Using
        Return True
    End Function

    Private Shared Function return_result_case() As Boolean
        Const value As Int32 = 20
        Dim finished As Boolean = False
        Dim p As promise = promise.of(Function() As Object
                                          Return value
                                      End Function).
                                   then(Sub(v As Object)
                                            assertion.is_true(v.GetType().[is](Of Int32)())
                                            assertion.equal(v, value)
                                            finished = True
                                        End Sub)
        assertion.is_true(finished)
        Return True
    End Function

    Private Shared Function return_promise_case() As Boolean
        Const value As Int32 = 20
        Using mre As New ManualResetEvent(False)
            Dim start_ms As Int64 = nowadays.milliseconds()
            Dim p As promise = promise.of(Function() As Object
                                              Return New promise(Sub(ByVal resolve As Action(Of Object))
                                                                     assert(Not stopwatch.push(10, Sub()
                                                                                                       resolve(value)
                                                                                                   End Sub) Is Nothing)
                                                                 End Sub)
                                          End Function).
                                       then(Sub(v As Object)
                                                assertion.is_true(v.GetType().[is](Of Int32)())
                                                assertion.equal(v, value)
                                                assert(mre.force_set())
                                            End Sub)
            assert(mre.wait())
            assertion.more_or_equal(nowadays.milliseconds() - start_ms, 10)
        End Using
        Return True
    End Function

    Private Shared Function callback_runs_outside_lock_case() As Boolean
        Dim resolve_fn As Action(Of Object) = Nothing
        Dim finished As Boolean = False
        Dim p As promise = promise.of(Sub(ByVal resolve As Action(Of Object))
                                          resolve_fn = resolve
                                      End Sub).
                                   then(Sub(ByVal v As Object)
                                            Dim t As New Thread(Sub()
                                                                    resolve_fn(2)
                                                                End Sub)
                                            t.Start()
                                            assertion.is_true(t.Join(5000))
                                            finished = True
                                        End Sub)
        resolve_fn(1)
        assertion.is_true(finished)
        Return True
    End Function

    Private Shared Function resolve_promise_locking_case() As Boolean
        Dim inner_resolve As Action(Of Object) = Nothing
        Dim inner As New promise(Sub(ByVal resolve As Action(Of Object))
                                     inner_resolve = resolve
                                 End Sub)
        Dim resolved_value As Object = Nothing
        Dim rejected_called As Boolean = False
        Dim outer As promise = promise.of(Sub(ByVal resolve As Action(Of Object), ByVal reject As Action(Of Object))
                                              resolve(inner)
                                              reject("late_error")
                                          End Sub).
                                       then(Sub(ByVal v As Object)
                                                resolved_value = v
                                            End Sub,
                                            Sub(ByVal r As Object)
                                                rejected_called = True
                                            End Sub)
        inner_resolve(42)
        assertion.is_false(rejected_called)
        assertion.equal(resolved_value, 42)

        ' Resolving an already-settled promise with an inner promise must not consume inner's then() slot.
        Dim unused_inner_resolve As Action(Of Object) = Nothing
        Dim unused_inner As New promise(Sub(ByVal resolve As Action(Of Object))
                                            unused_inner_resolve = resolve
                                        End Sub)
        Dim settled_value As Object = Nothing
        Dim p2 As promise = promise.of(Sub(ByVal resolve As Action(Of Object))
                                           resolve(1)
                                           resolve(unused_inner)
                                       End Sub).
                                    then(Sub(ByVal v As Object)
                                             settled_value = v
                                         End Sub)
        assertion.equal(settled_value, 1)
        Dim unused_val As Object = Nothing
        unused_inner.then(Sub(ByVal v As Object)
                              unused_val = v
                          End Sub)
        unused_inner_resolve(99)
        assertion.equal(unused_val, 99)
        Return True
    End Function

    Private Shared Function callback_exception_rejects_case() As Boolean
        Dim caught1 As Object = Nothing
        Dim caught2 As Object = Nothing
        Dim p As promise = promise.resolve(1).
                                   then(Function(ByVal v As Object) As Object
                                            Throw New InvalidOperationException("boom1")
                                        End Function).
                                   then(Sub(ByVal v As Object)
                                            assertion.is_true(False)
                                        End Sub,
                                        Sub(ByVal r As Object)
                                            caught1 = r
                                            Throw New InvalidOperationException("boom2")
                                        End Sub).
                                   then(Sub(ByVal v As Object)
                                            assertion.is_true(False)
                                        End Sub,
                                        Sub(ByVal r As Object)
                                            caught2 = r
                                        End Sub)
        assertion.is_not_null(caught1)
        assertion.is_true(TypeOf caught1 Is InvalidOperationException)
        assertion.equal(DirectCast(caught1, InvalidOperationException).Message(), "boom1")
        assertion.is_not_null(caught2)
        assertion.is_true(TypeOf caught2 Is InvalidOperationException)
        assertion.equal(DirectCast(caught2, InvalidOperationException).Message(), "boom2")
        Return True
    End Function

    Private Shared Function adopted_consumed_and_self_resolve_reject_case() As Boolean
        Dim consumed As promise = promise.resolve(1)
        Dim seen As Object = Nothing
        assertion.is_not_null(consumed.then(Sub(ByVal v As Object)
                                                seen = v
                                            End Sub))
        assertion.equal(seen, 1)

        Dim adopted_rejected As Boolean = False
        Dim p1 As promise = promise.of(Sub(ByVal resolve As Action(Of Object))
                                           resolve(consumed)
                                       End Sub).
                                    then(Sub(ByVal v As Object)
                                             assertion.is_true(False)
                                         End Sub,
                                         Sub(ByVal r As Object)
                                             adopted_rejected = True
                                         End Sub)
        assertion.is_true(adopted_rejected)

        Dim self_resolve As Action(Of Object) = Nothing
        Dim self_rejected As Boolean = False
        Dim self_p As New promise(Sub(ByVal resolve As Action(Of Object))
                                      self_resolve = resolve
                                  End Sub)
        assertion.is_not_null(self_p.then(Sub(ByVal v As Object)
                                              assertion.is_true(False)
                                          End Sub,
                                          Sub(ByVal r As Object)
                                              self_rejected = True
                                          End Sub))
        self_resolve(self_p)
        assertion.is_true(self_rejected)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return basic_case() AndAlso
               chain_more_case() AndAlso
               reject_case() AndAlso
               chain_more_rejects_case() AndAlso
               share_resolve_case() AndAlso
               return_result_case() AndAlso
               return_promise_case() AndAlso
               callback_runs_outside_lock_case() AndAlso
               resolve_promise_locking_case() AndAlso
               callback_exception_rejects_case() AndAlso
               adopted_consumed_and_self_resolve_reject_case()
    End Function
End Class
