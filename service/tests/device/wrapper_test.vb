
Imports System.Threading
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.argument
Imports osi.service.device
Imports osi.service.transmitter
Imports wrapper = osi.service.device.wrapper

Public Class wrapper_test
    Inherits [case]

    Private Interface int
    End Interface

    Private Class impl
        Implements int
    End Class

    Private Interface wrap
        Inherits int

        Function impl() As int
    End Interface

    Private Class wrap1
        Implements wrap, int

        Private ReadOnly i As int

        Public Function impl() As int Implements wrap.impl
            Return i
        End Function

        Public Sub New(ByVal i As int)
            Me.i = i
        End Sub
    End Class

    Private Class wrap2
        Implements wrap, int

        Private ReadOnly i As int

        Public Function impl() As int Implements wrap.impl
            Return i
        End Function

        Public Sub New(ByVal i As int)
            Me.i = i
        End Sub
    End Class

    Private Class wrap3
        Implements wrap, int

        Private ReadOnly i As int

        Public Function impl() As int Implements wrap.impl
            Return i
        End Function

        Public Sub New(ByVal i As int)
            Me.i = i
        End Sub
    End Class

    Private Class wrap4
        Implements wrap, int

        Private ReadOnly i As int

        Public Function impl() As int Implements wrap.impl
            Return i
        End Function

        Public Sub New(ByVal i As int)
            Me.i = i
        End Sub
    End Class

    Private ReadOnly type_def As String = guid_str()
    Private ReadOnly magic_key As String = guid_str()
    Private ReadOnly magic_value As String = guid_str()

    Private Sub assert_var(ByVal v As var)
        If assertion.is_not_null(v) Then
            Dim s As String = Nothing
            If assertion.is_true(v.value(magic_key, s)) Then
                assertion.equal(s, magic_value)
            End If
        End If
    End Sub

    Public Overrides Function prepare() As Boolean
        Return MyBase.prepare() AndAlso
               assertion.is_true(wrapper.register(Function(v As var, i As int, ByRef o As int) As Boolean
                                                      assert_var(v)
                                                      o = New wrap1(i)
                                                      Return True
                                                  End Function)) AndAlso
               assertion.is_true(wrapper.register(Function(v As var, i As int) As int
                                                      assert_var(v)
                                                      Return New wrap3(i)
                                                  End Function)) AndAlso
               assertion.is_true(wrapper.register(type_def,
                                            Function(v As var, i As int, ByRef o As int) As Boolean
                                                assert_var(v)
                                                o = New wrap2(i)
                                                Return True
                                            End Function)) AndAlso
               assertion.is_true(wrapper.register(type_def,
                                            Function(v As var, i As int) As int
                                                assert_var(v)
                                                Return New wrap4(i)
                                            End Function))
    End Function

    Private Shared Function assert_wrapped_by(Of T As {wrap, Class}, T2 As {int, Class}) _
                                             (ByVal i As int, ByRef o As T2) As Boolean
        Dim x As T = Nothing
        Return assertion.is_not_null(i) AndAlso
               assertion.is_true(cast(Of T)(i, x)) AndAlso
               assertion.is_not_null(x) AndAlso
               assertion.is_not_null(x.impl()) AndAlso
               assertion.is_true(cast(Of T2)(x.impl(), o)) AndAlso
               assertion.is_not_null(o)
    End Function

    Private Function global_wrap_case() As Boolean
        Dim v As New var(strcat("--", magic_key, "=", magic_value))
        Dim i As int = New impl()
        Dim o As int = Nothing
        If assertion.is_true(wrapper.wrap(v, i, o)) Then
            Dim w1 As wrap1 = Nothing
            Dim impl As impl = Nothing
            If assertion.is_true(assert_wrapped_by(Of wrap3, wrap1)(o, w1)) AndAlso
               assertion.is_true(assert_wrapped_by(Of wrap1, impl)(w1, impl)) Then
                assertion.reference_equal(impl, i)
            End If
        End If
        Return True
    End Function

    Private Function typed_wrap_case() As Boolean
        Dim v As New var(strcat("--", magic_key, "=", magic_value, " ", "--wrapper=", type_def))
        Dim i As int = New impl()
        Dim o As int = Nothing
        If assertion.is_true(wrapper.wrap(v, i, o)) Then
            Dim w1 As wrap1 = Nothing
            Dim w4 As wrap4 = Nothing
            Dim w2 As wrap2 = Nothing
            Dim impl As impl = Nothing
            If assertion.is_true(assert_wrapped_by(Of wrap3, wrap1)(o, w1)) AndAlso
               assertion.is_true(assert_wrapped_by(Of wrap1, wrap4)(w1, w4)) AndAlso
               assertion.is_true(assert_wrapped_by(Of wrap4, wrap2)(w4, w2)) AndAlso
               assertion.is_true(assert_wrapped_by(Of wrap2, impl)(w2, impl)) Then
                assertion.reference_equal(impl, i)
            End If
        End If
        Return True
    End Function

    Private Interface slot_int
    End Interface

    Private Class slot_impl
        Implements slot_int
    End Class

    Private Class slot_wrap
        Implements slot_int

        Public ReadOnly tag As String
        Public ReadOnly inner As slot_int

        Public Sub New(ByVal tag As String, ByVal inner As slot_int)
            Me.tag = tag
            Me.inner = inner
        End Sub
    End Class

    Private Shared Function erased_slot_case() As Boolean
        osi.service.device.wrapper(Of slot_int).clear()
        Try
            Dim g1 As UInt32 = uint32_0
            Dim g2 As UInt32 = uint32_0
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              Function(v As var, i As slot_int) As slot_int
                                  Return New slot_wrap("g1", i)
                              End Function,
                              g1))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              Function(v As var, i As slot_int) As slot_int
                                  Return New slot_wrap("g2", i)
                              End Function,
                              g2))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).erase(g1))

            Dim t As String = guid_str()
            Dim t1 As UInt32 = uint32_0
            Dim t2 As UInt32 = uint32_0
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              t,
                              Function(v As var, i As slot_int) As slot_int
                                  Return New slot_wrap("t1", i)
                              End Function,
                              t1))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              t,
                              Function(v As var, i As slot_int) As slot_int
                                  Return New slot_wrap("t2", i)
                              End Function,
                              t2))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).erase(t, t1))

            Dim base_obj As slot_int = New slot_impl()
            Dim o As slot_int = Nothing
            If assertion.is_true(osi.service.device.wrapper(Of slot_int).wrap(New var(), base_obj, o)) Then
                Dim w As slot_wrap = Nothing
                If assertion.is_true(cast(o, w)) AndAlso assertion.is_not_null(w) Then
                    assertion.equal(w.tag, "g2")
                    assertion.reference_equal(w.inner, base_obj)
                End If
            End If

            o = Nothing
            If assertion.is_true(osi.service.device.wrapper(Of slot_int).wrap(
                                 New var(strcat("--wrapper=", t)), base_obj, o)) Then
                Dim outer_w As slot_wrap = Nothing
                Dim inner_w As slot_wrap = Nothing
                If assertion.is_true(cast(o, outer_w)) AndAlso
                   assertion.is_not_null(outer_w) AndAlso
                   assertion.is_true(cast(outer_w.inner, inner_w)) AndAlso
                   assertion.is_not_null(inner_w) Then
                    assertion.equal(outer_w.tag, "g2")
                    assertion.equal(inner_w.tag, "t2")
                    assertion.reference_equal(inner_w.inner, base_obj)
                End If
            End If
        Finally
            osi.service.device.wrapper(Of slot_int).clear()
        End Try
        Return True
    End Function

    Private Shared Function typed_wrapper_failure_case() As Boolean
        osi.service.device.wrapper(Of slot_int).clear()
        Try
            Dim global_called As Boolean = False
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              Function(v As var, i As slot_int) As slot_int
                                  global_called = True
                                  Return New slot_wrap("g", i)
                              End Function))
            Dim fail_type As String = guid_str()
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              fail_type,
                              Function(v As var, i As slot_int, ByRef r As slot_int) As Boolean
                                  Return False
                              End Function))
            Dim base_obj As slot_int = New slot_impl()
            Dim o As slot_int = Nothing
            assertion.is_false(osi.service.device.wrapper(Of slot_int).wrap(
                               New var(strcat("--wrapper=", fail_type)), base_obj, o))
            assertion.is_false(global_called)
        Finally
            osi.service.device.wrapper(Of slot_int).clear()
        End Try
        Return True
    End Function

    Private Interface mt_int
    End Interface

    Private Class mt_impl
        Implements mt_int
    End Class

    Private Shared Function erase_and_empty_case() As Boolean
        osi.service.device.wrapper(Of slot_int).clear()
        Try
            assertion.is_true(osi.service.device.wrapper(Of slot_int).empty())

            Dim g1 As UInt32 = uint32_0
            Dim g2 As UInt32 = uint32_0
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              Function(v As var, i As slot_int) As slot_int
                                  Return i
                              End Function,
                              g1))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              Function(v As var, i As slot_int) As slot_int
                                  Return i
                              End Function,
                              g2))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).empty())
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(max_uint32))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).erase(g1))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(g1))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).empty())
            assertion.is_true(osi.service.device.wrapper(Of slot_int).erase(g2))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(g2))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).empty())

            Dim t As String = guid_str()
            Dim t1 As UInt32 = uint32_0
            Dim t2 As UInt32 = uint32_0
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              t,
                              Function(v As var, i As slot_int) As slot_int
                                  Return i
                              End Function,
                              t1))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              t,
                              Function(v As var, i As slot_int) As slot_int
                                  Return i
                              End Function,
                              t2))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).empty())
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(t, max_uint32))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(guid_str(), uint32_0))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).erase(t, t1))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(t, t1))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).empty())
            assertion.is_true(osi.service.device.wrapper(Of slot_int).erase(t, t2))
            assertion.is_false(osi.service.device.wrapper(Of slot_int).erase(t, t2))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).empty())
        Finally
            osi.service.device.wrapper(Of slot_int).clear()
        End Try
        Return True
    End Function

    Private Shared Function concurrent_register_erase_wrap_case() As Boolean
        osi.service.device.wrapper(Of mt_int).clear()
        Try
            Const thread_count As Int32 = 4
            Const iterations As Int32 = 200
            Dim shared_type As String = guid_str()
            Dim threads(thread_count - 1) As Thread
            For tid As Int32 = 0 To thread_count - 1
                Dim worker_id As Int32 = tid
                threads(tid) = New Thread(Sub()
                                              Dim own_type As String = strcat("mt_type_", worker_id)
                                              Dim v_own As New var(strcat("--wrapper=", own_type))
                                              Dim v_shared As New var(strcat("--wrapper=", shared_type))
                                              Dim v_global As New var()
                                              Dim base_obj As mt_int = New mt_impl()
                                              For iter As Int32 = 0 To iterations - 1
                                                  Dim g_idx As UInt32 = uint32_0
                                                  Dim s_idx As UInt32 = uint32_0
                                                  Dim o_idx As UInt32 = uint32_0
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).register(
                                                                    Function(v As var, i As mt_int) As mt_int
                                                                        Return i
                                                                    End Function,
                                                                    g_idx))
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).register(
                                                                    shared_type,
                                                                    Function(v As var, i As mt_int) As mt_int
                                                                        Return i
                                                                    End Function,
                                                                    s_idx))
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).register(
                                                                    own_type,
                                                                    Function(v As var, i As mt_int) As mt_int
                                                                        Return i
                                                                    End Function,
                                                                    o_idx))
                                                  Dim r As mt_int = Nothing
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).wrap(v_own, base_obj, r))
                                                  assertion.reference_equal(r, base_obj)
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).wrap(v_shared, base_obj, r))
                                                  assertion.reference_equal(r, base_obj)
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).wrap(v_global, base_obj, r))
                                                  assertion.reference_equal(r, base_obj)
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).erase(own_type, o_idx))
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).erase(shared_type, s_idx))
                                                  assertion.is_true(osi.service.device.wrapper(Of mt_int).erase(g_idx))
                                              Next
                                          End Sub)
                threads(tid).Start()
            Next
            For tid As Int32 = 0 To thread_count - 1
                threads(tid).Join()
            Next
            assertion.is_true(osi.service.device.wrapper(Of mt_int).empty())
        Finally
            osi.service.device.wrapper(Of mt_int).clear()
        End Try
        Return True
    End Function

    Private Shared Function device_adapter_wrap_case() As Boolean
        osi.service.device.wrapper(Of slot_int).clear()
        Try
            Dim ok_type As String = guid_str()
            Dim fail_type As String = guid_str()
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              ok_type,
                              Function(v As var, i As slot_int) As slot_int
                                  Return New slot_wrap("ok", i)
                              End Function))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              fail_type,
                              Function(v As var, i As slot_int, ByRef r As slot_int) As Boolean
                                  Return False
                              End Function))

            Dim base_obj As slot_int = New slot_impl()
            Dim dev As idevice(Of slot_int) = base_obj.make_device()
            Dim wrapped As idevice(Of slot_int) = Nothing

            assertion.is_false(device_adapter.wrap(DirectCast(Nothing, var), dev, wrapped))
            assertion.is_false(device_adapter.wrap(New var(strcat("--wrapper=", guid_str())), dev, wrapped))
            assertion.is_false(device_adapter.wrap(New var(strcat("--wrapper=", fail_type)), dev, wrapped))

            wrapped = Nothing
            If assertion.is_true(device_adapter.wrap(New var(), dev, wrapped)) AndAlso
               assertion.is_not_null(wrapped) Then
                assertion.reference_equal(wrapped.get(), base_obj)
            End If

            wrapped = Nothing
            If assertion.is_true(device_adapter.wrap(New var(strcat("--wrapper=", ok_type)), dev, wrapped)) AndAlso
               assertion.is_not_null(wrapped) Then
                Dim w As slot_wrap = Nothing
                If assertion.is_true(cast(wrapped.get(), w)) AndAlso assertion.is_not_null(w) Then
                    assertion.equal(w.tag, "ok")
                    assertion.reference_equal(w.inner, base_obj)
                End If
            End If
        Finally
            osi.service.device.wrapper(Of slot_int).clear()
        End Try
        Return True
    End Function

    Private Shared Function block_wrapper_null_case() As Boolean
        Dim o As block = Nothing
        assertion.is_false(block_wrapper.create(New var(""), Nothing, o))
        assertion.is_null(o)

        Dim f As _do_val_ref(Of block, block, Boolean) = Nothing
        If assertion.is_true(block_wrapper.bind_wrap(New var(""), f)) AndAlso
           assertion.is_not_null(f) Then
            o = Nothing
            assertion.is_false(f(Nothing, o))
            assertion.is_null(o)
        End If
        Return True
    End Function

    Private NotInheritable Class tracking_slot_creator
        Implements idevice_creator(Of slot_int)

        Public last_created As idevice(Of slot_int)

        Public Function create(ByRef o As idevice(Of slot_int)) As Boolean Implements idevice_creator(Of slot_int).create
            last_created = DirectCast(New slot_impl(), slot_int).make_device()
            o = last_created
            Return True
        End Function
    End Class

    Private Shared Function wrappered_device_creator_closes_inner_on_wrap_failure() As Boolean
        osi.service.device.wrapper(Of slot_int).clear()
        Dim sentinel As idevice(Of slot_int) = DirectCast(New slot_impl(), slot_int).make_device()
        Try
            Dim fail_type As String = guid_str()
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              fail_type,
                              Function(v As var, i As slot_int, ByRef r As slot_int) As Boolean
                                  Return False
                              End Function))

            Dim inner1 As New tracking_slot_creator()
            Dim c1 As New wrappered_device_creator(Of slot_int)(inner1, New var(strcat("--wrapper=", guid_str())))
            Dim o1 As idevice(Of slot_int) = sentinel
            assertion.is_false(c1.create(o1))
            assertion.reference_equal(o1, sentinel)
            assertion.is_not_null(inner1.last_created)
            assertion.is_true(inner1.last_created.closed())

            Dim inner2 As New tracking_slot_creator()
            Dim c2 As New wrappered_device_creator(Of slot_int)(inner2, New var(strcat("--wrapper=", fail_type)))
            Dim o2 As idevice(Of slot_int) = sentinel
            assertion.is_false(c2.create(o2))
            assertion.reference_equal(o2, sentinel)
            assertion.is_not_null(inner2.last_created)
            assertion.is_true(inner2.last_created.closed())
        Finally
            sentinel.close()
            osi.service.device.wrapper(Of slot_int).clear()
        End Try
        Return True
    End Function

    Private Shared Function wrap_preserves_output_sentinel_on_failure() As Boolean
        osi.service.device.wrapper(Of slot_int).clear()
        Try
            Dim ok_name As String = guid_str()
            Dim fail_name As String = guid_str()
            Dim unknown_name As String = guid_str()
            Dim fail_global As Boolean = False

            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              ok_name,
                              Function(v As var, i As slot_int, ByRef r As slot_int) As Boolean
                                  r = New slot_wrap("ok", i)
                                  Return True
                              End Function))
            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              fail_name,
                              Function(v As var, i As slot_int, ByRef r As slot_int) As Boolean
                                  r = New slot_wrap("partial", i)
                                  Return False
                              End Function))

            Dim input_obj As slot_int = New slot_impl()
            Dim sentinel As slot_int = New slot_impl()
            Dim o As slot_int = sentinel

            assertion.is_false(osi.service.device.wrapper(Of slot_int).wrap(
                               New var(strcat("--wrapper=", fail_name)), input_obj, o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false(osi.service.device.wrapper(Of slot_int).wrap(
                               New var({strcat("--wrapper=", ok_name, " ", fail_name)}), input_obj, o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false(osi.service.device.wrapper(Of slot_int).wrap(
                               New var({strcat("--wrapper=", ok_name, " ", unknown_name)}), input_obj, o))
            assertion.reference_equal(o, sentinel)

            assertion.is_true(osi.service.device.wrapper(Of slot_int).register(
                              Function(v As var, i As slot_int, ByRef r As slot_int) As Boolean
                                  If fail_global Then
                                      r = New slot_wrap("bad_global", i)
                                      Return False
                                  End If
                                  r = New slot_wrap("good_global", i)
                                  Return True
                              End Function))

            fail_global = True
            assertion.is_false(osi.service.device.wrapper(Of slot_int).wrap(
                               New var(strcat("--wrapper=", ok_name)), input_obj, o))
            assertion.reference_equal(o, sentinel)

            fail_global = False
            assertion.is_true(osi.service.device.wrapper(Of slot_int).wrap(
                              New var(strcat("--wrapper=", ok_name)), input_obj, o))
            Dim outer_w As slot_wrap = Nothing
            Dim inner_w As slot_wrap = Nothing
            If assertion.is_true(cast(o, outer_w)) AndAlso
               assertion.is_true(cast(outer_w.inner, inner_w)) Then
                assertion.equal(outer_w.tag, "good_global")
                assertion.equal(inner_w.tag, "ok")
                assertion.reference_equal(inner_w.inner, input_obj)
            End If
        Finally
            osi.service.device.wrapper(Of slot_int).clear()
        End Try
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return global_wrap_case() AndAlso
               typed_wrap_case() AndAlso
               erased_slot_case() AndAlso
               typed_wrapper_failure_case() AndAlso
               erase_and_empty_case() AndAlso
               concurrent_register_erase_wrap_case() AndAlso
               device_adapter_wrap_case() AndAlso
               block_wrapper_null_case() AndAlso
               wrappered_device_creator_closes_inner_on_wrap_failure() AndAlso
               wrap_preserves_output_sentinel_on_failure()
    End Function

    Public Overrides Function finish() As Boolean
        wrapper.clear(Of int)()
        Return MyBase.finish()
    End Function
End Class

<attributes.test>
Public NotInheritable Class bytes_transformer_block_wrapper_cancel_test
    Private NotInheritable Class blocking_block
        Implements block

        Public ReadOnly started As New osi.root.event.signal_event()
        Public ReadOnly gate As New osi.root.event.signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Private Function make_block(Optional ByVal on_done As Action = Nothing) As event_comb
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         If Not on_done Is Nothing Then
                                             on_done()
                                         End If
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function send(ByVal buff() As Byte,
                             ByVal offset As UInt32,
                             ByVal count As UInt32) As event_comb Implements block_injector.send
            Return make_block()
        End Function

        Public Function receive(ByVal result As ref(Of Byte())) As event_comb Implements block_pump.receive
            Return make_block(Sub() eva(result, New Byte() {4, 5, 6}))
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.succeeded()
        End Function
    End Class

    <attributes.test>
    Private Shared Sub send_and_receive_forward_cancel_and_timeout_and_preserve_sentinel()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each is_receive As Boolean In New Boolean() {False, True}
                Dim b As New blocking_block()
                Dim w As New bytes_transformer_block_wrapper(b)
                Dim sentinel() As Byte = {9, 8}
                Dim out_ref As New ref(Of Byte())(sentinel)
                Dim ec As event_comb = If(is_receive,
                                          w.receive(out_ref),
                                          w.send(New Byte() {1, 2, 3}, uint32_0, 3UI))
                Try
                    assert_begin(ec)
                    assertion.is_true(b.started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+b.inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(sleep_wait_until(Function() (+b.inner_ec).end(), 1, 2000))
                    assertion.is_false((+b.inner_ec).end_result())
                    assertion.reference_equal(+out_ref, sentinel)
                Finally
                    b.gate.mark()
                    If Not (+b.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+b.inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
