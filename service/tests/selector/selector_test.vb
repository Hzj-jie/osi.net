
Imports System.Threading
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utils
Imports osi.root.procedure
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.constants
Imports osi.service.selector

Public Class selector_test
    Inherits multithreading_case_wrapper

    Private Shadows Const thread_count As Int32 = 64

    Public Sub New()
        MyBase.New(repeat(New singleton_case(),
                          64 * If(isdebugbuild(), 1, 4)),
                   thread_count * If(isdebugbuild(), 1, 4))
    End Sub

    Private Class singleton_case
        Inherits [case]

        Private Class test_class
            Inherits cd_object(Of test_class)

            Private ReadOnly inited As ref(Of singleentry)
            Private ReadOnly p As Int32

            Public Sub New(ByVal p As Int32)
                MyBase.New()
                Me.p = p
                Me.inited = New ref(Of singleentry)()
            End Sub

            Public Shared Operator +(ByVal i As test_class) As Int32
                If i Is Nothing Then
                    Return 0
                Else
                    Return i.p
                End If
            End Operator

            Public Function initialized() As Boolean
                Return inited.in_use()
            End Function

            Public Shared Function create(ByVal p As Int32, ByRef o As test_class) As Boolean
                o = New test_class(p)
                sleep(rnd_int(0, seconds_to_milliseconds(10)))
                assert(o.inited.mark_in_use())
                Return True
            End Function
        End Class

        Private Const max_key As Int32 = (thread_count >> 1)
        Private Const min_key As Int32 = 0
        Private ReadOnly s As selector(Of test_class, Int32)

        Public Sub New()
            s = make_selector(make_allocator(Of test_class, Int32)(AddressOf test_class.create))
        End Sub

        Public Overrides Function run() As Boolean
            Dim i As Int32 = 0
            Dim p As test_class = Nothing
            i = rnd_int(min_key, max_key)
            assertion.is_true(s.select(i, p))
            If assertion.is_not_null(p) Then
                assertion.is_true(p.initialized())
                assertion.equal(+p, i)
            End If
            assertion.less_or_equal(test_class.constructed(), CUInt(max_key - min_key))
            assertion.equal(test_class.destructed(), uint32_0)
            Return True
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class singleton_unit_test
    <attributes.test>
    Private Shared Sub allocate_preserves_output_and_caches_result()
        Const workers As Int32 = 16

        Dim fail_calls As Int32 = 0
        Dim failing As singleton(Of String, Int32) = make_singleton(
            make_allocator(Of String, Int32)(Function(ByVal p As Int32, ByRef o As String) As Boolean
                                                 Interlocked.Increment(fail_calls)
                                                 o = "clobbered"
                                                 sleep(10)
                                                 Return False
                                             End Function),
            7)
        Using ready As New CountdownEvent(workers), go As New ManualResetEvent(False)
            Dim threads(workers - 1) As Thread
            For i As Int32 = 0 To workers - 1
                threads(i) = New Thread(Sub()
                                            ready.Signal()
                                            go.WaitOne()
                                            Dim out_val As String = "keep"
                                            assertion.is_false(failing.allocate(out_val))
                                            assertion.equal(out_val, "keep")
                                        End Sub)
                threads(i).Start()
            Next
            ready.Wait()
            go.Set()
            For i As Int32 = 0 To workers - 1
                threads(i).Join()
            Next
        End Using
        assertion.equal(fail_calls, 1)

        Dim sel_calls As Int32 = 0
        Dim sel As selector(Of String, Int32) = make_selector(
            make_allocator(Of String, Int32)(Function(ByVal p As Int32, ByRef o As String) As Boolean
                                                 Interlocked.Increment(sel_calls)
                                                 o = "clobbered"
                                                 Return False
                                             End Function))
        Dim sel_out As String = "keep"
        assertion.is_false(sel.select(1, sel_out))
        assertion.equal(sel_out, "keep")
        assertion.is_false(sel.select(1, sel_out))
        assertion.equal(sel_out, "keep")
        assertion.equal(sel_calls, 1)

        Dim int_failing As singleton(Of Int32, Int32) = make_singleton(
            make_allocator(Of Int32, Int32)(Function(ByVal p As Int32, ByRef o As Int32) As Boolean
                                                o = 0
                                                Return False
                                            End Function),
            0)
        Dim int_out As Int32 = 42
        assertion.is_false(int_failing.allocate(int_out))
        assertion.equal(int_out, 42)

        Dim ok_calls As Int32 = 0
        Dim succeeding As singleton(Of String, Int32) = make_singleton(
            make_allocator(Of String, Int32)(Function(ByVal p As Int32, ByRef o As String) As Boolean
                                                 Interlocked.Increment(ok_calls)
                                                 sleep(10)
                                                 o = "created:" + p.ToString()
                                                 Return True
                                             End Function),
            9)
        Using ready As New CountdownEvent(workers), go As New ManualResetEvent(False)
            Dim threads(workers - 1) As Thread
            For i As Int32 = 0 To workers - 1
                threads(i) = New Thread(Sub()
                                            ready.Signal()
                                            go.WaitOne()
                                            Dim out_val As String = "stale"
                                            assertion.is_true(succeeding.allocate(out_val))
                                            assertion.equal(out_val, "created:9")
                                        End Sub)
                threads(i).Start()
            Next
            ready.Wait()
            go.Set()
            For i As Int32 = 0 To workers - 1
                threads(i).Join()
            Next
        End Using
        assertion.equal(ok_calls, 1)
    End Sub

    Private Sub New()
    End Sub
End Class
