
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.constructor
Imports c = osi.service.constructor

<test>
Public NotInheritable Class convertor_test
    Private Class test_class
        Public ReadOnly s As Int32

        Public Sub New(ByVal s As Int32)
            Me.s = s
        End Sub
    End Class

    Private Class test_class_wrapper
        Inherits test_class

        Public ReadOnly t As test_class

        Public Sub New(ByVal t As test_class, ByVal s As Int32)
            MyBase.New(s)
            Me.t = t
        End Sub
    End Class

    Private Class test_class2
        Public ReadOnly t As test_class
        Public ReadOnly s As Int32

        Public Sub New(ByVal t As test_class, ByVal s As Int32)
            Me.t = t
            Me.s = s
        End Sub
    End Class

    Private Class test_class2_wrapper
        Inherits test_class2

        Public ReadOnly t2 As test_class2

        Public Sub New(ByVal t As test_class2, ByVal s As Int32)
            MyBase.New(assert_which.of(t).is_not_null().t, s)
            Me.t2 = t
        End Sub
    End Class

    <test>
    Private Shared Sub simple_case()
        Const type As String = "simple_case_type"
        assertion.is_true(c.constructor.register(type,
                                           Function(ByVal v As var) As test_class
                                               Return New test_class(1)
                                           End Function))
        assertion.is_true(c.convertor.register(type,
                                         Function(ByVal v As var, ByVal i As test_class) As test_class2
                                             Return New test_class2(i, 1)
                                         End Function,
                                         "test_class"))

        Dim r As test_class2 = Nothing
        assertion.is_true(c.constructor.sync_resolve(New var(strcat("--type=", type, " --test_class.type=", type)), r))
        assertion.is_not_null(r)
        assertion.equal(r.s, 1)
        assertion.is_not_null(r.t)
        assertion.equal(r.t.s, 1)
        assertion.is_true(c.constructor(Of test_class).erase(type))
        assertion.is_true(c.constructor(Of test_class2).erase(type))
    End Sub

    <test>
    Private Shared Sub simple_no_type_case()
        assertion.is_true(c.constructor.register(Function(ByVal v As var) As test_class
                                                     Return New test_class(3)
                                                 End Function))
        assertion.is_true(c.convertor.register(Function(ByVal v As var, ByVal i As test_class) As test_class2
                                                   Return New test_class2(i, 3)
                                               End Function,
                                         "test_class"))

        Dim r As test_class2 = Nothing
        assertion.is_true(c.constructor.sync_resolve(New var(), r))
        assertion.is_not_null(r)
        assertion.equal(r.s, 3)
        assertion.is_not_null(r.t)
        assertion.equal(r.t.s, 3)
        assertion.is_true(c.constructor(Of test_class).erase())
        assertion.is_true(c.constructor(Of test_class2).erase())
    End Sub

    <test>
    Private Shared Sub wrapper_case()
        Const type As String = "wrapper_case_type"
        assertion.is_true(c.constructor.register(type,
                                           Function(ByVal v As var) As test_class
                                               Return New test_class(2)
                                           End Function))
        assertion.is_true(c.convertor.register(type,
                                         Function(ByVal v As var, ByVal i As test_class) As test_class2
                                             Return New test_class2(i, 2)
                                         End Function,
                                       "test_class"))
        assertion.is_true(wrapper.register(type,
                                     Function(ByVal v As var, ByVal i As test_class) As test_class
                                         Return New test_class_wrapper(i, 2)
                                     End Function))
        assertion.is_true(wrapper.register(type,
                                     Function(ByVal v As var, ByVal i As test_class2) As test_class2
                                         Return New test_class2_wrapper(i, 2)
                                     End Function))

        Using code_block
            Dim t As test_class = Nothing
            Dim tw As test_class_wrapper = Nothing
            Dim t2 As test_class2 = Nothing
            Dim t2w As test_class2_wrapper = Nothing
            Dim arg As String = strcat("--type=", type, " --test_class.type=", type)
            assertion.is_true(c.constructor.sync_resolve(New var(arg), t2))
            assertion.is_not_null(t2)
            assertion.equal(t2.s, 2)
            assertion.is_not_null(t2.t)
            assertion.equal(t2.t.s, 2)
            assertion.is_false(direct_cast(t2, t2w))
            assertion.is_false(direct_cast(t2.t, tw))
        End Using

        Using code_block
            Dim t As test_class = Nothing
            Dim tw As test_class_wrapper = Nothing
            Dim t2 As test_class2 = Nothing
            Dim t2w As test_class2_wrapper = Nothing
            assertion.is_true(c.constructor.sync_resolve(New var(strcat("--type=",
                                                                  type,
                                                                  " --test_class.type=",
                                                                  type,
                                                                  " --test_class.wrapper=",
                                                                  type)),
                                                   t2))
            assertion.is_not_null(t2)
            assertion.equal(t2.s, 2)
            assertion.is_not_null(t2.t)
            assertion.equal(t2.t.s, 2)
            assertion.is_false(direct_cast(t2, t2w))
            assertion.is_true(direct_cast(t2.t, tw))
            assertion.is_not_null(tw.t)
            assertion.equal(tw.t.s, 2)
        End Using

        Using code_block
            Dim t As test_class = Nothing
            Dim tw As test_class_wrapper = Nothing
            Dim t2 As test_class2 = Nothing
            Dim t2w As test_class2_wrapper = Nothing
            assertion.is_true(c.constructor.sync_resolve(Of test_class2, test_class2_wrapper) _
                                                  (New var(strcat("--type=",
                                                                  type,
                                                                  " --test_class.type=",
                                                                  type,
                                                                  " --wrapper=",
                                                                  type)),
                                                   t2w))
            assertion.is_not_null(t2w)
            assertion.equal(t2w.s, 2)
            assertion.is_not_null(t2w.t2)
            assertion.equal(t2w.t2.s, 2)
            assertion.is_not_null(t2w.t)
            assertion.equal(t2w.t.s, 2)
            assertion.is_false(direct_cast(t2w.t, tw))
        End Using

        Using code_block
            Dim t As test_class = Nothing
            Dim tw As test_class_wrapper = Nothing
            Dim t2 As test_class2 = Nothing
            Dim t2w As test_class2_wrapper = Nothing
            assertion.is_true(c.constructor.sync_resolve(Of test_class2, test_class2_wrapper) _
                                                  (New var(strcat("--type=",
                                                                  type,
                                                                  " --test_class.type=",
                                                                  type,
                                                                  " --wrapper=",
                                                                  type,
                                                                  " --test_class.wrapper=",
                                                                  type)),
                                                   t2w))
            assertion.is_not_null(t2w)
            assertion.equal(t2w.s, 2)
            assertion.is_not_null(t2w.t2)
            assertion.equal(t2w.t2.s, 2)
            assertion.is_not_null(t2w.t)
            assertion.equal(t2w.t.s, 2)
            assertion.is_true(direct_cast(t2w.t, tw))
            assertion.equal(tw.s, 2)
            assertion.is_not_null(tw.t)
            assertion.equal(tw.t.s, 2)
        End Using

        assertion.is_true(c.constructor(Of test_class).erase(type))
        assertion.is_true(c.constructor(Of test_class2).erase(type))
        assertion.is_true(wrapper(Of test_class).erase(type))
        assertion.is_true(wrapper(Of test_class2).erase(type))
    End Sub

    Private NotInheritable Class cancel_src
    End Class

    Private NotInheritable Class cancel_dst
    End Class

    <test>
    Private Shared Sub allocate_forwards_cancel_and_timeout_and_preserves_sentinel_on_failure()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' Cancel/timeout during inner constructor.resolve stage.
            Dim src_type As String = strcat("c_src_", guid_str())
            Dim dst_type As String = strcat("c_dst_", guid_str())
            Dim s_res As New signal_event()
            Dim g_res As New signal_event()
            Dim ie_res As New ref(Of event_comb)()
            Dim conv_called As Boolean = False
            assertion.is_true(c.constructor(Of cancel_src).register(
                                  src_type,
                                  Function(ByVal v As var, ByVal o As ref(Of cancel_src)) As event_comb
                                      Dim ie As New event_comb(Function() As Boolean
                                                                   s_res.mark()
                                                                   Return waitfor(g_res) AndAlso goto_next()
                                                               End Function,
                                                               Function() As Boolean
                                                                   eva(o, New cancel_src())
                                                                   Return goto_end()
                                                               End Function)
                                      ie_res.set(ie)
                                      Return ie
                                  End Function))
            assertion.is_true(c.convertor.register(
                                  dst_type,
                                  Function(ByVal v As var, ByVal i As cancel_src, ByVal o As ref(Of cancel_dst)) As event_comb
                                      conv_called = True
                                      Return event_comb.succeeded()
                                  End Function,
                                  "src"))
            Try
                Dim keep As New cancel_dst()
                Dim out_ref As New ref(Of cancel_dst)(keep)
                Dim ec As event_comb = c.constructor(Of cancel_dst).resolve(
                    New var(strcat("--type=", dst_type, " --src.type=", src_type)),
                    out_ref)
                assert_begin(ec)
                assertion.is_true(s_res.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie_res).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie_res).end(), 1, 2000)) Then
                    assertion.is_false((+ie_res).end_result())
                End If
                assertion.is_false(conv_called)
                assertion.reference_equal(+out_ref, keep)
            Finally
                g_res.mark()
                If Not (+ie_res) Is Nothing Then
                    sleep_wait_until(Function() (+ie_res).end(), 1, 2000)
                End If
                assertion.is_true(c.constructor(Of cancel_src).erase(src_type))
                assertion.is_true(c.constructor(Of cancel_dst).erase(dst_type))
            End Try

            ' Cancel/timeout during convert callback stage.
            Dim src_type2 As String = strcat("c_src2_", guid_str())
            Dim dst_type2 As String = strcat("c_dst2_", guid_str())
            Dim s_conv As New signal_event()
            Dim g_conv As New signal_event()
            Dim ie_conv As New ref(Of event_comb)()
            assertion.is_true(c.constructor.register(src_type2, Function(ByVal v As var) New cancel_src()))
            assertion.is_true(c.convertor.register(
                                  dst_type2,
                                  Function(ByVal v As var, ByVal i As cancel_src, ByVal o As ref(Of cancel_dst)) As event_comb
                                      Dim ie As New event_comb(Function() As Boolean
                                                                   s_conv.mark()
                                                                   Return waitfor(g_conv) AndAlso goto_next()
                                                               End Function,
                                                               Function() As Boolean
                                                                   eva(o, New cancel_dst())
                                                                   Return goto_end()
                                                               End Function)
                                      ie_conv.set(ie)
                                      Return ie
                                  End Function,
                                  "src"))
            Try
                Dim keep As New cancel_dst()
                Dim out_ref As New ref(Of cancel_dst)(keep)
                Dim ec As event_comb = c.constructor(Of cancel_dst).resolve(
                    New var(strcat("--type=", dst_type2, " --src.type=", src_type2)),
                    out_ref)
                assert_begin(ec)
                assertion.is_true(s_conv.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+ie_conv).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+ie_conv).end(), 1, 2000)) Then
                    assertion.is_false((+ie_conv).end_result())
                End If
                assertion.reference_equal(+out_ref, keep)
            Finally
                g_conv.mark()
                If Not (+ie_conv) Is Nothing Then
                    sleep_wait_until(Function() (+ie_conv).end(), 1, 2000)
                End If
                assertion.is_true(c.constructor(Of cancel_src).erase(src_type2))
                assertion.is_true(c.constructor(Of cancel_dst).erase(dst_type2))
            End Try
        Next

        ' Direct allocate delegate stages local_o so mutating-on-failure f does not clobber caller o sentinel.
        Dim alloc_method As Reflection.MethodInfo =
            GetType(c.convertor).GetMethod("allocate", Reflection.BindingFlags.Static Or Reflection.BindingFlags.NonPublic)
        assert(Not alloc_method Is Nothing)
        Dim src_type3 As String = strcat("c_src3_", guid_str())
        assertion.is_true(c.constructor.register(src_type3, Function(ByVal v As var) New cancel_src()))
        Try
            Dim fail_fn As Func(Of var, cancel_src, ref(Of cancel_dst), event_comb) =
                Function(ByVal v As var, ByVal i As cancel_src, ByVal o As ref(Of cancel_dst)) As event_comb
                    Return sync_async(Function() As Boolean
                                          o.set(New cancel_dst())
                                          Return False
                                      End Function)
                End Function
            Dim alloc_fn As Func(Of var, ref(Of cancel_dst), event_comb) =
                DirectCast(alloc_method.MakeGenericMethod(GetType(cancel_src), GetType(cancel_dst)).
                               Invoke(Nothing, New Object() {fail_fn, "src"}),
                           Func(Of var, ref(Of cancel_dst), event_comb))
            Dim keep As New cancel_dst()
            Dim out_ref As New ref(Of cancel_dst)(keep)
            assertion.is_false(async_sync(alloc_fn(New var(strcat("--src.type=", src_type3)), out_ref)))
            assertion.reference_equal(+out_ref, keep)

            Dim ok_dst As New cancel_dst()
            Dim ok_fn As Func(Of var, cancel_src, ref(Of cancel_dst), event_comb) =
                Function(ByVal v As var, ByVal i As cancel_src, ByVal o As ref(Of cancel_dst)) As event_comb
                    Return sync_async(Sub() o.set(ok_dst))
                End Function
            Dim ok_alloc As Func(Of var, ref(Of cancel_dst), event_comb) =
                DirectCast(alloc_method.MakeGenericMethod(GetType(cancel_src), GetType(cancel_dst)).
                               Invoke(Nothing, New Object() {ok_fn, "src"}),
                           Func(Of var, ref(Of cancel_dst), event_comb))
            assertion.is_true(async_sync(ok_alloc(New var(strcat("--src.type=", src_type3)), out_ref)))
            assertion.reference_equal(+out_ref, ok_dst)
            assertion.is_true(async_sync(ok_alloc(New var(strcat("--src.type=", src_type3)), Nothing)))
        Finally
            assertion.is_true(c.constructor(Of cancel_src).erase(src_type3))
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
