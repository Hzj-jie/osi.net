
Option Explicit On
Option Infer Off
Option Strict On

Imports System.ComponentModel
Imports System.Net
Imports System.Net.Sockets
Imports System.Threading
Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class synchronize_invoke_extension_test
    Private NotInheritable Class test_synchronize_invoke
        Inherits synchronize_invoke
        Implements IDisposable

        Private ReadOnly sync As Boolean
        Private ReadOnly delay_ms As Int32
        Private ReadOnly threads As New System.Collections.Generic.List(Of Thread)()

        Public Sub New(ByVal sync As Boolean, Optional ByVal delay_ms As Int32 = 0)
            Me.sync = sync
            Me.delay_ms = delay_ms
        End Sub

        Protected Overrides Sub push(ByVal v As Action)
            assert(Not v Is Nothing)
            Dim th As New Thread(Sub()
                                     If delay_ms > 0 Then
                                         sleep(delay_ms)
                                     End If
                                     v()
                                 End Sub)
            SyncLock threads
                threads.Add(th)
            End SyncLock
            th.Start()
        End Sub

        Protected Overrides Function synchronously() As Boolean
            Return sync
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            Dim snapshot() As Thread = Nothing
            SyncLock threads
                snapshot = threads.ToArray()
                threads.Clear()
            End SyncLock
            For i As Int32 = 0 To snapshot.Length - 1
                snapshot(i).Join()
            Next
        End Sub
    End Class

    Private NotInheritable Class throwing_synchronize_invoke
        Implements ISynchronizeInvoke

        Private NotInheritable Class async_ar
            Implements IAsyncResult

            Private ReadOnly mre As ManualResetEvent
            Public th As Thread
            Public ex As Exception
            Public value As Object

            Public Sub New()
                mre = New ManualResetEvent(False)
            End Sub

            Public Sub finish()
                assert(mre.force_set())
            End Sub

            Public Sub close()
                mre.Close()
                mre.Dispose()
            End Sub

            Public ReadOnly Property AsyncState() As Object Implements IAsyncResult.AsyncState
                Get
                    Return Nothing
                End Get
            End Property

            Public ReadOnly Property AsyncWaitHandle() As WaitHandle Implements IAsyncResult.AsyncWaitHandle
                Get
                    Return mre
                End Get
            End Property

            Public ReadOnly Property CompletedSynchronously() As Boolean Implements IAsyncResult.CompletedSynchronously
                Get
                    Return False
                End Get
            End Property

            Public ReadOnly Property IsCompleted() As Boolean Implements IAsyncResult.IsCompleted
                Get
                    Return mre.wait(0)
                End Get
            End Property
        End Class

        Private ReadOnly throw_on_begin As Boolean

        Public Sub New(ByVal throw_on_begin As Boolean)
            Me.throw_on_begin = throw_on_begin
        End Sub

        Public ReadOnly Property InvokeRequired() As Boolean Implements ISynchronizeInvoke.InvokeRequired
            Get
                Return True
            End Get
        End Property

        Public Function BeginInvoke(ByVal method As [Delegate],
                                    ByVal args() As Object) As IAsyncResult Implements ISynchronizeInvoke.BeginInvoke
            If throw_on_begin Then
                Throw New InvalidOperationException("begin failed")
            End If
            Dim ar As New async_ar()
            Dim th As New Thread(Sub()
                                     sleep(10)
                                     Try
                                         ar.value = method.DynamicInvoke(args)
                                     Catch ex As Exception
                                         ar.ex = ex
                                     Finally
                                         ar.finish()
                                     End Try
                                 End Sub)
            ar.th = th
            th.Start()
            Return ar
        End Function

        Public Function EndInvoke(ByVal result As IAsyncResult) As Object Implements ISynchronizeInvoke.EndInvoke
            Dim ar As async_ar = DirectCast(result, async_ar)
            Try
                assert(ar.AsyncWaitHandle().wait())
                assert(Not ar.th Is Nothing)
                ar.th.Join()
            Finally
                ar.close()
            End Try
            If Not ar.ex Is Nothing Then
                Throw ar.ex
            End If
            Return ar.value
        End Function

        Public Function Invoke(ByVal method As [Delegate],
                               ByVal args() As Object) As Object Implements ISynchronizeInvoke.Invoke
            Return EndInvoke(BeginInvoke(method, args))
        End Function
    End Class

    <test>
    Private Shared Sub synchronous_invoke()
        Using si_impl As New test_synchronize_invoke(sync:=True)
            Dim si As ISynchronizeInvoke = si_impl
            Dim fn As Func(Of Int32, Int32, Int32) = Function(ByVal a As Int32, ByVal b As Int32) As Int32
                                                         Return a + b
                                                     End Function
            Dim o As New ref(Of Object)()
            Using assertion.timelimited_operation(0, 2000)
                assertion.is_true(async_sync(si.invoke(fn, New Object() {2, 3}, o)))
            End Using
            assertion.is_not_null(+o)
            assertion.equal(CInt(+o), 5)

            Using assertion.timelimited_operation(0, 2000)
                assertion.is_true(async_sync(si.invoke(fn, New Object() {7, 8}, Nothing)))
            End Using
        End Using
    End Sub

    <test>
    Private Shared Sub asynchronous_invoke()
        Using si_impl As New test_synchronize_invoke(sync:=False, delay_ms:=15)
            Dim si As ISynchronizeInvoke = si_impl
            Dim caller_thread_id As Int32 = Thread.CurrentThread.ManagedThreadId()
            Dim ran_thread_id As Int32 = caller_thread_id
            Dim fn As Func(Of Int32, Int32, Int32) = Function(ByVal a As Int32, ByVal b As Int32) As Int32
                                                         ran_thread_id = Thread.CurrentThread.ManagedThreadId()
                                                         Return a * b
                                                     End Function
            Dim o As New ref(Of Object)()
            Using assertion.timelimited_operation(0, 2000)
                assertion.is_true(async_sync(si.invoke(fn, New Object() {4, 6}, o)))
            End Using
            assertion.not_equal(ran_thread_id, caller_thread_id)
            assertion.is_not_null(+o)
            assertion.equal(CInt(+o), 24)
        End Using
    End Sub

    <test>
    Private Shared Sub null_inputs_fail_without_overwriting_output()
        Dim sentinel As New Object()
        Dim o As New ref(Of Object)(sentinel)
        Dim null_si As ISynchronizeInvoke = Nothing
        Dim fn As Func(Of Int32) = Function() As Int32
                                       Return 1
                                   End Function
        assertion.is_false(async_sync(null_si.invoke(fn, Nothing, o)))
        assertion.reference_equal(+o, sentinel)

        Using si_impl As New test_synchronize_invoke(sync:=True)
            Dim si As ISynchronizeInvoke = si_impl
            assertion.is_false(async_sync(si.invoke(Nothing, Nothing, o)))
            assertion.reference_equal(+o, sentinel)
        End Using
    End Sub

    <test>
    Private Shared Sub exceptions_fail_without_overwriting_output()
        Dim sentinel As New Object()
        Dim o As New ref(Of Object)(sentinel)
        Dim fn As Func(Of Int32) = Function() As Int32
                                       Throw New InvalidOperationException("delegate failed")
                                   End Function

        Dim begin_throw As ISynchronizeInvoke = New throwing_synchronize_invoke(throw_on_begin:=True)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_false(async_sync(begin_throw.invoke(fn, Nothing, o)))
        End Using
        assertion.reference_equal(+o, sentinel)

        Dim end_throw As ISynchronizeInvoke = New throwing_synchronize_invoke(throw_on_begin:=False)
        Using assertion.timelimited_operation(0, 2000)
            assertion.is_false(async_sync(end_throw.invoke(fn, Nothing, o)))
        End Using
        assertion.reference_equal(+o, sentinel)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class webrequest_extension_test
    <test>
    Private Shared Sub http_web_request_get_response_rejects_null_request_or_result_without_sending()
        Dim null_req As HttpWebRequest = Nothing
        Dim r As New ref(Of HttpWebResponse)()
        assertion.is_false(async_sync(null_req.get_response(r)))
        assertion.is_null(+r)

        Dim port As UInt16 = rnd_port()
        Dim listener As New TcpListener(IPAddress.Loopback, port)
        listener.Start()
        Try
#Disable Warning SYSLIB0014
            Dim req As HttpWebRequest = WebRequest.CreateHttp(strcat("http://127.0.0.1:", port, "/"))
#Enable Warning SYSLIB0014
            Using assertion.timelimited_operation(0, 2000)
                assertion.is_false(async_sync(req.get_response(DirectCast(Nothing, ref(Of HttpWebResponse)))))
            End Using
            assertion.is_false(listener.Pending())
        Finally
            listener.Stop()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
