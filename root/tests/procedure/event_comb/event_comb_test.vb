
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.connector

Public Class event_comb_test
    Inherits multithreading_case_wrapper

    Private Shared ReadOnly thread_count As Int32

    Shared Sub New()
        thread_count = 4 * If(isdebugbuild(), 1, 2)
    End Sub

    Public Sub New()
        MyBase.New(New event_comb_single_test(False), thread_count)
    End Sub
End Class

Public Class event_comb_single_test
    Inherits repeat_case_wrapper

    Private Const busy_wait_ms As Int32 = 1
    Private Const sleep_wait_ms As Int32 = 0
    Private Shared ReadOnly size As Int64

    Shared Sub New()
        size = 1024 * If(isdebugbuild(), 1, 16)
    End Sub

    Friend Sub New(ByVal strict_time_limited As Boolean)
        MyBase.New(New event_comb_case(busy_wait_ms, sleep_wait_ms, strict_time_limited), size)
    End Sub

    Public Sub New()
        Me.New(True)
    End Sub
End Class

<attributes.test>
Public NotInheritable Class event_comb_async_operation_counter_test
    Private Shared Function unfinished_iasyncresult_count() As Int64
        Dim total As Int64 = counter.count()
        For i As Int64 = 0 To total - 1
            Dim s As counter.snapshot = counter._counter_collection.snapshot(i)
            If Not s Is Nothing AndAlso s.name = "UNFINISHED_IASYNCRESULT" Then
                Return +s.count
            End If
        Next
        assertion.is_true(False, "UNFINISHED_IASYNCRESULT counter not found")
        Return 0
    End Function

    <attributes.test>
    Private Shared Sub synchronous_callback_and_throw_preserve_counter()
        Dim observed_before_cb As Int64 = -1
        Dim observed_after_cb As Int64 = -1
        Dim ec_sync As New event_comb_async_operation(
            Function(ByVal cb As AsyncCallback) As IAsyncResult
                observed_before_cb = unfinished_iasyncresult_count()
                cb(Nothing)
                observed_after_cb = unfinished_iasyncresult_count()
                Return Nothing
            End Function,
            Sub(ByVal ar As IAsyncResult)
            End Sub)
        assertion.is_true(async_sync(ec_sync))
        assertion.more_or_equal(observed_before_cb, 1L)
        assertion.more_or_equal(observed_after_cb, 0L)

        For i As Int32 = 0 To 19
            Dim ec_cb_throw As New event_comb_async_operation(
                Function(ByVal cb As AsyncCallback) As IAsyncResult
                    cb(Nothing)
                    Throw New InvalidOperationException("after sync callback")
                End Function,
                Sub(ByVal ar As IAsyncResult)
                End Sub)
            assertion.is_false(async_sync(ec_cb_throw))
            assertion.more_or_equal(unfinished_iasyncresult_count(), 0L)

            Dim ec_throw As New event_comb_async_operation(
                Function(ByVal cb As AsyncCallback) As IAsyncResult
                    Throw New InvalidOperationException("before callback")
                End Function,
                Sub(ByVal ar As IAsyncResult)
                End Sub)
            assertion.is_false(async_sync(ec_throw))
            assertion.more_or_equal(unfinished_iasyncresult_count(), 0L)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
