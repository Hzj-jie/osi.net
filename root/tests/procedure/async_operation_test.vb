
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class async_operation_test
    Private NotInheritable Class fake_async_result
        Implements IAsyncResult

        Public ReadOnly Property AsyncState As Object Implements IAsyncResult.AsyncState
            Get
                Return Nothing
            End Get
        End Property

        Public ReadOnly Property AsyncWaitHandle As WaitHandle Implements IAsyncResult.AsyncWaitHandle
            Get
                Return Nothing
            End Get
        End Property

        Public ReadOnly Property CompletedSynchronously As Boolean Implements IAsyncResult.CompletedSynchronously
            Get
                Return True
            End Get
        End Property

        Public ReadOnly Property IsCompleted As Boolean Implements IAsyncResult.IsCompleted
            Get
                Return True
            End Get
        End Property
    End Class

    Private Shared Function async_operation_count() As Int64
        Dim total As Int64 = counter.count()
        For i As Int64 = 0 To total - 1
            Dim s As counter.snapshot = counter._counter_collection.snapshot(i)
            If Not s Is Nothing AndAlso s.name = "ASYNC_OPERATION_COUNT" Then
                Return +s.count
            End If
        Next
        assertion.is_true(False, "ASYNC_OPERATION_COUNT counter not found")
        Return 0
    End Function

    <test>
    <reserved_processors(max_int16)>
    Private Shared Sub synchronous_throw_null_and_force_finish_preserve_counter()
        RuntimeHelpers.RunClassConstructor(GetType(async_operation).TypeHandle)
        Dim baseline As Int64 = async_operation_count()
        assertion.more_or_equal(baseline, 0L)

        ' 1) Synchronous callback returning a valid IAsyncResult.
        Dim before_cb As Int64 = -1
        Dim after_cb As Int64 = -1
        Dim r1 As New ref(Of Int32)()
        Dim op1 As async_operation = async_operation.ctor(
            Function(ByRef cb As AsyncCallback, ByRef st As Object) As IAsyncResult
                Dim ar As IAsyncResult = New fake_async_result()
                before_cb = async_operation_count()
                cb(ar)
                after_cb = async_operation_count()
                Return ar
            End Function,
            Function(ByRef ar As IAsyncResult) As Int32
                Return 42
            End Function,
            Nothing,
            r1,
            "sync_valid")
        assertion.equal(before_cb, baseline + 1L)
        assertion.equal(after_cb, baseline)
        assertion.equal(async_operation_count(), baseline)
        assertion.is_true(op1.begin_succeeded())
        assertion.is_true(op1.finished())
        assertion.equal(+r1, 42)

        ' 2) Synchronous callback followed by begin returning Nothing.
        Dim r2 As New ref(Of Int32)()
        Dim op2 As async_operation = async_operation.ctor(
            Function(ByRef cb As AsyncCallback, ByRef st As Object) As IAsyncResult
                before_cb = async_operation_count()
                cb(New fake_async_result())
                after_cb = async_operation_count()
                Return Nothing
            End Function,
            Function(ByRef ar As IAsyncResult) As Int32
                Return 7
            End Function,
            Nothing,
            r2,
            "sync_null")
        assertion.equal(before_cb, baseline + 1L)
        assertion.equal(after_cb, baseline)
        assertion.equal(async_operation_count(), baseline)
        assertion.is_false(op2.begin_succeeded())
        assertion.is_true(op2.finished())
        assertion.equal(+r2, 7)

        ' 3) Synchronous callback followed by begin throwing.
        Dim r3 As New ref(Of Int32)()
        Dim op3 As async_operation = async_operation.ctor(
            Function(ByRef cb As AsyncCallback, ByRef st As Object) As IAsyncResult
                before_cb = async_operation_count()
                cb(New fake_async_result())
                after_cb = async_operation_count()
                Throw New InvalidOperationException("after callback")
            End Function,
            Function(ByRef ar As IAsyncResult) As Int32
                Return 9
            End Function,
            Nothing,
            r3,
            "sync_throw")
        assertion.equal(before_cb, baseline + 1L)
        assertion.equal(after_cb, baseline)
        assertion.equal(async_operation_count(), baseline)
        assertion.is_false(op3.begin_succeeded())
        assertion.is_true(op3.finished())
        assertion.equal(+r3, 9)

        ' 4) begin throwing before invoking callback.
        Dim r4 As New ref(Of Int32)(99)
        Dim op4 As async_operation = async_operation.ctor(
            Function(ByRef cb As AsyncCallback, ByRef st As Object) As IAsyncResult
                before_cb = async_operation_count()
                Throw New InvalidOperationException("before callback")
            End Function,
            Function(ByRef ar As IAsyncResult) As Int32
                Return 1
            End Function,
            Nothing,
            r4,
            "throw_before_cb")
        assertion.equal(before_cb, baseline + 1L)
        assertion.equal(async_operation_count(), baseline)
        assertion.is_false(op4.begin_succeeded())
        assertion.is_true(op4.finished())
        assertion.equal(+r4, 99)

        ' 5) Stalled IAsyncResult finished via force_finish() (and late callback) never double-decreases.
        Dim saved_cb As AsyncCallback = Nothing
        Dim stalled_ar As IAsyncResult = New fake_async_result()
        Dim end_calls As New atomic_int()
        Dim after_flag As New ref(Of Boolean)(True)
        Dim r5 As New ref(Of Int32)(123)
        Dim op5 As async_operation = async_operation.ctor(
            Function(ByRef cb As AsyncCallback, ByRef st As Object) As IAsyncResult
                saved_cb = cb
                Return stalled_ar
            End Function,
            Function(ByRef ar As IAsyncResult) As Int32
                end_calls.increment()
                Return 456
            End Function,
            Sub(ByRef ok As Boolean)
                after_flag.set(ok)
            End Sub,
            r5,
            "force_finish")
        assertion.is_true(op5.begin_succeeded())
        assertion.is_false(op5.finished())
        assertion.equal(async_operation_count(), baseline + 1L)

        op5.force_finish()
        op5.force_finish()
        assertion.is_true(sleep_wait_until(Function() op5.finished(), 1, seconds_to_milliseconds(5)))
        saved_cb(stalled_ar)
        assertion.equal(+end_calls, 1)
        assertion.is_false(+after_flag)
        assertion.equal(+r5, 123)
        assertion.equal(async_operation_count(), baseline)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class sync_async_null_ref_test
    <test>
    Private Shared Sub sync_async_overloads_accept_null_ref_and_preserve_sentinel_on_failure()
        Dim ran As Int32 = 0
        Dim ec As event_comb = Nothing

        ' _do(Of T, Boolean) with Nothing ref (ByRef ec and direct return).
        assertion.is_true(sync_async(Function(ByRef x As Int32) As Boolean
                                         assertion.equal(x, 7)
                                         x = 42
                                         ran += 1
                                         Return True
                                     End Function,
                                     DirectCast(Nothing, ref(Of Int32)),
                                     ec,
                                     7))
        assertion.is_true(async_sync(ec))
        assertion.equal(ran, 1)

        assertion.is_true(async_sync(sync_async(Function(ByRef x As Int32) As Boolean
                                                    x = 55
                                                    ran += 1
                                                    Return True
                                                End Function,
                                                DirectCast(Nothing, ref(Of Int32)))))
        assertion.equal(ran, 2)

        assertion.is_false(async_sync(sync_async(Function(ByRef x As Int32) As Boolean
                                                     x = 99
                                                     ran += 1
                                                     Return False
                                                 End Function,
                                                 DirectCast(Nothing, ref(Of Int32)))))
        assertion.equal(ran, 3)

        ' _do(Of T, Boolean) with non-null ref: failure preserves sentinel, success commits.
        Dim out_i As New ref(Of Int32)(-13)
        assertion.is_false(async_sync(sync_async(Function(ByRef x As Int32) As Boolean
                                                     x = 123
                                                     Return False
                                                 End Function,
                                                 out_i)))
        assertion.equal(+out_i, -13)
        assertion.is_true(async_sync(sync_async(Function(ByRef x As Int32) As Boolean
                                                    x = 123
                                                    Return True
                                                End Function,
                                                out_i)))
        assertion.equal(+out_i, 123)

        ' Func(Of T) with Nothing ref and non-null ref.
        assertion.is_true(sync_async(Function() As String
                                         ran += 1
                                         Return "ignored"
                                     End Function,
                                     DirectCast(Nothing, ref(Of String)),
                                     ec))
        assertion.is_true(async_sync(ec))
        assertion.equal(ran, 4)

        assertion.is_true(async_sync(sync_async(Function() As String
                                                    ran += 1
                                                    Return "ignored2"
                                                End Function,
                                                DirectCast(Nothing, ref(Of String)))))
        assertion.equal(ran, 5)

        Dim out_s As New ref(Of String)("init")
        assertion.is_true(async_sync(sync_async(Function() As String
                                                    Return "ok"
                                                End Function,
                                                out_s)))
        assertion.equal(+out_s, "ok")

        ' void(Of T) with Nothing ref and non-null ref.
        Dim v_del As void(Of Int32) = Sub(ByRef x As Int32)
                                          x += 10
                                          ran += 1
                                      End Sub
        assertion.is_true(sync_async(v_del, DirectCast(Nothing, ref(Of Int32)), ec, 5))
        assertion.is_true(async_sync(ec))
        assertion.equal(ran, 6)
        assertion.is_true(async_sync(sync_async(v_del, DirectCast(Nothing, ref(Of Int32)), 5)))
        assertion.equal(ran, 7)

        out_i.set(0)
        assertion.is_true(async_sync(sync_async(v_del, out_i, 5)))
        assertion.equal(+out_i, 15)

        ' Null delegates still return False on ByRef ec overloads without clobbering ec.
        Dim sentinel_ec As event_comb = event_comb.succeeded()
        ec = sentinel_ec
        assertion.is_false(sync_async(DirectCast(Nothing, _do(Of Int32, Boolean)), out_i, ec))
        assertion.reference_equal(ec, sentinel_ec)
        assertion.is_false(sync_async(DirectCast(Nothing, _do(Of Int32, Boolean)),
                                      DirectCast(Nothing, ref(Of Int32)),
                                      ec))
        assertion.reference_equal(ec, sentinel_ec)
        assertion.is_false(sync_async(DirectCast(Nothing, Func(Of Int32)), out_i, ec))
        assertion.reference_equal(ec, sentinel_ec)
        assertion.is_false(sync_async(DirectCast(Nothing, void(Of Int32)), out_i, ec))
        assertion.reference_equal(ec, sentinel_ec)
    End Sub

    Private Sub New()
    End Sub
End Class
