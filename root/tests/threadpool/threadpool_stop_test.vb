
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.threadpool
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class threadpool_stop_test
    Private Shared Sub verify_concurrent_stop(ByVal push_fn As Func(Of Action, Boolean),
                                              ByVal stop_fn As Func(Of Boolean),
                                              ByVal stopping_fn As Func(Of Boolean),
                                              ByVal join_fn As Func(Of Int64, Boolean))
        Using job_started As New ManualResetEvent(False),
              release_job As New ManualResetEvent(False),
              start_stop As New ManualResetEvent(False)
            assertion.is_true(push_fn(Sub()
                                          assertion.is_true(job_started.Set())
                                          assertion.is_true(release_job.WaitOne(5000))
                                      End Sub))
            assertion.is_true(job_started.WaitOne(5000))

            Dim r1 As Boolean = False
            Dim r2 As Boolean = False
            Dim ex1 As Exception = Nothing
            Dim ex2 As Exception = Nothing
            Dim t1 As New Thread(Sub()
                                     assertion.is_true(start_stop.WaitOne(5000))
                                     Try
                                         r1 = stop_fn()
                                     Catch ex As Exception
                                         ex1 = ex
                                     End Try
                                 End Sub)
            Dim t2 As New Thread(Sub()
                                     assertion.is_true(start_stop.WaitOne(5000))
                                     Try
                                         r2 = stop_fn()
                                     Catch ex As Exception
                                         ex2 = ex
                                     End Try
                                 End Sub)
            t1.Start()
            t2.Start()
            assertion.is_true(start_stop.Set())
            Thread.Sleep(5)
            assertion.is_true(release_job.Set())
            assertion.is_true(t1.Join(5000))
            assertion.is_true(t2.Join(5000))

            assertion.is_null(ex1)
            assertion.is_null(ex2)
            assertion.is_true(r1 Xor r2)
            assertion.is_true(stopping_fn())
            assertion.is_false(stop_fn())
            assertion.is_true(join_fn(5000))
        End Using
    End Sub

    <test>
    Private Shared Sub slimqless2_threadpool_concurrent_stop_returns_true_once()
        For i As Int32 = 0 To 7
            Dim tp As New slimqless2_threadpool()
            verify_concurrent_stop(AddressOf tp.push, AddressOf tp.[stop], AddressOf tp.stopping, AddressOf tp.join)
        Next
    End Sub

    <test>
    Private Shared Sub slimheapless_threadpool_concurrent_stop_returns_true_once()
        For i As Int32 = 0 To 7
            Dim tp As New slimheapless_threadpool()
            verify_concurrent_stop(AddressOf tp.push, AddressOf tp.[stop], AddressOf tp.stopping, AddressOf tp.join)
        Next
    End Sub

    <test>
    Private Shared Sub qless_threadpool_concurrent_stop_returns_true_once()
        For i As Int32 = 0 To 7
            Dim tp As New qless_threadpool()
            verify_concurrent_stop(AddressOf tp.push, AddressOf tp.[stop], AddressOf tp.stopping, AddressOf tp.join)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
