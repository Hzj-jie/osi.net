
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.device

Public Class device_pool_test
    Inherits chained_case_wrapper

    Public Sub New()
        MyBase.New(New should_stop_once())
    End Sub

    Private Class should_stop_once
        Inherits repeat_case_wrapper

        Public Sub New()
            MyBase.New(multithreading(New run_case(), 8), 1000)
        End Sub

        Private Class run_case
            Inherits [case]

            Private ReadOnly e As ManualResetEvent
            Private d As device_pool

            Public Sub New()
                e = New ManualResetEvent(False)
            End Sub

            Public Overrides Function prepare() As Boolean
                If MyBase.prepare() Then
                    e.Reset()
                    Return True
                Else
                    Return False
                End If
            End Function

            Public Overrides Function run() As Boolean
                If multithreading_case_wrapper.thread_id = 0 Then
                    d = device_pool.new_for_test()
                    Dim i As New atomic_int()
                    AddHandler d.closing, Sub()
                                              assertion.equal(i.increment(), 1)
                                          End Sub
                    assert(e.Set())
                Else
                    assert(e.WaitOne())
                    assert(Not d Is Nothing)
                    d.close()
                End If
                Return True
            End Function

            Protected Overrides Sub Finalize()
                e.Close()
                MyBase.Finalize()
            End Sub
        End Class
    End Class
End Class

<attributes.test>
Public NotInheritable Class get_all_null_callback_test
    <attributes.test>
    Private Shared Sub release_device_when_callback_returns_nothing()
        Dim pool As delay_generate_device_pool(Of Object) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As Object
                                                                               Return New Object()
                                                                           End Function),
                                             uint32_1,
                                             guid_str())
        Dim gate As New ManualResetEvent(False)
        Try
            Dim called As New atomic_int()
            Dim seen As idevice(Of Object) = Nothing
            assertion.is_true(pool.get_all(
                Function(c As idevice(Of Object)) As event_comb
                    seen = c
                    called.increment()
                    assertion.is_true(gate.WaitOne(CInt(seconds_to_milliseconds(5))))
                    Return Nothing
                End Function,
                Function() As Boolean
                    Return +called > 0
                End Function))

            assertion.equal(pool.free_count(), uint32_0)
            assertion.is_true(gate.Set())

            Dim deadline As Int64 = nowadays.milliseconds() + seconds_to_milliseconds(5)
            While (pool.free_count() < uint32_1 OrElse +called = 0) AndAlso nowadays.milliseconds() < deadline
                Thread.Yield()
            End While
            assertion.equal(+called, 1)
            assertion.equal(pool.free_count(), uint32_1)
            assertion.equal(pool.total_count(), uint32_1)

            Dim reacquired As idevice(Of Object) = Nothing
            assertion.is_true(pool.get(reacquired))
            assertion.reference_equal(reacquired, seen)
            assertion.is_true(pool.release(reacquired))
        Finally
            gate.Set()
            pool.close()
            gate.Close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
