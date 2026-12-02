
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.constructor

<test>
Partial Public NotInheritable Class wrapper_test
    Private Class test_class(Of PROTECTOR)
        Public ReadOnly t As test_class(Of PROTECTOR)

        Public Sub New()
            Me.New(Nothing)
        End Sub

        Public Sub New(ByVal t As test_class(Of PROTECTOR))
            Me.t = t
        End Sub

        Public Sub assert_wrap(ByVal count As Int32)
            Dim this As test_class(Of PROTECTOR) = Me
            While count > 0
                assertion.is_not_null(this.t)
                this = this.t
                count -= 1
            End While
            assertion.is_null(this.t)
        End Sub
    End Class

    Private Class test_class
        Inherits test_class(Of Object)

        Public Sub New()
            MyBase.New()
        End Sub

        Public Sub New(ByVal t As test_class)
            MyBase.New(t)
        End Sub
    End Class

    Private Interface multiple_registers_protector
    End Interface

    <test>
    Private Shared Sub multiple_registers()
        Const wrapper_count As UInt32 = 10
        Const type As String = "multiple_register_wrapper"
        For i As UInt32 = 0 To wrapper_count - uint32_1
            assertion.is_true(wrapper.register(type,
                                         Function(ByVal v As var,
                                                  ByVal j As test_class(Of multiple_registers_protector)) _
                                                 As test_class(Of multiple_registers_protector)
                                             Return New test_class(Of multiple_registers_protector)(j)
                                         End Function))
        Next
        Dim r As test_class(Of multiple_registers_protector) = Nothing
        assertion.is_true(wrapper.wrap(New var("--wrapper=multiple_register_wrapper"),
                                 New test_class(Of multiple_registers_protector)(),
                                 r))
        r.assert_wrap(wrapper_count)
        assertion.is_true(wrapper(Of test_class(Of multiple_registers_protector)).erase(type))
    End Sub

    <test>
    Private Shared Sub ignore_empty_type_or_wrapper()
        assertion.is_false(wrapper(Of test_class).register(Nothing))
        assertion.is_false(wrapper(Of test_class).register(Nothing,
                                                     Function(ByVal v As var,
                                                              ByVal j As test_class,
                                                              ByRef o As test_class) As Boolean
                                                         Return True
                                                     End Function))
        assertion.is_false(wrapper(Of test_class).register(Nothing, Nothing, Nothing))
        assertion.is_false(wrapper(Of test_class).erase(default_str))
        assertion.is_false(wrapper(Of test_class).erase())
    End Sub

    <test>
    Private Shared Sub return_false_when_wrapper_failed()
        Const type As String = "return_false_when_wrapper_failed_wrapper"
        assertion.is_true(wrapper.register(type,
                                     Function(ByVal v As var, ByVal j As test_class, ByRef o As test_class) As Boolean
                                         Return False
                                     End Function))
        Dim r As test_class = Nothing
        assertion.is_false(wrapper.wrap(New var(strcat("--wrapper=", type)), New test_class(), r))
        assertion.is_not_null(r)
        assertion.is_true(wrapper(Of test_class).erase(type))
    End Sub

    Private Interface return_false_when_wrapper_failed2_protector
    End Interface

    <test>
    Private Shared Sub return_false_when_wrapper_failed2()
        assertion.is_true(wrapper.register(Function(ByVal v As var,
                                              ByVal j As test_class(Of return_false_when_wrapper_failed2_protector),
                                              ByRef o As test_class(Of return_false_when_wrapper_failed2_protector)) _
                                             As Boolean
                                               Return False
                                           End Function))
        Dim r As test_class(Of return_false_when_wrapper_failed2_protector) = Nothing
        assertion.is_false(wrapper.wrap(New var(), New test_class(Of return_false_when_wrapper_failed2_protector)(), r))
        assertion.is_not_null(r)
        assertion.is_true(wrapper(Of test_class(Of return_false_when_wrapper_failed2_protector)).erase())
    End Sub

    Private Interface return_null_if_wrapper_returns_null_protector
    End Interface

    <test>
    Private Shared Sub return_null_if_wrapper_returns_null()
        assertion.is_true(wrapper.register(Function(ByVal v As var,
                                              ByVal j As test_class(Of return_null_if_wrapper_returns_null_protector),
                                              ByRef o As test_class(Of return_null_if_wrapper_returns_null_protector)) _
                                             As Boolean
                                               o = Nothing
                                               Return True
                                           End Function))
        Dim tc As New test_class(Of return_null_if_wrapper_returns_null_protector)()
        Dim r As test_class(Of return_null_if_wrapper_returns_null_protector) = Nothing
        assertion.is_true(wrapper.wrap(New var(), tc, r))
        assertion.is_null(r)
        assertion.is_true(wrapper(Of test_class(Of return_null_if_wrapper_returns_null_protector)).erase())
    End Sub

    Private Interface return_null_if_wrapper_returns_null2_protector
    End Interface

    <test>
    Private Shared Sub return_null_if_wrapper_returns_null2()
        Const type As String = "return_null_if_wrapper_returns_null2_wrapper"
        assertion.is_true(wrapper.register(
                type,
                Function(ByVal v As var,
                         ByVal j As test_class(Of return_null_if_wrapper_returns_null2_protector),
                         ByRef o As test_class(Of return_null_if_wrapper_returns_null2_protector)) _
                        As Boolean
                    o = Nothing
                    Return True
                End Function))
        Dim r As test_class(Of return_null_if_wrapper_returns_null2_protector) = Nothing
        assertion.is_true(wrapper.wrap(New var(strcat("--wrapper=", type)),
                                 New test_class(Of return_null_if_wrapper_returns_null2_protector)(),
                                 r))
        assertion.is_null(r)
        assertion.is_true(wrapper(Of test_class(Of return_null_if_wrapper_returns_null2_protector)).erase(type))
    End Sub

    Private Class test_return_true_if_no_wrapper_class
    End Class

    <test>
    Private Shared Sub return_true_if_no_wrapper()
        assertion.is_true(wrapper(Of test_return_true_if_no_wrapper_class).empty())
        Dim r As test_return_true_if_no_wrapper_class = Nothing
        assertion.is_true(wrapper.wrap(New var(), [default](Of test_return_true_if_no_wrapper_class).null, r))
        assertion.is_null(r)
        assertion.is_true(wrapper.wrap(New var(), New test_return_true_if_no_wrapper_class(), r))
        assertion.is_not_null(r)
    End Sub

    Private Interface erase_by_index_protector
    End Interface

    <test>
    Private Shared Sub erase_by_index_checks_existence_and_prunes_empty_type()
        Dim fn As Func(Of var, test_class(Of erase_by_index_protector), test_class(Of erase_by_index_protector)) =
            Function(ByVal v As var,
                     ByVal j As test_class(Of erase_by_index_protector)) As test_class(Of erase_by_index_protector)
                Return New test_class(Of erase_by_index_protector)(j)
            End Function

        Dim idx As UInt32 = 0
        assertion.is_true(wrapper.register(fn, idx))
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).erase(idx + uint32_1))
        assertion.is_true(wrapper(Of test_class(Of erase_by_index_protector)).erase(idx))
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).erase(idx))
        assertion.is_true(wrapper(Of test_class(Of erase_by_index_protector)).empty())

        Const type As String = "erase_by_index_type"
        Dim idx1 As UInt32 = 0
        Dim idx2 As UInt32 = 0
        assertion.is_true(wrapper.register(type, fn, idx1))
        assertion.is_true(wrapper.register(type, fn, idx2))
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).empty())
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).erase(type, idx2 + uint32_1))
        assertion.is_true(wrapper(Of test_class(Of erase_by_index_protector)).erase(type, idx1))
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).erase(type, idx1))
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).empty())
        assertion.is_true(wrapper(Of test_class(Of erase_by_index_protector)).erase(type, idx2))
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).erase(type, idx2))
        assertion.is_true(wrapper(Of test_class(Of erase_by_index_protector)).empty())
        assertion.is_false(wrapper(Of test_class(Of erase_by_index_protector)).erase(type))
    End Sub

    Private Interface concurrent_wrap_protector
    End Interface

    <test>
    Private Shared Sub concurrent_register_erase_and_wrap()
        Const type As String = "concurrent_wrap_type"
        Const iterations As Int32 = 200
        Const mutators As Int32 = 4
        Const readers As Int32 = 4
        Dim fn As Func(Of var, test_class(Of concurrent_wrap_protector), test_class(Of concurrent_wrap_protector)) =
            Function(ByVal v As var,
                     ByVal j As test_class(Of concurrent_wrap_protector)) As test_class(Of concurrent_wrap_protector)
                Return New test_class(Of concurrent_wrap_protector)(j)
            End Function

        Dim stop_flag As Int32 = 0
        Dim err As Exception = Nothing
        Try
            Using ready As New System.Threading.CountdownEvent(mutators + readers),
                  go As New System.Threading.ManualResetEvent(False)
                Dim mut_threads(mutators - 1) As System.Threading.Thread
                For t As Int32 = 0 To mutators - 1
                    mut_threads(t) = New System.Threading.Thread(
                        Sub()
                            Try
                                ready.Signal()
                                go.WaitOne()
                                For i As Int32 = 0 To iterations - 1
                                    Dim gidx As UInt32 = 0
                                    If wrapper.register(fn, gidx) Then
                                        wrapper(Of test_class(Of concurrent_wrap_protector)).erase(gidx)
                                    End If
                                    Dim tidx As UInt32 = 0
                                    If wrapper.register(type, fn, tidx) Then
                                        wrapper(Of test_class(Of concurrent_wrap_protector)).erase(type, tidx)
                                    End If
                                Next
                            Catch ex As Exception
                                System.Threading.Interlocked.CompareExchange(err, ex, Nothing)
                            End Try
                        End Sub)
                    mut_threads(t).Start()
                Next

                Dim rdr_threads(readers - 1) As System.Threading.Thread
                For t As Int32 = 0 To readers - 1
                    rdr_threads(t) = New System.Threading.Thread(
                        Sub()
                            Try
                                ready.Signal()
                                go.WaitOne()
                                Dim seed As New test_class(Of concurrent_wrap_protector)()
                                Dim global_v As New var()
                                Dim typed_v As New var(strcat("--wrapper=", type))
                                While System.Threading.Interlocked.CompareExchange(stop_flag, 0, 0) = 0
                                    Dim r As test_class(Of concurrent_wrap_protector) = Nothing
                                    assertion.is_true(wrapper.wrap(global_v, seed, r))
                                    assertion.is_not_null(r)
                                    wrapper.wrap(typed_v, seed, r)
                                End While
                            Catch ex As Exception
                                System.Threading.Interlocked.CompareExchange(err, ex, Nothing)
                            End Try
                        End Sub)
                    rdr_threads(t).Start()
                Next

                ready.Wait()
                go.Set()
                For t As Int32 = 0 To mutators - 1
                    mut_threads(t).Join()
                Next
                System.Threading.Interlocked.Exchange(stop_flag, 1)
                For t As Int32 = 0 To readers - 1
                    rdr_threads(t).Join()
                Next
            End Using
            assertion.is_null(err)
        Finally
            wrapper(Of test_class(Of concurrent_wrap_protector)).clear()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
