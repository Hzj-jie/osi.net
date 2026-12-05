
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.root.utils
Imports osi.service.transmitter

<test>
Public NotInheritable Class complete_io_bounds_test
    <test>
    Private Shared Sub overflow_offset_and_count_returns_false()
        Dim called As Boolean = False
        Dim ec As event_comb = complete_io(New Byte() {1, 2},
                                           uint32_1,
                                           max_uint32,
                                           Function(ByVal b() As Byte,
                                                    ByVal o As UInt32,
                                                    ByVal c As UInt32,
                                                    ByVal r As ref(Of UInt32)) As event_comb
                                               called = True
                                               Return Nothing
                                           End Function)
        assertion.is_false(async_sync(ec))
        assertion.is_false(called)
    End Sub

    <test>
    Private Shared Sub until_pending_read_failure_leaves_result_unchanged()
        Dim result As New ref(Of UInt64)(10UL)
        Dim write_called As Boolean = False
        Dim ec As event_comb = until_pending(
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                Return New event_comb(Function() As Boolean
                                          eva(p, uint32_0)
                                          Return False
                                      End Function)
            End Function,
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32) As event_comb
                write_called = True
                Return event_comb.succeeded()
            End Function,
            16UI,
            result)
        assertion.is_false(async_sync(ec))
        assertion.is_false(write_called)
        assertion.equal(+result, 10UL)
    End Sub

    <test>
    Private Shared Sub until_pending_write_failure_does_not_count_failed_bytes()
        Dim result As New ref(Of UInt64)(0UL)
        Dim step_index As Int32 = 0
        Dim ec As event_comb = until_pending(
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                Return sync_async(Sub()
                                      step_index += 1
                                      eva(p, If(step_index = 1, 4UI, 5UI))
                                  End Sub)
            End Function,
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32) As event_comb
                If step_index = 1 Then
                    Return event_comb.succeeded()
                End If
                Return event_comb.failed()
            End Function,
            16UI,
            result)
        assertion.is_false(async_sync(ec))
        assertion.equal(step_index, 2)
        assertion.equal(+result, 4UL)
    End Sub

    <test>
    Private Shared Sub partial_io_failure_or_null_after_partial_success_returns_false()
        Dim buf() As Byte = {1, 2, 3, 4}
        Dim calls As Int32 = 0
        Dim ec1 As event_comb = complete_io(
            buf,
            0UI,
            4UI,
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                calls += 1
                If calls = 1 Then
                    assertion.equal(o, 0UI)
                    assertion.equal(c, 4UI)
                    Return sync_async(Sub()
                                          eva(p, 2UI)
                                      End Sub)
                End If
                assertion.equal(o, 2UI)
                assertion.equal(c, 2UI)
                Return event_comb.failed()
            End Function)
        assertion.is_false(async_sync(ec1))
        assertion.equal(calls, 2)

        calls = 0
        Dim ec2 As event_comb = complete_io(
            buf,
            0UI,
            4UI,
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                calls += 1
                If calls = 1 Then
                    Return sync_async(Sub()
                                          eva(p, 2UI)
                                      End Sub)
                End If
                Return Nothing
            End Function)
        assertion.is_false(async_sync(ec2))
        assertion.equal(calls, 2)

        calls = 0
        Dim ec3 As event_comb = complete_io(
            buf,
            0UI,
            4UI,
            Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                calls += 1
                Return sync_async(Sub()
                                      eva(p, 2UI)
                                  End Sub)
            End Function)
        assertion.is_true(async_sync(ec3))
        assertion.equal(calls, 2)
    End Sub

    Private Shared Function blocking_ec(ByVal started As osi.root.event.signal_event,
                                        ByVal gate As osi.root.event.signal_event) As event_comb
        Return New event_comb(Function() As Boolean
                                  started.mark()
                                  Return waitfor(gate) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return goto_end()
                              End Function)
    End Function

    Private Shared Sub trigger_and_assert(ByVal outer As event_comb,
                                          ByVal started As osi.root.event.signal_event,
                                          ByVal inner As ref(Of event_comb),
                                          ByVal use_timeout As Boolean)
        assert_begin(outer)
        assertion.is_true(started.wait(2000))
        assertion.is_true(sleep_wait_until(Function() Not (+inner) Is Nothing AndAlso (+inner).pending(), 1, 2000))
        If use_timeout Then
            outer.cancellation_control.timeout(30)
        Else
            outer.cancel()
        End If
        assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
        assertion.is_false(outer.end_result())
        assertion.is_true(sleep_wait_until(Function() (+inner).end(), 1, 2000))
        assertion.is_false((+inner).end_result())
    End Sub

    <test>
    Private Shared Sub cancel_and_timeout_propagate_to_active_io()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            ' 1. until_pending cancelled during read preserves accumulated result.
            Dim g1 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim read_calls As Int32 = 0
                Dim write_calls As Int32 = 0
                Dim total As New ref(Of UInt64)(10UL)
                Dim outer As event_comb = until_pending(
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                        read_calls += 1
                        If read_calls = 1 Then
                            Return sync_async(Sub()
                                                  eva(p, 2UI)
                                              End Sub)
                        End If
                        Dim ec As event_comb = blocking_ec(started, g1)
                        inner.set(ec)
                        Return ec
                    End Function,
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32) As event_comb
                        write_calls += 1
                        Return event_comb.succeeded()
                    End Function,
                    4UI,
                    total)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+total, 12UL)
                assertion.equal(write_calls, 1)
            Finally
                g1.mark()
            End Try

            ' 2. until_pending cancelled during write leaves result unchanged.
            Dim g2 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim total As New ref(Of UInt64)(10UL)
                Dim outer As event_comb = until_pending(
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                        Return sync_async(Sub()
                                              eva(p, 2UI)
                                          End Sub)
                    End Function,
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g2)
                        inner.set(ec)
                        Return ec
                    End Function,
                    4UI,
                    total)
                trigger_and_assert(outer, started, inner, use_timeout)
                assertion.equal(+total, 10UL)
            Finally
                g2.mark()
            End Try

            ' 3. complete_io(r, w, count, buff_size) cancelled during read and during write.
            Dim g3 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = complete_io(
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g3)
                        inner.set(ec)
                        Return ec
                    End Function,
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32) As event_comb
                        Return event_comb.succeeded()
                    End Function,
                    8UL,
                    4UI)
                trigger_and_assert(outer, started, inner, use_timeout)
            Finally
                g3.mark()
            End Try

            Dim g4 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = complete_io(
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                        Return sync_async(Sub()
                                              eva(p, 2UI)
                                          End Sub)
                    End Function,
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g4)
                        inner.set(ec)
                        Return ec
                    End Function,
                    8UL,
                    4UI)
                trigger_and_assert(outer, started, inner, use_timeout)
            Finally
                g4.mark()
            End Try

            ' 4. complete_io(r, w) packet pump cancelled during read and during write.
            Dim g5 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = complete_io(
                    Function(ByVal p As ref(Of Byte())) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g5)
                        inner.set(ec)
                        Return ec
                    End Function,
                    Function(ByVal b() As Byte) As event_comb
                        Return event_comb.succeeded()
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
            Finally
                g5.mark()
            End Try

            Dim g6 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = complete_io(
                    Function(ByVal p As ref(Of Byte())) As event_comb
                        Return sync_async(Sub()
                                              eva(p, New Byte() {1, 2})
                                          End Sub)
                    End Function,
                    Function(ByVal b() As Byte) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g6)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
            Finally
                g6.mark()
            End Try

            ' 5. complete_io(buff, offset, count, partial_io) (4-arg).
            Dim g7 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = complete_io(
                    New Byte(7) {},
                    0UI,
                    8UI,
                    Function(ByVal b() As Byte, ByVal o As UInt32, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g7)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
            Finally
                g7.mark()
            End Try

            ' 6. complete_io(buff, offset, count, partial_io_3) (3-arg).
            Dim g8 As New osi.root.event.signal_event()
            Try
                Dim started As New osi.root.event.signal_event()
                Dim inner As New ref(Of event_comb)()
                Dim outer As event_comb = complete_io(
                    New Byte(7) {},
                    0UI,
                    8UI,
                    Function(ByVal b() As Byte, ByVal c As UInt32, ByVal p As ref(Of UInt32)) As event_comb
                        Dim ec As event_comb = blocking_ec(started, g8)
                        inner.set(ec)
                        Return ec
                    End Function)
                trigger_and_assert(outer, started, inner, use_timeout)
            Finally
                g8.mark()
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class complete_io_test
    Inherits complete_io_test(Of mock_flow_dev)

    Protected NotOverridable Overrides Function create_send_flow(ByVal send_size As UInt32) As mock_flow_dev
        Return New mock_flow_dev(send_size, True, False)
    End Function

    Protected NotOverridable Overrides Function create_receive_flow(ByVal buff() As Byte) As mock_flow_dev
        Return New mock_flow_dev(buff, uint32_0, True, False)
    End Function

    Protected NotOverridable Overrides Function send_consistent(ByVal flow_dev As mock_flow_dev,
                                                                ByVal buff() As Byte) As Boolean
        assert(Not flow_dev Is Nothing)
        Return flow_dev.send_consistent(buff)
    End Function

    Protected NotOverridable Overrides Function receive_consistent(ByVal flow_dev As mock_flow_dev,
                                                                   ByVal buff() As Byte) As Boolean
        assert(Not flow_dev Is Nothing)
        Return flow_dev.receive_consistent(buff)
    End Function
End Class

Public MustInherit Class complete_io_test(Of T As flow)
    Inherits [case]

    Protected MustOverride Function create_send_flow(ByVal send_size As UInt32) As T
    Protected MustOverride Function create_receive_flow(ByVal buff() As Byte) As T
    Protected MustOverride Function send_consistent(ByVal flow_dev As T, ByVal buff() As Byte) As Boolean
    Protected MustOverride Function receive_consistent(ByVal flow_dev As T, ByVal buff() As Byte) As Boolean

    Private Function send_case() As Boolean
        Const send_size As Int32 = 65536 * 128
        Dim f As T = create_send_flow(send_size)
        Dim buff() As Byte = Nothing
        buff = next_bytes(send_size)
        assertion.is_true(async_sync(cast(Of flow)(f).send(buff)))
        assertion.is_true(send_consistent(f, buff))
        Return True
    End Function

    Private Function receive_case() As Boolean
        Const receive_size As Int32 = 65536 * 128
        Dim buff() As Byte = Nothing
        buff = next_bytes(receive_size)
        Dim f As T = create_receive_flow(buff)
        Dim buff2() As Byte = Nothing
        ReDim buff2(receive_size - 1)
        assertion.is_true(async_sync(cast(Of flow)(f).receive(buff2)))
        assertion.is_true(receive_consistent(f, buff2))
        assertion.equal(memcmp(buff, buff2), 0)
        Return True
    End Function

    Public NotOverridable Overrides Function run() As Boolean
        Using scoped.atomic_bool(suppress.pending_io_punishment)
            Return send_case() AndAlso
                   receive_case()
        End Using
    End Function
End Class
