
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander
Imports osi.service.iosys
Imports osi.service.streamer

Public Class iosys_test
    Inherits [case]

    Protected Const flower_size As UInt32 = 1024

    Protected Class iosys_test_case
        Public ReadOnly value As Int32

        Public Sub New()
            Me.New(rnd_int())
        End Sub

        Private Sub New(ByVal v As Int32)
            value = v
        End Sub

        Public Shared Narrowing Operator CType(ByVal this As iosys_test_case) As command
            If this Is Nothing Then
                Return Nothing
            End If
            Return command.[New]().attach(osi.service.iosys.constants.remote.parameters.bytes, this.value)
        End Operator

        Public Shared Narrowing Operator CType(ByVal this As command) As iosys_test_case
            If this Is Nothing Then
                Return Nothing
            End If
            Dim v As Int32 = 0
            If this.parameter(osi.service.iosys.constants.remote.parameters.bytes, v) Then
                Return New iosys_test_case(v)
            End If
            Return Nothing
        End Operator
    End Class

    Private Class iosys_test_ar
        Implements iagent(Of iosys_test_case), ireceiver(Of iosys_test_case)

        Private ReadOnly q As qless2(Of iosys_test_case)

        Public Event deliver(ByVal c As iosys_test_case,
                             ByRef failed As Boolean) Implements iagent(Of iosys_test_case).deliver

        Public Sub New()
            q = New qless2(Of iosys_test_case)()
        End Sub

        Public Function receive(ByVal c As iosys_test_case) _
                               As event_comb Implements ireceiver(Of iosys_test_case).receive
            If assertion.is_not_null(c) Then
                Dim lc As iosys_test_case = Nothing
                While assertion.is_true(q.pop(lc))
                    assert(Not lc Is Nothing)
                    If assertion.equal(c.value, lc.value) Then
                        Exit While
                    End If
                End While
            End If
            Return Nothing
        End Function

        Public Sub start(ByVal round As Int64, ByVal interval_ms As Int64)
            assertion.is_true(async_sync(New event_comb(Function() As Boolean
                                                            Return waitfor(Function() q.size() < flower_size,
                                                                           minutes_to_milliseconds(1)) AndAlso
                                                                   goto_next()
                                                        End Function,
                                                  Function() As Boolean
                                                      assertion.less_or_equal(q.size(), flower_size)
                                                      Dim c As New iosys_test_case()
                                                      q.emplace(c)
                                                      Dim f As Boolean = False
                                                      RaiseEvent deliver(c, f)
                                                      assertion.is_false(f)
                                                      If round = 0 Then
                                                          Return goto_next()
                                                      End If
                                                      round -= 1
                                                      Return waitfor(interval_ms) AndAlso
                                                             goto_begin()
                                                  End Function,
                                                  Function() As Boolean
                                                      Return waitfor(Function() q.empty(),
                                                                     minutes_to_milliseconds(1)) AndAlso
                                                             goto_end()
                                                  End Function)))
            assertion.is_true(q.empty())
        End Sub
    End Class

    Private ReadOnly round As Int64
    Private ReadOnly interval_ms As Int64

    Public Sub New()
        Me.New(32 * flower_size)
    End Sub

    Protected Sub New(ByVal round As Int64)
        Me.New(round, 0)
    End Sub

    Protected Sub New(ByVal round As Int64, ByVal interval_ms As Int64)
        assert(round > 0)
        assert(interval_ms >= 0)
        Me.round = round * If(isdebugbuild(), 1, 4)
        Me.interval_ms = interval_ms
    End Sub

    Protected Overridable Function create_iosys(ByRef first As iosys(Of iosys_test_case),
                                                ByRef last As iosys(Of iosys_test_case)) As Boolean
        first = New iosys(Of iosys_test_case)(flower_size)
        last = first
        Return True
    End Function

    Public NotOverridable Overrides Function run() As Boolean
        Dim f As iosys(Of iosys_test_case) = Nothing
        Dim l As iosys(Of iosys_test_case) = Nothing
        If assertion.is_true(create_iosys(f, l)) Then
            Dim ar As New iosys_test_ar()
            If assertion.is_true(f.listen(ar)) AndAlso
               assertion.is_true(l.notice(ar)) Then
                ar.start(round, interval_ms)
            End If
        End If
        assertion.is_true(If(object_compare(f, l) = 0, f.stop(), f.stop() AndAlso l.stop()))
        'wait a second to let the iosys stop working
        sleep()
        Return True
    End Function
End Class

<test>
Public NotInheritable Class agents_deliver_test
    Private NotInheritable Class mock_agent
        Implements iagent(Of Int32)

        Public Event deliver(ByVal c As Int32, ByRef failed As Boolean) Implements iagent(Of Int32).deliver

        Public Function emit(ByVal c As Int32) As Boolean
            Dim failed As Boolean = False
            RaiseEvent deliver(c, failed)
            Return failed
        End Function
    End Class

    <test>
    Private Shared Sub preserves_receive_failed_and_delivers_to_subsequent_listeners()
        Dim full_pipe As New pipe(Of Int32)(uint32_1, 0, False)
        assertion.is_true(full_pipe.sync_push(111))
        Dim healthy_pipe As New pipe(Of Int32)(uint32_1, 0, False)

        Dim failing_agent As New agents(Of Int32)(full_pipe)
        Dim healthy_agent As New agents(Of Int32)(healthy_pipe)
        Dim source As New mock_agent()

        assertion.is_true(failing_agent.listen(source))
        assertion.is_true(healthy_agent.listen(source))
        Try
            assertion.is_true(source.emit(42))
            Dim received As Int32 = 0
            assertion.is_true(healthy_pipe.sync_pop(received))
            assertion.equal(received, 42)
        Finally
            assertion.is_true(failing_agent.ignore(source))
            assertion.is_true(healthy_agent.ignore(source))
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class command_rreceiver_test
    Private NotInheritable Class test_case
        Public ReadOnly cmd As command

        Public Sub New(ByVal cmd As command)
            Me.cmd = cmd
        End Sub

        Public Shared Narrowing Operator CType(ByVal this As test_case) As command
            If this Is Nothing Then
                Return Nothing
            End If
            Return this.cmd
        End Operator
    End Class

    Private NotInheritable Class recording_command_rreceiver
        Inherits command_rreceiver(Of test_case)

        Public received As command

        Protected Overrides Function receive(ByVal i As command) As event_comb
            received = i
            Return event_comb.succeeded()
        End Function
    End Class

    <test>
    Private Shared Sub receive_returns_false_when_command_is_nothing()
        Dim rec As New recording_command_rreceiver()
        assertion.is_false(async_sync(rec.receive(Nothing)))
        assertion.is_null(rec.received)

        assertion.is_false(async_sync(rec.receive(New test_case(Nothing))))
        assertion.is_null(rec.received)

        Dim cmd As command = command.[New]()
        assertion.is_true(async_sync(rec.receive(New test_case(cmd))))
        assertion.reference_equal(rec.received, cmd)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class command_ragent_test
    Private NotInheritable Class test_case
        Public ReadOnly value As Int32

        Public Sub New(ByVal value As Int32)
            Me.value = value
        End Sub

        Public Shared Narrowing Operator CType(ByVal this As command) As test_case
            If this Is Nothing Then
                Return Nothing
            End If
            Dim v As Int32 = 0
            If this.parameter(osi.service.iosys.constants.remote.parameters.bytes, v) Then
                Return New test_case(v)
            End If
            Return Nothing
        End Operator
    End Class

    <test>
    Private Shared Sub push_returns_false_when_case_is_nothing_and_delivers_valid_cases()
        Dim ra As New command_ragent(Of test_case)()
        Dim delivered As New vector(Of test_case)()
        AddHandler ra.deliver, Sub(ByVal c As test_case, ByRef failed As Boolean)
                                   delivered.emplace_back(c)
                               End Sub

        assertion.is_false(ra.push(Nothing))
        assertion.is_false(ra.push(command.[New]().attach(SByte.MaxValue)))
        assertion.is_false(ra.push(command.[New]().attach(osi.service.iosys.constants.remote.action.push)))
        assertion.is_true(delivered.empty())

        Dim valid As command = command.[New]().
                                   attach(osi.service.iosys.constants.remote.action.push).
                                   attach(osi.service.iosys.constants.remote.parameters.bytes, 123)
        assertion.is_true(ra.push(valid))
        assertion.equal(delivered.size(), uint32_1)
        assertion.equal(delivered(0).value, 123)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class receivers_test
    Private NotInheritable Class reentrant_receiver
        Implements ireceiver(Of String)

        Public ReadOnly received As New vector(Of String)()
        Private ReadOnly owner As receivers(Of String)
        Private ReadOnly next_receiver As ireceiver(Of String)

        Public Sub New(ByVal owner As receivers(Of String), ByVal next_receiver As ireceiver(Of String))
            Me.owner = owner
            Me.next_receiver = next_receiver
        End Sub

        Public Function receive(ByVal c As String) As event_comb Implements ireceiver(Of String).receive
            received.emplace_back(c)
            assertion.is_true(owner.ignore(Me))
            If Not next_receiver Is Nothing Then
                assertion.is_true(owner.notice(next_receiver))
            End If
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class collecting_receiver
        Implements ireceiver(Of String)

        Public ReadOnly received As New vector(Of String)()

        Public Function receive(ByVal c As String) As event_comb Implements ireceiver(Of String).receive
            received.emplace_back(c)
            Return event_comb.succeeded()
        End Function
    End Class

    <test>
    Private Shared Sub ignore_and_notice_inside_receive_do_not_deadlock()
        Dim rs As New receivers(Of String)()
        Dim second As New collecting_receiver()
        Dim first As New reentrant_receiver(rs, second)
        assertion.is_true(rs.notice(first))

        assertion.is_true(async_sync(rs.send("first"), seconds_to_milliseconds(5)))
        assertion.equal(first.received, vector.of("first"))
        assertion.is_true(second.received.empty())
        assertion.is_false(rs.ignore(first))

        assertion.is_true(async_sync(rs.send("second"), seconds_to_milliseconds(5)))
        assertion.equal(first.received, vector.of("first"))
        assertion.equal(second.received, vector.of("second"))
        assertion.is_true(rs.ignore(second))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class receivers_cancel_test
    Private NotInheritable Class blocking_receiver
        Implements ireceiver(Of String)

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function receive(ByVal c As String) As event_comb Implements ireceiver(Of String).receive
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
    End Class

    <test>
    Private Shared Sub send_forwards_cancel_and_timeout_to_all_receivers()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim r1 As New blocking_receiver()
            Dim r2 As New blocking_receiver()
            Dim rs As New receivers(Of String)()
            assertion.is_true(rs.notice(r1))
            assertion.is_true(rs.notice(r2))
            Dim ec As event_comb = rs.send("hello")
            Try
                assert_begin(ec)
                assertion.is_true(r1.started.wait(2000))
                assertion.is_true(r2.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+r1.inner_ec).pending() AndAlso (+r2.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+r1.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+r1.inner_ec).end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+r2.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+r2.inner_ec).end_result())
                End If
            Finally
                r1.gate.mark()
                r2.gate.mark()
                If Not (+r1.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+r1.inner_ec).end(), 1, 2000)
                End If
                If Not (+r2.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+r2.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class command_rreceiver_cancel_test
    Private NotInheritable Class test_case
        Public ReadOnly cmd As command

        Public Sub New(ByVal cmd As command)
            Me.cmd = cmd
        End Sub

        Public Shared Narrowing Operator CType(ByVal this As test_case) As command
            If this Is Nothing Then
                Return Nothing
            End If
            Return this.cmd
        End Operator
    End Class

    Private NotInheritable Class blocking_command_rreceiver
        Inherits command_rreceiver(Of test_case)

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Protected Overrides Function receive(ByVal i As command) As event_comb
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
    End Class

    <test>
    Private Shared Sub receive_forwards_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim rec As New blocking_command_rreceiver()
            Dim ec As event_comb = rec.receive(New test_case(command.[New]()))
            Try
                assert_begin(ec)
                assertion.is_true(rec.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+rec.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+rec.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+rec.inner_ec).end_result())
                End If
            Finally
                rec.gate.mark()
                If Not (+rec.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+rec.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class bytes_rreceiver_cancel_test
    Private NotInheritable Class test_case
        Public ReadOnly cmd As command

        Public Sub New(ByVal cmd As command)
            Me.cmd = cmd
        End Sub

        Public Shared Narrowing Operator CType(ByVal this As test_case) As command
            If this Is Nothing Then
                Return Nothing
            End If
            Return this.cmd
        End Operator
    End Class

    <test>
    Private Shared Sub receive_forwards_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim started As New signal_event()
            Dim gate As New signal_event()
            Dim inner_ec As New ref(Of event_comb)()
            Dim rec As New bytes_rreceiver(Of test_case)(
                Function(ByVal b() As Byte) As event_comb
                    Dim ie As New event_comb(Function() As Boolean
                                                 started.mark()
                                                 Return waitfor(gate) AndAlso goto_next()
                                             End Function,
                                             Function() As Boolean
                                                 Return goto_end()
                                             End Function)
                    inner_ec.set(ie)
                    Return ie
                End Function)
            Dim ec As event_comb = rec.receive(New test_case(command.[New]()))
            Try
                assert_begin(ec)
                assertion.is_true(started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+inner_ec).end_result())
                End If
            Finally
                gate.mark()
                If Not (+inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
