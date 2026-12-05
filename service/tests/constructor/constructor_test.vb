
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.constructor
Imports c = osi.service.constructor

<test>
Partial Public Class constructor_test
    Private Class test_prefer_type_constructor_class
        Public ReadOnly i As Int32

        Public Sub New(ByVal i As Int32)
            Me.i = i
        End Sub
    End Class

    <test>
    Private Shared Sub prefer_type_constructor()
        Const type As String = "prefer_type_constructor_type"
        assertion.is_true(c.constructor.register(type,
                                           Function(ByVal v As var) As test_prefer_type_constructor_class
                                               Return New test_prefer_type_constructor_class(1)
                                           End Function))
        assertion.is_true(c.constructor.register(Function(ByVal v As var) As test_prefer_type_constructor_class
                                                     Return New test_prefer_type_constructor_class(2)
                                                 End Function))
        Dim r As test_prefer_type_constructor_class = Nothing
        assertion.is_true(c.constructor.sync_resolve(New var(strcat("--type=", type)), r))
        assertion.is_not_null(r)
        assertion.equal(r.i, 1)
        assertion.is_true(c.constructor(Of test_prefer_type_constructor_class).erase(type))
        assertion.is_true(c.constructor(Of test_prefer_type_constructor_class).erase())
    End Sub

    Private Class test_class
    End Class

    <test>
    Private Shared Sub ignore_empty_type_or_allocator()
        assertion.is_false(c.constructor(Of test_class).register(Nothing))
        assertion.is_false(c.constructor(Of test_class).register(Nothing,
                                                           Function(ByVal v As var,
                                                                  ByVal o As ref(Of test_class)) As event_comb
                                                               Return event_comb.failed()
                                                           End Function))
        assertion.is_false(c.constructor(Of test_class).register(Nothing, Nothing))
        assertion.is_false(c.constructor.register(DirectCast(Nothing, _do_val_ref(Of var, test_class, Boolean))))
        assertion.is_false(c.constructor.register(DirectCast(Nothing, Func(Of var, test_class))))
        assertion.is_false(c.constructor.register("t", DirectCast(Nothing, _do_val_ref(Of var, test_class, Boolean))))
        assertion.is_false(c.constructor.register("t", DirectCast(Nothing, Func(Of var, test_class))))
    End Sub

    <test>
    Private Shared Sub return_false_when_constructor_failed()
        Const type As String = "return_false_when_constructor_failed_type"
        assertion.is_true(c.constructor.register(type,
                                           Function(ByVal v As var, ByRef o As test_class) As Boolean
                                               Return False
                                           End Function))
        Dim r As test_class = Nothing
        assertion.is_false(c.constructor.sync_resolve(New var(strcat("--type=", type)), r))
        assertion.is_null(r)
        assertion.is_true(c.constructor(Of test_class).erase(type))
    End Sub

    Private Class test_return_false_when_constructor_failed2_class
    End Class

    <test>
    Private Shared Sub return_false_when_constructor_failed2()
        assertion.is_true(c.constructor.register(Function(ByVal v As var,
                                                    ByRef o As test_return_false_when_constructor_failed2_class) _
                                                   As Boolean
                                                     Return False
                                                 End Function))
        Dim r As test_return_false_when_constructor_failed2_class = Nothing
        assertion.is_false(c.constructor.sync_resolve(New var(), r))
        assertion.is_null(r)
        assertion.is_true(c.constructor(Of test_return_false_when_constructor_failed2_class).erase())
    End Sub

    Private Class test_return_false_if_no_constructor_class
    End Class

    <test>
    Private Shared Sub return_false_if_no_constructor()
        assertion.is_true(c.constructor(Of test_return_false_if_no_constructor_class).empty())
        Dim r As test_return_false_if_no_constructor_class = Nothing
        assertion.is_false(c.constructor.sync_resolve(New var(), r))
        assertion.is_null(r)
    End Sub

    Private Class test_class_wrapper
        Inherits test_class

        Public ReadOnly c As test_class

        Public Sub New(ByVal c As test_class)
            Me.c = c
        End Sub
    End Class

    <test>
    Private Shared Sub return_value_is_wrapped()
        Const type As String = "return_type_is_wrapped_type"
        Dim instance As New test_class()
        assertion.is_true(c.constructor.register(type,
                                           Function(ByVal v As var) As test_class
                                               Return instance
                                           End Function))
        assertion.is_true(wrapper.register(type,
                                     Function(ByVal v As var, ByVal i As test_class) As test_class
                                         Return New test_class_wrapper(i)
                                     End Function))
        Dim r As test_class = Nothing
        Dim w As test_class_wrapper = Nothing
        assertion.is_true(c.constructor.sync_resolve(New var(strcat("--type=", type, " --wrapper=", type)), r))
        assertion.is_not_null(r)
        assertion.is_true(direct_cast(r, w))
        assertion.is_not_null(w)
        assertion.reference_equal(w.c, instance)
        assertion.is_true(c.constructor(Of test_class).erase(type))
        assertion.is_true(wrapper(Of test_class).erase(type))
    End Sub

    Private Class test_concurrent_default_class
    End Class

    <test>
    Private Shared Sub concurrent_default_register_erase_resolve()
        c.constructor(Of test_concurrent_default_class).clear()
        Try
            Const thread_count As Int32 = 8
            Const iterations As Int32 = 300
            Dim registered_count As New atomic_int()
            Dim erased_count As New atomic_int()
            Dim threads(thread_count - 1) As Thread
            For i As Int32 = 0 To thread_count - 1
                threads(i) = New Thread(Sub()
                                            Dim empty_var As New var()
                                            For j As Int32 = 0 To iterations - 1
                                                If c.constructor.register(
                                                       Function(ByVal v As var) As test_concurrent_default_class
                                                           Return New test_concurrent_default_class()
                                                       End Function) Then
                                                    registered_count.increment()
                                                End If
                                                Dim r As test_concurrent_default_class = Nothing
                                                If c.constructor.sync_resolve(empty_var, r) Then
                                                    assertion.is_not_null(r)
                                                End If
                                                If c.constructor(Of test_concurrent_default_class).erase() Then
                                                    erased_count.increment()
                                                End If
                                            Next
                                        End Sub)
                threads(i).Start()
            Next
            For i As Int32 = 0 To thread_count - 1
                threads(i).Join()
            Next
            If c.constructor(Of test_concurrent_default_class).erase() Then
                erased_count.increment()
            End If
            assertion.is_true(c.constructor(Of test_concurrent_default_class).empty())
            assertion.more(+registered_count, 0)
            assertion.equal(+registered_count, +erased_count)
        Finally
            c.constructor(Of test_concurrent_default_class).clear()
        End Try
    End Sub

    <test>
    Private Shared Sub resolve_preserves_output_on_failure_and_accepts_nothing_ref()
        Const fail_type As String = "resolve_preserves_output_fail_type"
        Const ok_type As String = "resolve_preserves_output_ok_type"
        assertion.is_true(c.constructor(Of test_class).register(
                              fail_type,
                              Function(ByVal v As var, ByVal o As ref(Of test_class)) As event_comb
                                  Return sync_async(Function() As Boolean
                                                        o.set(New test_class())
                                                        Return False
                                                    End Function)
                              End Function))
        assertion.is_true(c.constructor.register(
                              ok_type,
                              Function(ByVal v As var) As test_class
                                  Return New test_class()
                              End Function))
        Try
            Dim keep As New test_class()
            Dim r As New ref(Of test_class)(keep)
            assertion.is_false(async_sync(c.constructor(Of test_class).resolve(New var(strcat("--type=", fail_type)), r)))
            assertion.reference_equal(+r, keep)

            assertion.is_false(async_sync(c.constructor(Of test_class).resolve(
                                              New var(strcat("--type=", ok_type, " --wrapper=unregistered_wrapper_", guid_str())),
                                              r)))
            assertion.reference_equal(+r, keep)

            assertion.is_true(async_sync(c.constructor(Of test_class).resolve(New var(strcat("--type=", ok_type)), Nothing)))
        Finally
            assertion.is_true(c.constructor(Of test_class).erase(fail_type))
            assertion.is_true(c.constructor(Of test_class).erase(ok_type))
        End Try
    End Sub

    Private Class cancel_base_class
    End Class

    Private NotInheritable Class cancel_derived_class
        Inherits cancel_base_class
    End Class

    <test>
    Private Shared Sub resolve_overloads_forward_cancel_and_timeout_and_preserve_sentinels()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' Overload 1: constructor(Of T).resolve(v, ref(Of T))
            Dim t1 As String = strcat("cancel_base_", guid_str())
            Dim s1 As New signal_event()
            Dim g1 As New signal_event()
            Dim ie1 As New ref(Of event_comb)()
            assertion.is_true(c.constructor(Of cancel_base_class).register(
                                  t1,
                                  Function(ByVal v As var, ByVal o As ref(Of cancel_base_class)) As event_comb
                                      Dim ie As New event_comb(Function() As Boolean
                                                                   s1.mark()
                                                                   Return waitfor(g1) AndAlso goto_next()
                                                               End Function,
                                                               Function() As Boolean
                                                                   eva(o, New cancel_derived_class())
                                                                   Return goto_end()
                                                               End Function)
                                      ie1.set(ie)
                                      Return ie
                                  End Function))
            Try
                Dim keep As New cancel_base_class()
                Dim out_ref As New ref(Of cancel_base_class)(keep)
                Dim ec As event_comb = c.constructor(Of cancel_base_class).resolve(New var(strcat("--type=", t1)), out_ref)
                assert_begin(ec)
                assertion.is_true(s1.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie1).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie1).end(), 1, 2000)) Then
                    assertion.is_false((+ie1).end_result())
                End If
                assertion.reference_equal(+out_ref, keep)
            Finally
                g1.mark()
                If Not (+ie1) Is Nothing Then
                    sleep_wait_until(Function() (+ie1).end(), 1, 2000)
                End If
                assertion.is_true(c.constructor(Of cancel_base_class).erase(t1))
            End Try

            ' Overload 2: constructor(Of T).resolve(Of DT As T)(v, ref(Of T))
            Dim t2 As String = strcat("cancel_dt_", guid_str())
            Dim s2 As New signal_event()
            Dim g2 As New signal_event()
            Dim ie2 As New ref(Of event_comb)()
            assertion.is_true(c.constructor(Of cancel_derived_class).register(
                                  t2,
                                  Function(ByVal v As var, ByVal o As ref(Of cancel_derived_class)) As event_comb
                                      Dim ie As New event_comb(Function() As Boolean
                                                                   s2.mark()
                                                                   Return waitfor(g2) AndAlso goto_next()
                                                               End Function,
                                                               Function() As Boolean
                                                                   eva(o, New cancel_derived_class())
                                                                   Return goto_end()
                                                               End Function)
                                      ie2.set(ie)
                                      Return ie
                                  End Function))
            Try
                Dim keep As New cancel_base_class()
                Dim out_ref As New ref(Of cancel_base_class)(keep)
                Dim ec As event_comb =
                    c.constructor(Of cancel_base_class).resolve(Of cancel_derived_class)(New var(strcat("--type=", t2)), out_ref)
                assert_begin(ec)
                assertion.is_true(s2.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie2).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie2).end(), 1, 2000)) Then
                    assertion.is_false((+ie2).end_result())
                End If
                assertion.reference_equal(+out_ref, keep)
            Finally
                g2.mark()
                If Not (+ie2) Is Nothing Then
                    sleep_wait_until(Function() (+ie2).end(), 1, 2000)
                End If
                assertion.is_true(c.constructor(Of cancel_derived_class).erase(t2))
            End Try

            ' Overload 3: constructor(Of T).resolve(Of RT As T)(v, ref(Of RT))
            Dim t3 As String = strcat("cancel_rt_", guid_str())
            Dim s3 As New signal_event()
            Dim g3 As New signal_event()
            Dim ie3 As New ref(Of event_comb)()
            assertion.is_true(c.constructor(Of cancel_base_class).register(
                                  t3,
                                  Function(ByVal v As var, ByVal o As ref(Of cancel_base_class)) As event_comb
                                      Dim ie As New event_comb(Function() As Boolean
                                                                   s3.mark()
                                                                   Return waitfor(g3) AndAlso goto_next()
                                                               End Function,
                                                               Function() As Boolean
                                                                   eva(o, New cancel_derived_class())
                                                                   Return goto_end()
                                                               End Function)
                                      ie3.set(ie)
                                      Return ie
                                  End Function))
            Try
                Dim keep As New cancel_derived_class()
                Dim out_ref As New ref(Of cancel_derived_class)(keep)
                Dim ec As event_comb =
                    c.constructor(Of cancel_base_class).resolve(Of cancel_derived_class)(New var(strcat("--type=", t3)), out_ref)
                assert_begin(ec)
                assertion.is_true(s3.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie3).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie3).end(), 1, 2000)) Then
                    assertion.is_false((+ie3).end_result())
                End If
                assertion.reference_equal(+out_ref, keep)
            Finally
                g3.mark()
                If Not (+ie3) Is Nothing Then
                    sleep_wait_until(Function() (+ie3).end(), 1, 2000)
                End If
                assertion.is_true(c.constructor(Of cancel_base_class).erase(t3))
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub
End Class
