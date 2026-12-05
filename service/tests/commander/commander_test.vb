
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander
Imports osi.service.transmitter

' TODO: Enable udp test
Public Class commander_test
    Inherits commander_case(Of _true, _true, _true, _false, _NPOS)
End Class

<test>
Public NotInheritable Class herald_dev_T_adapter_cancel_test
    Public NotInheritable Class cmd_box
        Public ReadOnly c As command

        Public Sub New(ByVal c As command)
            Me.c = c
        End Sub

        Public Shared Widening Operator CType(ByVal c As command) As cmd_box
            If c Is Nothing Then
                Return Nothing
            End If
            Return New cmd_box(c)
        End Operator

        Public Shared Widening Operator CType(ByVal b As cmd_box) As command
            If b Is Nothing Then
                Return Nothing
            End If
            Return b.c
        End Operator
    End Class

    <type_attribute()>
    Private NotInheritable Class blocking_dev_T
        Implements dev_T(Of cmd_box)

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public payload As cmd_box
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Private Function make_ec(ByVal mutate As System.Action) As event_comb
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not s Is Nothing Then
                                               s.mark()
                                           End If
                                           If Not g Is Nothing Then
                                               Return waitfor(g) AndAlso goto_next()
                                           End If
                                           Return goto_next()
                                       End Function,
                                       Function() As Boolean
                                           If Not mutate Is Nothing Then
                                               mutate()
                                           End If
                                           If Not d Is Nothing Then
                                               d.mark()
                                           End If
                                           Return goto_end()
                                       End Function)
            inner_ec.set(leaf)
            If wrap_nested Then
                Return New event_comb(Function() As Boolean
                                          Return waitfor(leaf) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return leaf.end_result() AndAlso goto_end()
                                      End Function)
            End If
            Return leaf
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean), ByVal timeout_ms As Int64) As event_comb Implements dev_T(Of cmd_box).sense
            Return event_comb.succeeded()
        End Function

        Public Function send(ByVal i As cmd_box) As event_comb Implements dev_T(Of cmd_box).send
            Return make_ec(Nothing)
        End Function

        Public Function receive(ByVal o As ref(Of cmd_box)) As event_comb Implements dev_T(Of cmd_box).receive
            Dim v As cmd_box = payload
            Return make_ec(Sub() eva(o, v))
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class blocking_herald
        Implements herald

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public payload As command
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Private Function make_ec(ByVal mutate As System.Action) As event_comb
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not s Is Nothing Then
                                               s.mark()
                                           End If
                                           If Not g Is Nothing Then
                                               Return waitfor(g) AndAlso goto_next()
                                           End If
                                           Return goto_next()
                                       End Function,
                                       Function() As Boolean
                                           If Not mutate Is Nothing Then
                                               mutate()
                                           End If
                                           If Not d Is Nothing Then
                                               d.mark()
                                           End If
                                           Return goto_end()
                                       End Function)
            inner_ec.set(leaf)
            If wrap_nested Then
                Return New event_comb(Function() As Boolean
                                          Return waitfor(leaf) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return leaf.end_result() AndAlso goto_end()
                                      End Function)
            End If
            Return leaf
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean), ByVal timeout_ms As Int64) As event_comb Implements herald.sense
            Return event_comb.succeeded()
        End Function

        Public Function send(ByVal i As command) As event_comb Implements herald.send
            Return make_ec(Nothing)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements herald.receive
            Dim v As command = payload
            Return make_ec(Sub() eva(o, v))
        End Function
    End Class

    Private Shared Sub verify_cancel(ByVal setup As System.Action(Of signal_event, signal_event, signal_event, Boolean),
                                     ByVal inner_ec As ref(Of event_comb),
                                     ByVal invoke As Func(Of event_comb),
                                     ByVal assert_after As System.Action)
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each nested As Boolean In New Boolean() {False, True}
                Dim s As New signal_event()
                Dim g As New signal_event()
                Dim d As New signal_event()
                inner_ec.clear()
                setup(s, g, d, nested)
                Dim ec As event_comb = invoke()
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(2000))
                    If Not nested Then
                        assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                    End If
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                    If Not nested Then
                        If assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)) Then
                            assertion.is_false((+inner_ec).end_result())
                        End If
                    End If
                Finally
                    g.mark()
                    If nested Then
                        assertion.is_true(d.wait(5000))
                        sleep(20)
                    ElseIf Not (+inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                    End If
                End Try
                assert_after()
            Next
        Next
    End Sub

    <test>
    Private Shared Sub dev_T_and_herald_adapters_forward_cancel_and_timeout()
        Dim sample_cmd As New command()
        Dim sample_box As New cmd_box(sample_cmd)

        Dim bd As New blocking_dev_T()
        bd.payload = sample_box
        Dim d_to_h As New dev_T_herald_adapter(Of cmd_box)(bd)
        Dim sentinel_cmd As New command()
        Dim recv_cmd As New ref(Of command)(sentinel_cmd)
        verify_cancel(Sub(s, g, d, nested)
                          bd.started = s
                          bd.gate = g
                          bd.done = d
                          bd.wrap_nested = nested
                      End Sub,
                      bd.inner_ec,
                      Function() d_to_h.send(sample_cmd),
                      Sub()
                      End Sub)
        verify_cancel(Sub(s, g, d, nested)
                          bd.started = s
                          bd.gate = g
                          bd.done = d
                          bd.wrap_nested = nested
                          recv_cmd.set(sentinel_cmd)
                      End Sub,
                      bd.inner_ec,
                      Function() d_to_h.receive(recv_cmd),
                      Sub() assertion.reference_equal(+recv_cmd, sentinel_cmd))
        bd.started = Nothing
        bd.gate = Nothing
        bd.done = Nothing
        bd.wrap_nested = False
        assertion.is_true(async_sync(d_to_h.send(sample_cmd)))
        assertion.is_true(async_sync(d_to_h.receive(recv_cmd)))
        assertion.reference_equal(+recv_cmd, sample_cmd)

        Dim bh As New blocking_herald()
        bh.payload = sample_cmd
        Dim h_to_d As New herald_dev_T_adapter(Of cmd_box)(bh)
        Dim sentinel_box As New cmd_box(sentinel_cmd)
        Dim recv_box As New ref(Of cmd_box)(sentinel_box)
        verify_cancel(Sub(s, g, d, nested)
                          bh.started = s
                          bh.gate = g
                          bh.done = d
                          bh.wrap_nested = nested
                      End Sub,
                      bh.inner_ec,
                      Function() h_to_d.send(sample_box),
                      Sub()
                      End Sub)
        verify_cancel(Sub(s, g, d, nested)
                          bh.started = s
                          bh.gate = g
                          bh.done = d
                          bh.wrap_nested = nested
                          recv_box.set(sentinel_box)
                      End Sub,
                      bh.inner_ec,
                      Function() h_to_d.receive(recv_box),
                      Sub() assertion.reference_equal(+recv_box, sentinel_box))
        bh.started = Nothing
        bh.gate = Nothing
        bh.done = Nothing
        bh.wrap_nested = False
        assertion.is_true(async_sync(h_to_d.send(sample_box)))
        assertion.is_true(async_sync(h_to_d.receive(recv_box)))
        assertion.reference_equal((+recv_box).c, sample_cmd)

        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
