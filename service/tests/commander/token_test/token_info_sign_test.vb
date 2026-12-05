
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.commander
Imports osi.service.secure
Imports osi.service.transmitter

Public Class token_info_sign_test
    Inherits [case]

    Private Class mock_ppt
    End Class

    Private Class mock_conn
    End Class

    Private Class info
        Inherits token_info(Of mock_ppt, mock_conn)

        Private ReadOnly k() As Byte
        Private ReadOnly s As signer

        Public Sub New(ByVal s As signer)
            assert(Not s Is Nothing)
            Me.s = s
            Me.k = rnd_bytes(rnd_uint(10, 100))
        End Sub

        Public Overrides Function identity(ByVal c As mock_conn) As String
            assert(False)
            Return Nothing
        End Function

        Public Overrides Function identity(ByVal p As mock_ppt) As String
            assert(False)
            Return Nothing
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As mock_ppt) As Int64
            assert(False)
            Return int64_0
        End Function

        Public Overrides Sub shutdown(ByVal c As mock_conn)
            assert(False)
        End Sub

        Public Overrides Function signer(ByVal p As mock_ppt) As signer
            Return s
        End Function

        Public Overrides Function token(ByVal p As mock_ppt) As Byte()
            Return k
        End Function
    End Class

    Private Shared Function sign_case1(ByVal f As info) As Boolean
        assert(Not f Is Nothing)
        Dim code() As Byte = Nothing
        code = rnd_bytes(rnd_uint(100, 200))
        Dim o As piece = Nothing
        If assertion.is_true(f.sign(Nothing, code, o)) Then
            assertion.is_true(f.sign_match(Nothing, code, o))
        End If
        Dim t As piece = Nothing
        assertion.is_true(f.forge_signature(Nothing, code, t))
        assertion.not_equal(o, t)
        Return True
    End Function

    Private Shared Function sign_case2(ByVal f As info) As Boolean
        Dim prefix() As Byte = Nothing
        Dim prefix_len As UInt32 = uint32_0
        prefix_len = rnd_uint(10, 20)
        prefix = rnd_bytes(prefix_len)
        assert(array_size(prefix) = prefix_len)
        Dim code() As Byte = Nothing
        code = rnd_bytes(rnd_uint(100, 200))
        Dim o As piece = Nothing
        If assertion.is_true(f.sign(Nothing, New piece(array_concat(prefix, code)).consume(prefix_len), o)) Then
            assertion.is_true(f.sign_match(Nothing, code, o))
        End If
        Return True
    End Function

    Private Shared Function sign_case(ByVal s As signer) As Boolean
        If s Is Nothing Then
            Return False
        End If
        For i As UInt32 = 0 To 1000
            If Not sign_case1(New info(s)) OrElse Not sign_case2(New info(s)) Then
                Return False
            End If
        Next
        Return True
    End Function

    Private Shared Function null_or_empty_code_case(ByVal s As signer) As Boolean
        Dim f As New info(s)
        Dim sentinel As New piece(New Byte() {1, 2, 3})
        Dim o As piece = sentinel
        assertion.is_false(f.sign(Nothing, DirectCast(Nothing, piece), o))
        assertion.reference_equal(o, sentinel)
        assertion.is_false(f.sign(Nothing, piece.blank, o))
        assertion.reference_equal(o, sentinel)

        Dim valid_sig As piece = Nothing
        assertion.is_true(f.sign(Nothing, New piece(New Byte() {9, 8, 7}), valid_sig))
        assertion.is_false(f.sign_match(Nothing, DirectCast(Nothing, piece), valid_sig))
        assertion.is_false(f.sign_match(Nothing, piece.blank, valid_sig))
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Dim ss() As signer = Nothing
        ss = sign.all_signers()
        For i As Int32 = 0 To array_size_i(ss) - 1
            If Not null_or_empty_code_case(ss(i)) OrElse Not sign_case(ss(i)) Then
                Return False
            End If
        Next
        Return True
    End Function
End Class

<attributes.test>
Public NotInheritable Class token_info_create_herald_test
    Private NotInheritable Class test_token_info
        Inherits token_info(Of Int32, String)

        Public h As herald

        Public Overrides Function identity(ByVal p As Int32) As String
            Return "p"
        End Function

        Public Overrides Function identity(ByVal c As String) As String
            Return "c"
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As Int32) As Int64
            Return 1000
        End Function

        Public Overrides Sub shutdown(ByVal c As String)
        End Sub

        Protected Overrides Function create_herald(ByVal p As Int32, ByVal c As String) As herald
            Return h
        End Function
    End Class

    <attributes.test>
    Private Shared Sub returns_false_when_create_herald_returns_nothing()
        Dim ti As New test_token_info()
        Dim o As herald = New mock_herald()
        assertion.is_false(ti.create_questioner_herald(0, "c", o))
        assertion.is_null(o)

        o = New mock_herald()
        assertion.is_false(ti.create_responder_herald(0, "c", o))
        assertion.is_null(o)

        Dim expected As herald = New mock_herald()
        ti.h = expected
        o = Nothing
        assertion.is_true(ti.create_questioner_herald(0, "c", o))
        assertion.reference_equal(o, expected)

        o = Nothing
        assertion.is_true(ti.create_responder_herald(0, "c", o))
        assertion.reference_equal(o, expected)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class token2_defender_failure_test
    Private NotInheritable Class mock_ppt
    End Class

    Private NotInheritable Class test_token_info
        Inherits token_info(Of mock_ppt, String)

        Private ReadOnly k() As Byte = {1, 2, 3, 4, 5, 6, 7, 8}
        Public h As herald
        Public shutdown_count As Int32

        Public Overrides Function identity(ByVal p As mock_ppt) As String
            Return "p"
        End Function

        Public Overrides Function identity(ByVal c As String) As String
            Return c
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As mock_ppt) As Int64
            Return 1000
        End Function

        Public Overrides Sub shutdown(ByVal c As String)
            shutdown_count += 1
        End Sub

        Public Overrides Function token(ByVal p As mock_ppt) As Byte()
            Return k
        End Function

        Protected Overrides Function create_herald(ByVal p As mock_ppt, ByVal c As String) As herald
            Return h
        End Function
    End Class

    Private NotInheritable Class drop_before_ack_herald
        Implements herald

        Private ReadOnly ti As test_token_info
        Private ReadOnly ppt As mock_ppt
        Private send_step As Int32
        Private recv_step As Int32
        Private signed_challenge As piece

        Public Sub New(ByVal ti As test_token_info, ByVal ppt As mock_ppt)
            Me.ti = ti
            Me.ppt = ppt
        End Sub

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            Return sync_async(Function() As Boolean
                                  send_step += 1
                                  If send_step = 1 Then
                                      Dim code As piece = New piece(i.action()).consume(
                                                              osi.service.commander.constants.token2_prefix_len)
                                      Return ti.sign(ppt, code, signed_challenge)
                                  End If
                                  Return True
                              End Function)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            recv_step += 1
            If recv_step = 1 Then
                Return sync_async(Sub()
                                      o.set(command.[New]().attach(signed_challenge.export()))
                                  End Sub)
            End If
            Return event_comb.failed()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  pending.set(True)
                              End Sub)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub preserves_caller_ref_and_does_not_leak_collection_on_failure()
        Dim ti As New test_token_info()
        Dim ppts As New object_unique_set(Of mock_ppt)()
        Dim d As token2_defender(Of mock_ppt, String) = token2_defender.[New](ppts, ti)

        Dim sentinel As New mock_ppt()
        Dim r As New ref(Of mock_ppt)(sentinel)
        assertion.is_false(async_sync(d("c0", r)))
        assertion.equal(ti.shutdown_count, 1)
        assertion.reference_equal(+r, sentinel)

        Dim matched As New mock_ppt()
        assertion.is_true(ppts.insert(matched))
        ti.h = New drop_before_ack_herald(ti, matched)
        assertion.is_false(async_sync(d("c1", r)))
        assertion.equal(ti.shutdown_count, 2)
        assertion.reference_equal(+r, sentinel)

        ti.h = New drop_before_ack_herald(ti, matched)
        Dim empty_r As New ref(Of mock_ppt)()
        assertion.is_false(async_sync(d("c2", empty_r)))
        assertion.equal(ti.shutdown_count, 3)
        assertion.is_true(empty_r.empty())
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class token2_challenger_failure_test
    Private NotInheritable Class mock_ppt
    End Class

    Private NotInheritable Class test_token_info
        Inherits token_info(Of mock_ppt, String)

        Private ReadOnly k() As Byte = {1, 2, 3, 4, 5, 6, 7, 8}
        Public h As herald
        Public shutdown_count As Int32

        Public Overrides Function identity(ByVal p As mock_ppt) As String
            Return "p"
        End Function

        Public Overrides Function identity(ByVal c As String) As String
            Return c
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As mock_ppt) As Int64
            Return 1000
        End Function

        Public Overrides Sub shutdown(ByVal c As String)
            shutdown_count += 1
        End Sub

        Public Overrides Function token(ByVal p As mock_ppt) As Byte()
            Return k
        End Function

        Protected Overrides Function create_herald(ByVal p As mock_ppt, ByVal c As String) As herald
            Return h
        End Function
    End Class

    Private NotInheritable Class failing_challenger_herald
        Implements herald

        Private ReadOnly ti As test_token_info
        Private ReadOnly ppt As mock_ppt
        Private ReadOnly fail_initial_receive As Boolean
        Private send_step As Int32
        Private recv_step As Int32
        Private defender_reply As piece

        Public Sub New(ByVal ti As test_token_info,
                       ByVal ppt As mock_ppt,
                       ByVal fail_initial_receive As Boolean)
            Me.ti = ti
            Me.ppt = ppt
            Me.fail_initial_receive = fail_initial_receive
        End Sub

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            send_step += 1
            If send_step = 1 Then
                Return sync_async(Function() As Boolean
                                      Return ti.sign(ppt, New piece(i.action()), defender_reply)
                                  End Function)
            End If
            Return event_comb.failed()
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            recv_step += 1
            If fail_initial_receive Then
                Return event_comb.failed()
            End If
            If recv_step = 1 Then
                Return sync_async(Sub()
                                      o.set(command.[New]().attach(
                                                array_concat(osi.service.commander.constants.token2_prefix,
                                                             New Byte() {9, 8, 7, 6, 5, 4, 3, 2})))
                                  End Sub)
            End If
            Return sync_async(Sub()
                                  o.set(command.[New]().attach(defender_reply.export()))
                              End Sub)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  pending.set(True)
                              End Sub)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub preserves_caller_accepted_ref_on_mid_handshake_and_initial_failure()
        Dim ti As New test_token_info()
        Dim ppt As New mock_ppt()

        ti.h = New failing_challenger_herald(ti, ppt, True)
        Dim accepted As New ref(Of Boolean)(True)
        assertion.is_false(async_sync(token2_challenger.[New](ti, ppt, "c0")(accepted)))
        assertion.equal(ti.shutdown_count, 1)
        assertion.is_true(+accepted)

        ti.h = New failing_challenger_herald(ti, ppt, False)
        accepted.set(False)
        assertion.is_false(async_sync(token2_challenger.[New](ti, ppt, "c1")(accepted)))
        assertion.equal(ti.shutdown_count, 2)
        assertion.is_false(+accepted)

        ti.h = New failing_challenger_herald(ti, ppt, False)
        assertion.is_false(async_sync(token2_challenger.[New](ti, ppt, "c2")(Nothing)))
        assertion.equal(ti.shutdown_count, 3)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class itoken_defender_cancel_test
    Private NotInheritable Class mock_ppt
    End Class

    Private NotInheritable Class tracking_token_info
        Inherits token_info(Of mock_ppt, String)

        Private ReadOnly k() As Byte = {1, 2, 3, 4}
        Public ReadOnly c1_shutdowns As New osi.root.lock.atomic_int()
        Public ReadOnly c2_shutdowns As New osi.root.lock.atomic_int()
        Public ReadOnly c3_shutdowns As New osi.root.lock.atomic_int()
        Public ReadOnly c4_shutdowns As New osi.root.lock.atomic_int()
        Public ReadOnly c5_shutdowns As New osi.root.lock.atomic_int()
        Public ReadOnly c6_shutdowns As New osi.root.lock.atomic_int()

        Public Overrides Function identity(ByVal p As mock_ppt) As String
            Return "p"
        End Function

        Public Overrides Function identity(ByVal c As String) As String
            Return c
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As mock_ppt) As Int64
            Return 1000
        End Function

        Public Overrides Sub shutdown(ByVal c As String)
            Select Case c
                Case "c1"
                    c1_shutdowns.increment()
                Case "c2"
                    c2_shutdowns.increment()
                Case "c3"
                    c3_shutdowns.increment()
                Case "c4"
                    c4_shutdowns.increment()
                Case "c5"
                    c5_shutdowns.increment()
                Case "c6"
                    c6_shutdowns.increment()
            End Select
        End Sub

        Public Overrides Function token(ByVal p As mock_ppt) As Byte()
            Return k
        End Function

        Protected Overrides Function create_herald(ByVal p As mock_ppt, ByVal c As String) As herald
            Return Nothing
        End Function
    End Class

    Private NotInheritable Class stub_defender
        Inherits itoken_defender(Of mock_ppt, String)

        Private ReadOnly handler As Func(Of String, mock_ppt, ref(Of mock_ppt), event_comb)

        Public Sub New(ByVal info As token_info(Of mock_ppt, String),
                       ByVal max_connecting As UInt32,
                       ByVal wait_ms As Int64,
                       ByVal handler As Func(Of String, mock_ppt, ref(Of mock_ppt), event_comb))
            MyBase.New(info, max_connecting, wait_ms)
            Me.handler = handler
        End Sub

        Protected Overrides Function verify_token(ByVal c As String,
                                                  ByVal p As mock_ppt,
                                                  ByVal r As ref(Of mock_ppt)) As event_comb
            Return handler(c, p, r)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub cancel_and_timeout_release_connecting_and_shutdown_once()
        Dim ti As New tracking_token_info()
        Dim matched As New mock_ppt()
        Dim sentinel As New mock_ppt()
        Dim verify_calls As New osi.root.lock.atomic_int()
        Dim s1 As New osi.root.event.signal_event()
        Dim g1 As New osi.root.event.signal_event()
        Dim d1 As New osi.root.event.signal_event()
        Dim c1_ec As event_comb = Nothing
        Dim s4 As New osi.root.event.signal_event()
        Dim g4 As New osi.root.event.signal_event()
        Dim d4 As New osi.root.event.signal_event()
        Dim c4_ec As event_comb = Nothing
        Dim d As New stub_defender(ti,
                                   uint32_1,
                                   1000,
                                   Function(ByVal c As String,
                                            ByVal p As mock_ppt,
                                            ByVal r As ref(Of mock_ppt)) As event_comb
                                       verify_calls.increment()
                                       Select Case c
                                           Case "c1"
                                               c1_ec = New event_comb(Function() As Boolean
                                                                          s1.mark()
                                                                          Return waitfor(g1) AndAlso goto_next()
                                                                      End Function,
                                                                      Function() As Boolean
                                                                          r.set(matched)
                                                                          d1.mark()
                                                                          Return goto_end()
                                                                      End Function)
                                               Return c1_ec
                                           Case "c3"
                                               Return sync_async(Sub()
                                                                     r.set(matched)
                                                                 End Sub)
                                           Case "c4"
                                               c4_ec = New event_comb(Function() As Boolean
                                                                          s4.mark()
                                                                          Return waitfor(g4) AndAlso goto_next()
                                                                      End Function,
                                                                      Function() As Boolean
                                                                          r.set(matched)
                                                                          d4.mark()
                                                                          Return goto_end()
                                                                      End Function)
                                               Return c4_ec
                                           Case "c5"
                                               Return Nothing
                                           Case "c6"
                                               Return event_comb.succeeded()
                                           Case Else
                                               Return event_comb.failed()
                                       End Select
                                   End Function)
        d.attach(matched)

        Dim r1 As New ref(Of mock_ppt)(sentinel)
        Dim r2 As New ref(Of mock_ppt)(sentinel)
        Dim ec1 As event_comb = d("c1", r1)
        Try
            assert_begin(ec1)
            assertion.is_true(s1.wait(seconds_to_milliseconds(5)))

            Dim ec2 As event_comb = d("c2", r2)
            assert_begin(ec2)
            assertion.is_true(sleep_wait_until(Function() ec2.pending(), 1, seconds_to_milliseconds(5)))
            assertion.equal(+verify_calls, 1)
            ec2.cancel()
            assertion.is_true(sleep_wait_until(Function() ec2.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(ec2.end_result())
            assertion.equal(+ti.c2_shutdowns, 1)
            assertion.reference_equal(+r2, sentinel)
            assertion.equal(+verify_calls, 1)

            ec1.cancel()
            assertion.is_true(sleep_wait_until(Function() ec1.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(ec1.end_result())
            assertion.is_true(sleep_wait_until(Function() c1_ec.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(c1_ec.end_result())
            assertion.is_false(d1.marked())
            assertion.equal(+ti.c1_shutdowns, 1)
            assertion.reference_equal(+r1, sentinel)
        Finally
            g1.mark()
            If Not c1_ec Is Nothing Then
                sleep_wait_until(Function() c1_ec.end(), 1, seconds_to_milliseconds(5))
            End If
        End Try
        sleep(20)
        assertion.equal(+ti.c1_shutdowns, 1)
        assertion.reference_equal(+r1, sentinel)

        Dim r3 As New ref(Of mock_ppt)(sentinel)
        Using assertion.timelimited_operation(0, 800)
            assertion.is_true(async_sync(d("c3", r3)))
        End Using
        assertion.reference_equal(+r3, matched)
        assertion.equal(+ti.c3_shutdowns, 0)

        Dim r4 As New ref(Of mock_ppt)(sentinel)
        Dim ec4 As event_comb = d("c4", r4)
        Try
            assert_begin(ec4)
            assertion.is_true(s4.wait(seconds_to_milliseconds(5)))
            ec4.cancellation_control.timeout(30)
            assertion.is_true(sleep_wait_until(Function() ec4.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(ec4.end_result())
            assertion.is_true(sleep_wait_until(Function() c4_ec.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(c4_ec.end_result())
            assertion.is_false(d4.marked())
            assertion.equal(+ti.c4_shutdowns, 1)
            assertion.reference_equal(+r4, sentinel)
        Finally
            g4.mark()
            If Not c4_ec Is Nothing Then
                sleep_wait_until(Function() c4_ec.end(), 1, seconds_to_milliseconds(5))
            End If
        End Try
        sleep(20)
        assertion.equal(+ti.c4_shutdowns, 1)
        assertion.reference_equal(+r4, sentinel)

        Dim r5 As New ref(Of mock_ppt)(sentinel)
        assertion.is_false(async_sync(d("c5", r5)))
        assertion.equal(+ti.c5_shutdowns, 1)
        assertion.reference_equal(+r5, sentinel)

        Dim r6 As New ref(Of mock_ppt)(sentinel)
        assertion.is_true(async_sync(d("c6", r6)))
        assertion.equal(+ti.c6_shutdowns, 1)
        assertion.is_null(+r6)
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 1500)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class itoken_challenger_cancel_test
    Private NotInheritable Class mock_ppt
    End Class

    Private NotInheritable Class dummy_herald
        Implements herald

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            Return event_comb.succeeded()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class tracking_token_info
        Inherits token_info(Of mock_ppt, String)

        Private ReadOnly k() As Byte = {1, 2, 3, 4}
        Private ReadOnly h As New dummy_herald()
        Public ReadOnly shutdown_count As New osi.root.lock.atomic_int()

        Public Overrides Function identity(ByVal p As mock_ppt) As String
            Return "p"
        End Function

        Public Overrides Function identity(ByVal c As String) As String
            Return c
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As mock_ppt) As Int64
            Return 1000
        End Function

        Public Overrides Sub shutdown(ByVal c As String)
            shutdown_count.increment()
        End Sub

        Public Overrides Function token(ByVal p As mock_ppt) As Byte()
            Return k
        End Function

        Protected Overrides Function create_herald(ByVal p As mock_ppt, ByVal c As String) As herald
            Return h
        End Function
    End Class

    Private NotInheritable Class stub_challenger
        Inherits itoken_challenger(Of mock_ppt, String)

        Private ReadOnly handler As Func(Of herald, ref(Of Boolean), event_comb)

        Public Sub New(ByVal info As token_info(Of mock_ppt, String),
                       ByVal p As mock_ppt,
                       ByVal c As String,
                       ByVal handler As Func(Of herald, ref(Of Boolean), event_comb))
            MyBase.New(info, p, c)
            Me.handler = handler
        End Sub

        Protected Overrides Function question(ByVal h As herald, ByVal accepted As ref(Of Boolean)) As event_comb
            Return handler(h, accepted)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub cancel_timeout_throw_and_invalid_question_shutdown_once_and_preserve_ref()
        Dim ppt As New mock_ppt()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim ti As New tracking_token_info()
            Dim s As New osi.root.event.signal_event()
            Dim g As New osi.root.event.signal_event()
            Dim inner_ec As event_comb = Nothing
            Dim ch As New stub_challenger(ti,
                                          ppt,
                                          "c",
                                          Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                              inner_ec = New event_comb(Function() As Boolean
                                                                            s.mark()
                                                                            Return waitfor(g) AndAlso goto_next()
                                                                        End Function,
                                                                        Function() As Boolean
                                                                            a.set(False)
                                                                            Return goto_end()
                                                                        End Function)
                                              Return inner_ec
                                          End Function)
            Dim accepted As New ref(Of Boolean)(True)
            Dim ec As event_comb = ch(accepted)
            Try
                assert_begin(ec)
                assertion.is_true(s.wait(seconds_to_milliseconds(5)))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false(ec.end_result())
                assertion.is_true(sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5)))
                assertion.is_false(inner_ec.end_result())
                assertion.equal(+ti.shutdown_count, 1)
                assertion.is_true(+accepted)
            Finally
                g.mark()
                If Not inner_ec Is Nothing Then
                    sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5))
                End If
            End Try
            sleep(20)
            assertion.equal(+ti.shutdown_count, 1)
            assertion.is_true(+accepted)
        Next

        ' Late completion from a nested event_comb that ignores outer cancellation must not clobber caller ref.
        Dim ti_late As New tracking_token_info()
        Dim s_late As New osi.root.event.signal_event()
        Dim g_late As New osi.root.event.signal_event()
        Dim d_late As New osi.root.event.signal_event()
        Dim ch_late As New stub_challenger(ti_late,
                                           ppt,
                                           "c_late",
                                           Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                               Dim nested As event_comb = Nothing
                                               Return New event_comb(Function() As Boolean
                                                                         nested = New event_comb(
                                                                             Function() As Boolean
                                                                                 s_late.mark()
                                                                                 Return waitfor(g_late) AndAlso goto_next()
                                                                             End Function,
                                                                             Function() As Boolean
                                                                                 a.set(False)
                                                                                 d_late.mark()
                                                                                 Return goto_end()
                                                                             End Function)
                                                                         Return waitfor(nested) AndAlso goto_next()
                                                                     End Function,
                                                                     Function() As Boolean
                                                                         Return nested.end_result() AndAlso goto_end()
                                                                     End Function)
                                           End Function)
        Dim acc_late As New ref(Of Boolean)(True)
        Dim ec_late As event_comb = ch_late(acc_late)
        Try
            assert_begin(ec_late)
            assertion.is_true(s_late.wait(seconds_to_milliseconds(5)))
            ec_late.cancel()
            assertion.is_true(sleep_wait_until(Function() ec_late.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(ec_late.end_result())
            assertion.equal(+ti_late.shutdown_count, 1)
            assertion.is_true(+acc_late)
        Finally
            g_late.mark()
            assertion.is_true(d_late.wait(seconds_to_milliseconds(5)))
        End Try
        sleep(20)
        assertion.equal(+ti_late.shutdown_count, 1)
        assertion.is_true(+acc_late)

        Dim ti_throw As New tracking_token_info()
        Dim acc_throw As New ref(Of Boolean)(True)
        Dim ch_throw As New stub_challenger(ti_throw,
                                            ppt,
                                            "c_throw",
                                            Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                                Throw New InvalidOperationException("injected_challenger_error")
                                            End Function)
        assertion.is_false(async_sync(ch_throw(acc_throw)))
        assertion.equal(+ti_throw.shutdown_count, 1)
        assertion.is_true(+acc_throw)

        Dim ti_null As New tracking_token_info()
        Dim acc_null As New ref(Of Boolean)(True)
        Dim ch_null As New stub_challenger(ti_null,
                                           ppt,
                                           "c_null",
                                           Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                               Return Nothing
                                           End Function)
        assertion.is_false(async_sync(ch_null(acc_null)))
        assertion.equal(+ti_null.shutdown_count, 1)
        assertion.is_true(+acc_null)

        Dim ended As New event_comb(Function() As Boolean
                                        Return goto_end()
                                    End Function)
        assertion.is_true(async_sync(ended))
        Dim ti_ended As New tracking_token_info()
        Dim acc_ended As New ref(Of Boolean)(True)
        Dim ch_ended As New stub_challenger(ti_ended,
                                            ppt,
                                            "c_ended",
                                            Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                                Return ended
                                            End Function)
        assertion.is_false(async_sync(ch_ended(acc_ended)))
        assertion.equal(+ti_ended.shutdown_count, 1)
        assertion.is_true(+acc_ended)

        Dim ti_reject As New tracking_token_info()
        Dim acc_reject As New ref(Of Boolean)(True)
        Dim ch_reject As New stub_challenger(ti_reject,
                                             ppt,
                                             "c_reject",
                                             Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                                 Return sync_async(Sub()
                                                                       a.set(False)
                                                                   End Sub)
                                             End Function)
        assertion.is_true(async_sync(ch_reject(acc_reject)))
        assertion.equal(+ti_reject.shutdown_count, 1)
        assertion.is_false(+acc_reject)

        Dim ti_ok As New tracking_token_info()
        Dim acc_ok As New ref(Of Boolean)(False)
        Dim ch_ok As New stub_challenger(ti_ok,
                                         ppt,
                                         "c_ok",
                                         Function(ByVal h As herald, ByVal a As ref(Of Boolean)) As event_comb
                                             Return sync_async(Sub()
                                                                   a.set(True)
                                                               End Sub)
                                         End Function)
        assertion.is_true(async_sync(ch_ok(acc_ok)))
        assertion.equal(+ti_ok.shutdown_count, 0)
        assertion.is_true(+acc_ok)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class concrete_token_cancel_test
    Private NotInheritable Class mock_ppt
    End Class

    <osi.root.utils.type_attribute()>
    Private NotInheritable Class blocking_token_herald
        Implements herald

        Shared Sub New()
            osi.root.utils.type_attribute.of(Of blocking_token_herald)().set(
                trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Private ReadOnly block_stage As String
        Private ReadOnly challenge_cmd As command
        Public ReadOnly started As New osi.root.event.signal_event()
        Public ReadOnly gate As New osi.root.event.signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Sub New(ByVal block_stage As String, Optional ByVal challenge_cmd As command = Nothing)
            Me.block_stage = block_stage
            Me.challenge_cmd = challenge_cmd
        End Sub

        Private Function make_block() As event_comb
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            If block_stage = "send" Then
                Return make_block()
            End If
            Return event_comb.succeeded()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            If block_stage = "sense" Then
                Return make_block()
            End If
            Return sync_async(Sub() pending.set(True))
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            If block_stage = "receive" Then
                Return make_block()
            End If
            If Not challenge_cmd Is Nothing Then
                Return sync_async(Sub() o.set(challenge_cmd))
            End If
            Return event_comb.failed()
        End Function
    End Class

    Private NotInheritable Class test_info
        Inherits token_info(Of mock_ppt, String)

        Private ReadOnly k() As Byte = {1, 2, 3, 4, 5, 6, 7, 8}
        Public h As herald
        Public ReadOnly shutdown_count As New osi.root.lock.atomic_int()

        Public Overrides Function identity(ByVal p As mock_ppt) As String
            Return "p"
        End Function

        Public Overrides Function identity(ByVal c As String) As String
            Return c
        End Function

        Public Overrides Function response_timeout_ms(ByVal p As mock_ppt) As Int64
            Return 5000
        End Function

        Public Overrides Sub shutdown(ByVal c As String)
            shutdown_count.increment()
        End Sub

        Public Overrides Function token(ByVal p As mock_ppt) As Byte()
            Return k
        End Function

        Protected Overrides Function create_herald(ByVal p As mock_ppt, ByVal c As String) As herald
            Return h
        End Function
    End Class

    Private Shared Sub trigger_and_assert(ByVal outer As event_comb,
                                          ByVal h As blocking_token_herald,
                                          ByVal use_timeout As Boolean,
                                          ByVal expect_inner_cancelled As Boolean)
        assert_begin(outer)
        assertion.is_true(h.started.wait(2000))
        assertion.is_true(sleep_wait_until(Function() (+h.inner_ec).pending(), 1, 2000))
        If use_timeout Then
            outer.cancellation_control.timeout(30)
        Else
            outer.cancel()
        End If
        assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
        assertion.is_false(outer.end_result())
        If expect_inner_cancelled Then
            assertion.is_true(sleep_wait_until(Function() (+h.inner_ec).end(), 1, 2000))
            assertion.is_false((+h.inner_ec).end_result())
        End If
    End Sub

    Private Shared Sub release_and_wait(ByVal h As blocking_token_herald)
        h.gate.mark()
        If Not (+h.inner_ec) Is Nothing Then
            assertion.is_true(sleep_wait_until(Function() (+h.inner_ec).end(), 1, 2000))
        End If
    End Sub

    <attributes.test>
    Private Shared Sub v1_and_v2_challengers_and_defenders_forward_cancel_and_timeout()
        Dim v1_verify As System.Reflection.MethodInfo =
            GetType(token_defender(Of mock_ppt, String)).GetMethod(
                "verify_token",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic,
                Nothing,
                New Type() {GetType(herald), GetType(mock_ppt), GetType(ref(Of mock_ppt))},
                Nothing)
        Dim v2_verify As System.Reflection.MethodInfo =
            GetType(token2_defender(Of mock_ppt, String)).GetMethod(
                "verify_token",
                System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic,
                Nothing,
                New Type() {GetType(String), GetType(herald), GetType(mock_ppt), GetType(ref(Of mock_ppt))},
                Nothing)
        assertion.is_not_null(v1_verify)
        assertion.is_not_null(v2_verify)

        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim ppt As New mock_ppt()
            Dim sentinel_ppt As New mock_ppt()

            ' 1. token_challenger (v1): outer ends, sentinel preserved, shutdown called once.
            Dim h_v1c As New blocking_token_herald("send")
            Dim ti_v1c As New test_info() With {.h = h_v1c}
            Try
                Dim accepted As New ref(Of Boolean)(True)
                Dim ch As token_challenger(Of mock_ppt, String) = token_challenger.[New](ti_v1c, ppt, "c1")
                trigger_and_assert(ch(accepted), h_v1c, use_timeout, False)
                assertion.is_true(+accepted)
                assertion.equal(+ti_v1c.shutdown_count, 1)
            Finally
                release_and_wait(h_v1c)
            End Try

            ' 2. token_defender (v1): direct verify_token cancels h.receive via responder -> herald_responder.
            Dim h_v1d As New blocking_token_herald("receive")
            Dim ti_v1d As New test_info() With {.h = h_v1d}
            Dim ppts_v1d As New object_unique_set(Of mock_ppt)()
            assertion.is_true(ppts_v1d.insert(ppt))
            Try
                Dim out_ppt As New ref(Of mock_ppt)(sentinel_ppt)
                Dim df As token_defender(Of mock_ppt, String) = token_defender.[New](ppts_v1d, ti_v1d)
                Dim ec As event_comb = DirectCast(v1_verify.Invoke(df, New Object() {h_v1d, ppt, out_ppt}), event_comb)
                trigger_and_assert(ec, h_v1d, use_timeout, True)
                assertion.reference_equal(+out_ppt, sentinel_ppt)
            Finally
                release_and_wait(h_v1d)
            End Try

            ' 3. token2_challenger (v2): send after valid challenge is cancelled directly; initial wait_and_receive ends outer cleanly.
            Dim challenge_payload() As Byte = array_concat(osi.service.commander.constants.token2_prefix,
                                                           New Byte() {10, 20, 30, 40})
            Dim h_v2cs As New blocking_token_herald("send", command.[New]().attach(challenge_payload))
            Dim ti_v2cs As New test_info() With {.h = h_v2cs}
            Try
                Dim accepted As New ref(Of Boolean)(True)
                Dim ch As token2_challenger(Of mock_ppt, String) = token2_challenger.[New](ti_v2cs, ppt, "c2s")
                trigger_and_assert(ch(accepted), h_v2cs, use_timeout, True)
                assertion.is_true(+accepted)
                assertion.equal(+ti_v2cs.shutdown_count, 1)
            Finally
                release_and_wait(h_v2cs)
            End Try

            Dim h_v2cr As New blocking_token_herald("receive")
            Dim ti_v2cr As New test_info() With {.h = h_v2cr}
            Try
                Dim accepted As New ref(Of Boolean)(True)
                Dim ch As token2_challenger(Of mock_ppt, String) = token2_challenger.[New](ti_v2cr, ppt, "c2r")
                trigger_and_assert(ch(accepted), h_v2cr, use_timeout, False)
                assertion.is_true(+accepted)
                assertion.equal(+ti_v2cr.shutdown_count, 1)
            Finally
                release_and_wait(h_v2cr)
            End Try

            ' 4. token2_defender (v2): direct verify_token cancels initial send; wait_and_receive ends outer cleanly.
            For Each stage As String In New String() {"send", "receive"}
                Dim h As New blocking_token_herald(stage)
                Dim ti As New test_info() With {.h = h}
                Dim ppts As New object_unique_set(Of mock_ppt)()
                assertion.is_true(ppts.insert(ppt))
                Try
                    Dim out_ppt As New ref(Of mock_ppt)()
                    Dim df As token2_defender(Of mock_ppt, String) = token2_defender.[New](ppts, ti)
                    Dim ec As event_comb = DirectCast(v2_verify.Invoke(df, New Object() {"d2", h, ppt, out_ppt}), event_comb)
                    trigger_and_assert(ec, h, use_timeout, stage = "send")
                    assertion.is_true(out_ppt.empty())
                Finally
                    release_and_wait(h)
                End Try
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <attributes.test>
    Private Shared Sub public_accept_forwards_cancel_and_timeout_to_concrete_defenders()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim ppt As New mock_ppt()
            Dim sentinel_ppt As New mock_ppt()

            For Each stage As String In New String() {"sense", "receive"}
                Dim h As New blocking_token_herald(stage)
                Dim ti As New test_info() With {.h = h}
                Dim ppts As New object_unique_set(Of mock_ppt)()
                assertion.is_true(ppts.insert(ppt))
                Try
                    Dim out_ppt As New ref(Of mock_ppt)(sentinel_ppt)
                    Dim df As token_defender(Of mock_ppt, String) = token_defender.[New](ppts, ti)
                    trigger_and_assert(df("v1_" & stage, out_ppt), h, use_timeout, True)
                    assertion.reference_equal(+out_ppt, sentinel_ppt)
                    assertion.equal(+ti.shutdown_count, 1)
                Finally
                    release_and_wait(h)
                End Try
            Next

            For Each stage As String In New String() {"send", "sense", "receive"}
                Dim h As New blocking_token_herald(stage)
                Dim ti As New test_info() With {.h = h}
                Dim ppts As New object_unique_set(Of mock_ppt)()
                assertion.is_true(ppts.insert(ppt))
                Try
                    Dim out_ppt As New ref(Of mock_ppt)(sentinel_ppt)
                    Dim df As token2_defender(Of mock_ppt, String) = token2_defender.[New](ppts, ti)
                    trigger_and_assert(df("v2_" & stage, out_ppt), h, use_timeout, True)
                    assertion.reference_equal(+out_ppt, sentinel_ppt)
                    assertion.equal(+ti.shutdown_count, 1)
                Finally
                    release_and_wait(h)
                End Try
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
