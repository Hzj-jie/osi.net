
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class synchronize_invoke_test
    Private NotInheritable Class test_synchronize_invoke
        Inherits synchronize_invoke

        Private ReadOnly sync As Func(Of Boolean)
        Private ReadOnly push_action As Action(Of Action)

        Public Sub New(ByVal sync As Func(Of Boolean), Optional ByVal push_action As Action(Of Action) = Nothing)
            assert(Not sync Is Nothing)
            Me.sync = sync
            Me.push_action = push_action
        End Sub

        Protected Overrides Sub push(ByVal v As Action)
            assert(Not v Is Nothing)
            If Not push_action Is Nothing Then
                push_action(v)
            Else
                v()
            End If
        End Sub

        Protected Overrides Function synchronously() As Boolean
            Return sync()
        End Function
    End Class

    Private NotInheritable Class default_synchronize_invoke
        Inherits synchronize_invoke

        Protected Overrides Sub push(ByVal v As Action)
            assert(Not v Is Nothing)
            v()
        End Sub
    End Class

    <test>
    Private Shared Sub invoke_required_reflects_synchronously()
        Dim is_sync As Boolean = False
        Dim s As New test_synchronize_invoke(Function() As Boolean
                                                 Return is_sync
                                             End Function)
        assertion.is_true(s.InvokeRequired())

        is_sync = True
        assertion.is_false(s.InvokeRequired())

        is_sync = False
        assertion.is_true(s.InvokeRequired())

        assertion.is_true((New default_synchronize_invoke()).InvokeRequired())
    End Sub

    <test>
    Private Shared Sub end_invoke_disposes_async_result_without_disposing_null_wait_handle()
        Dim is_sync As Boolean = True
        Dim last_thread As Thread = Nothing
        Dim s As New test_synchronize_invoke(Function() As Boolean
                                                 Return is_sync
                                             End Function,
                                             Sub(ByVal v As Action)
                                                 last_thread = New Thread(Sub() v())
                                                 last_thread.Start()
                                             End Sub)
        For i As Int32 = 0 To 9
            Dim expected As New Object()
            Dim ar As IAsyncResult = s.BeginInvoke(Function() As Object
                                                       Return expected
                                                   End Function,
                                                   Nothing)
            If assertion.is_not_null(ar) Then
                assertion.is_true(ar.CompletedSynchronously())
                assertion.is_true(ar.IsCompleted())
                assertion.reference_equal(ar.AsyncWaitHandle(), null_wait_handle.instance)
                assertion.reference_equal(s.EndInvoke(ar), expected)
            End If
            assertion.is_true(null_wait_handle.instance.wait())
            assertion.is_true(null_wait_handle.instance.WaitOne(0))
        Next

        is_sync = False
        For i As Int32 = 0 To 4
            Dim expected As New Object()
            last_thread = Nothing
            Dim ar As IAsyncResult = s.BeginInvoke(Function() As Object
                                                       Return expected
                                                   End Function,
                                                   Nothing)
            If assertion.is_not_null(ar) Then
                assertion.is_false(ar.CompletedSynchronously())
                Dim wh As WaitHandle = ar.AsyncWaitHandle()
                assertion.is_not_null(wh)
                assertion.is_false(Object.ReferenceEquals(wh, null_wait_handle.instance))
                assertion.reference_equal(s.EndInvoke(ar), expected)
                If assertion.is_not_null(last_thread) Then
                    last_thread.Join()
                End If
                assertion.thrown(Of ObjectDisposedException)(Sub() wh.WaitOne(0))
            End If
            assertion.is_true(null_wait_handle.instance.wait())
        Next

        GC.Collect()
        GC.WaitForPendingFinalizers()
        assertion.is_true(null_wait_handle.instance.wait())
    End Sub

    <test>
    Private Shared Sub is_completed_and_repeated_end_invoke_after_dispose()
        Using started As New ManualResetEvent(False),
              release As New ManualResetEvent(False)
            Dim worker As Thread = Nothing
            Dim s As New test_synchronize_invoke(Function() As Boolean
                                                     Return False
                                                 End Function,
                                                 Sub(ByVal v As Action)
                                                     worker = New Thread(Sub() v())
                                                     worker.Start()
                                                 End Sub)
            Dim expected As New Object()
            Dim ar As IAsyncResult = s.BeginInvoke(Function() As Object
                                                       started.Set()
                                                       release.WaitOne(5000)
                                                       Return expected
                                                   End Function,
                                                   Nothing)
            Try
                If assertion.is_not_null(ar) Then
                    Dim wh As WaitHandle = ar.AsyncWaitHandle()
                    assertion.is_true(started.WaitOne(5000))
                    assertion.is_false(ar.IsCompleted())
                    release.Set()
                    assertion.is_true(wh.WaitOne(5000))
                    assertion.is_true(ar.IsCompleted())

                    Dim warn_log As String = Nothing
                    Dim excl_log As String = Nothing
                    Dim crit_log As String = error_event.capture_log(
                        error_type.critical,
                        Sub()
                            excl_log = error_event.capture_log(
                                error_type.exclamation,
                                Sub()
                                    warn_log = error_event.capture_log(
                                        error_type.warning,
                                        Sub()
                                            assertion.reference_equal(s.EndInvoke(ar), expected)
                                            assertion.is_true(ar.IsCompleted())
                                            assertion.reference_equal(s.EndInvoke(ar), expected)
                                            assertion.is_true(ar.IsCompleted())
                                        End Sub)
                                End Sub)
                        End Sub)
                    assertion.equal(warn_log, "")
                    assertion.equal(excl_log, "")
                    assertion.equal(crit_log, "")
                    If assertion.is_not_null(worker) Then
                        worker.Join()
                        worker = Nothing
                    End If
                    assertion.thrown(Of ObjectDisposedException)(Sub() wh.WaitOne(0))
                End If
            Finally
                release.Set()
                If Not worker Is Nothing Then
                    worker.Join()
                End If
            End Try
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
