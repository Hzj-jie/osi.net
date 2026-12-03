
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
