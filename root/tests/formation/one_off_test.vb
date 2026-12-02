
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utt

<Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1001:TypesThatOwnDisposableFieldsShouldBeDisposable")>
Public NotInheritable Class one_off_test
    Inherits [case]

    Private ReadOnly x As New one_off(Of Object)()
    Private ReadOnly mre As New ManualResetEvent(False)
    Private ReadOnly suc_times As New atomic_int()
    Private ReadOnly read_thread_count As New atomic_int()
    Private ReadOnly running As New atomic_bool()
    Private is_get As Boolean

    Private Sub read_thread()
        read_thread_count.increment()
        While +running
            assert(mre.WaitOne())
            If is_get Then
                If x.get(Nothing) Then
                    suc_times.increment()
                End If
            Else
                If x.set(New Object()) Then
                    suc_times.increment()
                End If
            End If
        End While
        read_thread_count.decrement()
    End Sub

    Private Sub run_case()
        Const thread_count As Int32 = 8
        Const times As Int32 = 1024
        Dim threads(thread_count - 1) As Thread
        assert(running.init_state())
        running.set(True)
        Try
            For i As Int32 = 0 To thread_count - 1
                Dim t As New Thread(AddressOf read_thread)
                t.Start()
                threads(i) = t
            Next
            assertion.is_true(timeslice_sleep_wait_until(Function() As Boolean
                                                             Return (+read_thread_count) = thread_count
                                                         End Function,
                                                   seconds_to_milliseconds(10)))
            suc_times.exchange(0)
            If Not is_get Then
                assertion.is_true(x.set(New Object()))
            End If
            For i As Int32 = 0 To times - 1
                If is_get Then
                    assertion.is_true(x.set(New Object()))
                Else
                    assertion.is_true(x.get(Nothing))
                End If
                assert(mre.Set())
                lazy_wait_when(Function() As Boolean
                                   If is_get Then
                                       Return x.has()
                                   Else
                                       Return Not x.has()
                                   End If
                               End Function)
                assert(mre.Reset())
            Next
        Finally
            running.set(False)
            assert(mre.Set())
            For i As Int32 = 0 To thread_count - 1
                If Not threads(i) Is Nothing Then
                    threads(i).Join()
                End If
            Next
            assert(mre.Reset())
        End Try
        assertion.equal(+read_thread_count, 0)
        assertion.equal(+suc_times, times)
        If Not is_get Then
            assertion.is_true(x.get(Nothing))
        End If
        assertion.is_false(x.has())
    End Sub

    Private Shared Sub tostring_does_not_consume()
        Dim o As one_off(Of String) = one_off.[New]("hello")
        assertion.equal(o.ToString(), "hello")
        assertion.equal(o.ToString(), "hello")
        assertion.is_true(o.has())
        Dim v As String = Nothing
        assertion.is_true(o.get(v))
        assertion.equal(v, "hello")
        assertion.is_false(o.has())
        assertion.equal(o.ToString(), "")
    End Sub

    Public Overrides Function run() As Boolean
        tostring_does_not_consume()
        is_get = True
        run_case()
        is_get = False
        run_case()
        Return True
    End Function

    Protected Overrides Sub Finalize()
        mre.Close()
        mre.Dispose()
        MyBase.Finalize()
    End Sub
End Class
