
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander
Imports osi.service.device
Imports osi.service.transmitter
Imports constants = osi.service.commander.constants

<test>
Public NotInheritable Class iquestioner_test
    Private NotInheritable Class stub_questioner
        Inherits iquestioner(Of _true)

        Public ReadOnly normal_calls As New atomic_int()
        Public ReadOnly ping_calls As New atomic_int()
        Public ReadOnly allow_ping As New atomic_int(1)
        Public succeed_normal As Boolean = True
        Public return_null_normal As Boolean = False

        Protected Overrides Function communicate(ByVal request As command,
                                                 ByVal response As ref(Of command)) As event_comb
            If Not request Is Nothing AndAlso request.action_is(constants.action.ping) Then
                Return New event_comb(Function() As Boolean
                                          ping_calls.increment()
                                          Return waitfor(Function() (+allow_ping) <> 0) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assert(Not response Is Nothing)
                                          response.set(command.[New](constants.response.success))
                                          Return goto_end()
                                      End Function)
            End If
            If return_null_normal Then
                normal_calls.increment()
                Return Nothing
            End If
            Return New event_comb(Function() As Boolean
                                      normal_calls.increment()
                                      If Not succeed_normal Then
                                          Return False
                                      End If
                                      assert(Not response Is Nothing)
                                      response.set(command.[New](constants.response.success))
                                      Return goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub interleaved_failures_do_not_trip_auto_ping()
        Dim q As New stub_questioner()
        Dim failures_per_round As Int32 = constants.last_error_count \ 2
        assert(failures_per_round > 0 AndAlso failures_per_round < constants.last_error_count)
        Dim rounds As Int32 = 4
        assert(failures_per_round * rounds > constants.last_error_count)

        For round As Int32 = 0 To rounds - 1
            q.succeed_normal = False
            For i As Int32 = 0 To failures_per_round - 1
                Dim resp As New ref(Of command)()
                assertion.is_false(async_sync(q(New command(), resp)))
            Next

            q.succeed_normal = True
            Dim ok_resp As New ref(Of command)()
            assertion.is_true(async_sync(q(New command(), ok_resp)))
            assertion.is_not_null(+ok_resp)
            assertion.is_true((+ok_resp).action_is(constants.response.success))
        Next

        assertion.equal(+q.ping_calls, 0)
        assertion.equal(+q.normal_calls, (failures_per_round + 1) * rounds)
    End Sub

    <test>
    Private Shared Sub consecutive_failures_trip_auto_ping_and_recover()
        Dim q As New stub_questioner()
        q.allow_ping.set(0)
        q.succeed_normal = False

        For i As Int32 = 0 To constants.last_error_count - 1
            Dim resp As New ref(Of command)()
            assertion.is_false(async_sync(q(New command(), resp)))
        Next

        assertion.is_true(timeslice_sleep_wait_until(Function() (+q.ping_calls) = 1,
                                                     seconds_to_milliseconds(5)))

        q.succeed_normal = True
        Dim rejected_resp As New ref(Of command)()
        assertion.is_false(async_sync(q(New command(), rejected_resp)))
        assertion.equal(+q.normal_calls, constants.last_error_count)

        q.allow_ping.set(1)
        Dim recovered_resp As New ref(Of command)()
        assertion.is_true(timeslice_sleep_wait_until(Function() async_sync(q(New command(), recovered_resp)),
                                                     seconds_to_milliseconds(5)))
        assertion.is_not_null(+recovered_resp)
        assertion.is_true((+recovered_resp).action_is(constants.response.success))
        assertion.equal(+q.ping_calls, 1)
    End Sub

    <test>
    Private Shared Sub consecutive_null_communicate_trips_auto_ping_and_recovers()
        Dim q As New stub_questioner()
        q.allow_ping.set(0)
        q.return_null_normal = True

        For i As Int32 = 0 To constants.last_error_count - 1
            Dim resp As New ref(Of command)()
            assertion.is_false(async_sync(q(New command(), resp)))
        Next

        assertion.is_true(sleep_wait_until(Function() (+q.ping_calls) = 1,
                                           1,
                                           seconds_to_milliseconds(5)))

        q.return_null_normal = False
        q.succeed_normal = True
        Dim rejected_resp As New ref(Of command)()
        assertion.is_false(async_sync(q(New command(), rejected_resp)))
        assertion.equal(+q.normal_calls, constants.last_error_count)

        q.allow_ping.set(1)
        Dim recovered_resp As New ref(Of command)()
        assertion.is_true(sleep_wait_until(Function() async_sync(q(New command(), recovered_resp)),
                                           1,
                                           seconds_to_milliseconds(5)))
        assertion.is_not_null(+recovered_resp)
        assertion.is_true((+recovered_resp).action_is(constants.response.success))
        assertion.equal(+q.ping_calls, 1)
    End Sub

    <type_attribute()>
    Private NotInheritable Class static_response_herald
        Implements herald

        Shared Sub New()
            type_attribute.of(Of static_response_herald)().set(
                trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            Return event_comb.succeeded()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  eva(pending, True)
                              End Sub)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            Return sync_async(Sub()
                                  eva(o, command.[New](constants.response.success))
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub creator_questioner_handles_null_and_valid_herald_and_device()
        Dim null_herald_q As New creator_questioner(Of _false)(
            Function() As herald
                Return Nothing
            End Function,
            seconds_to_milliseconds(5))
        Dim resp As New ref(Of command)()
        assertion.is_false(async_sync(null_herald_q(New command(), resp)))
        assertion.is_null(+resp)

        Dim null_device_q As New creator_questioner(Of _false)(
            Function() As idevice(Of herald)
                Return Nothing
            End Function,
            seconds_to_milliseconds(5))
        assertion.is_false(async_sync(null_device_q(New command(), resp)))
        assertion.is_null(+resp)

        Dim h As New static_response_herald()
        Dim valid_herald_q As New creator_questioner(Of _false)(
            Function() As herald
                Return h
            End Function,
            seconds_to_milliseconds(5))
        assertion.is_true(async_sync(valid_herald_q(New command(), resp)))
        assertion.is_not_null(+resp)
        assertion.is_true((+resp).action_is(constants.response.success))

        resp.clear()
        Dim valid_device_q As New creator_questioner(Of _false)(
            Function() As idevice(Of herald)
                Return New delegate_device(Of herald)(h)
            End Function,
            seconds_to_milliseconds(5))
        assertion.is_true(async_sync(valid_device_q(New command(), resp)))
        assertion.is_not_null(+resp)
        assertion.is_true((+resp).action_is(constants.response.success))
    End Sub

    Private NotInheritable Class staging_questioner
        Inherits iquestioner(Of _false)

        Private ReadOnly handler As Func(Of command, ref(Of command), event_comb)

        Public Sub New(ByVal handler As Func(Of command, ref(Of command), event_comb))
            Me.handler = handler
        End Sub

        Protected Overrides Function communicate(ByVal request As command,
                                                 ByVal response As ref(Of command)) As event_comb
            Return handler(request, response)
        End Function
    End Class

    <test>
    Private Shared Sub question_stages_response_and_preserves_sentinel_on_failure_and_timeout()
        Dim ok_cmd As command = command.[New](constants.response.success)
        Dim ok_q As New staging_questioner(
            Function(ByVal req As command, ByVal r As ref(Of command)) As event_comb
                Return sync_async(Function() As Boolean
                                      r.set(ok_cmd)
                                      Return True
                                  End Function)
            End Function)
        Dim resp As New ref(Of command)()
        assertion.is_true(async_sync(ok_q(New command(), resp)))
        assertion.reference_equal(+resp, ok_cmd)
        assertion.is_true(async_sync(ok_q(New command(), DirectCast(Nothing, ref(Of command)))))

        Dim sentinel As command = command.[New](constants.response.failure)
        Dim fail_q As New staging_questioner(
            Function(ByVal req As command, ByVal r As ref(Of command)) As event_comb
                Return sync_async(Function() As Boolean
                                      r.set(command.[New](constants.response.success))
                                      Return False
                                  End Function)
            End Function)
        resp.set(sentinel)
        assertion.is_false(async_sync(fail_q(New command(), resp)))
        assertion.reference_equal(+resp, sentinel)
        assertion.is_false(async_sync(fail_q(New command(), DirectCast(Nothing, ref(Of command)))))

        Dim started As New signal_event()
        Dim gate As New signal_event()
        Dim inner_ec As event_comb = Nothing
        Dim late_q As New staging_questioner(
            Function(ByVal req As command, ByVal r As ref(Of command)) As event_comb
                inner_ec = New event_comb(Function() As Boolean
                                              started.mark()
                                              Return waitfor(gate) AndAlso goto_next()
                                          End Function,
                                          Function() As Boolean
                                              r.set(command.[New](constants.response.success))
                                              Return goto_end()
                                          End Function)
                Return inner_ec
            End Function)
        Try
            resp.set(sentinel)
            Dim ec As event_comb = late_q(New command(), resp)
            assert_begin(ec)
            assertion.is_true(started.wait(seconds_to_milliseconds(10)))
            ec.cancellation_control.timeout(50)
            If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(10))) Then
                assertion.is_false(ec.end_result())
            End If
            assertion.reference_equal(+resp, sentinel)
            gate.mark()
            assertion.is_true(sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(10)))
            assertion.reference_equal(+resp, sentinel)
        Finally
            gate.mark()
            If Not inner_ec Is Nothing Then
                sleep_wait_until(Function() inner_ec.end(), 1, seconds_to_milliseconds(5))
            End If
        End Try
    End Sub

    <type_attribute()>
    Private NotInheritable Class pool_test_herald
        Implements herald

        Shared Sub New()
            type_attribute.of(Of pool_test_herald)().set(trait.[New]().
                with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public fail_send As Boolean
        Public throw_send As Boolean
        Public return_null_send As Boolean
        Public reply As command

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            If throw_send Then
                Throw New InvalidOperationException("injected_pool_herald_error")
            End If
            If return_null_send Then
                Return Nothing
            End If
            If fail_send Then
                Return event_comb.failed()
            End If
            Return event_comb.succeeded()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  pending.set(True)
                              End Sub)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim r As command = reply
            Return New event_comb(Function() As Boolean
                                      If Not s Is Nothing Then
                                          s.mark()
                                      End If
                                      If Not g Is Nothing Then
                                          Return waitfor(g) AndAlso goto_next()
                                      End If
                                      Return goto_next()
                                  End Function,
                                  Function() As Boolean
                                      o.set(r)
                                      If Not d Is Nothing Then
                                          d.mark()
                                      End If
                                      Return goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub pool_questioner_releases_device_and_stages_response_on_cancel_and_failure()
        Dim h As New pool_test_herald()
        Dim pool As delay_generate_device_pool(Of herald) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As herald
                                                                               Return h
                                                                           End Function),
                                             1UI,
                                             guid_str())
        Dim q As New pool_questioner(Of _false)(pool, seconds_to_milliseconds(5))
        Dim sentinel As command = command.[New](constants.response.failure)
        Dim ok_cmd As command = command.[New](constants.response.success)
        Dim resp As New ref(Of command)()
        Try
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim s As New signal_event()
                Dim g As New signal_event()
                Dim d As New signal_event()
                h.started = s
                h.gate = g
                h.done = d
                h.reply = ok_cmd
                resp.set(sentinel)
                Dim ec As event_comb = q(New command(), resp)
                Try
                    assert_begin(ec)
                    assertion.is_true(s.wait(seconds_to_milliseconds(5)))
                    assertion.equal(pool.free_count(), 0UI)
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                    assertion.is_false(ec.end_result())
                    assertion.equal(pool.free_count(), 0UI)
                    assertion.reference_equal(+resp, sentinel)
                Finally
                    g.mark()
                    assertion.is_true(d.wait(seconds_to_milliseconds(5)))
                End Try
                assertion.is_true(sleep_wait_until(Function() pool.free_count() = 1UI, 1, seconds_to_milliseconds(5)))
                assertion.reference_equal(+resp, sentinel)
            Next

            h.started = Nothing
            h.gate = Nothing
            h.done = Nothing
            h.fail_send = True
            resp.set(sentinel)
            assertion.is_false(async_sync(q(New command(), resp)))
            assertion.equal(pool.free_count(), 1UI)
            assertion.reference_equal(+resp, sentinel)

            h.fail_send = False
            h.return_null_send = True
            resp.set(sentinel)
            assertion.is_false(async_sync(q(New command(), resp)))
            assertion.equal(pool.free_count(), 1UI)
            assertion.reference_equal(+resp, sentinel)

            h.return_null_send = False
            h.throw_send = True
            resp.set(sentinel)
            assertion.is_false(async_sync(q(New command(), resp)))
            assertion.equal(pool.free_count(), 1UI)
            assertion.reference_equal(+resp, sentinel)

            h.throw_send = False
            h.reply = ok_cmd
            resp.set(sentinel)
            assertion.is_true(async_sync(q(New command(), resp)))
            assertion.equal(pool.free_count(), 1UI)
            assertion.reference_equal(+resp, ok_cmd)
            assertion.is_true(async_sync(q(New command(), DirectCast(Nothing, ref(Of command)))))
            assertion.equal(pool.free_count(), 1UI)
        Finally
            pool.close()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class question_redirect_cancel_test
    Private NotInheritable Class blocking_iquestioner
        Implements iquestioner

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Default Public ReadOnly Property question(ByVal request As command,
                                                  ByVal response As ref(Of command)) As event_comb _
                                                 Implements iquestioner.question
            Get
                Dim ie As New event_comb(Function() As Boolean
                                             started.mark()
                                             Return waitfor(gate) AndAlso goto_next()
                                         End Function,
                                         Function() As Boolean
                                             eva(response, command.[New](constants.response.success))
                                             Return goto_end()
                                         End Function)
                inner_ec.set(ie)
                Return ie
            End Get
        End Property

        Default Public ReadOnly Property question(ByVal request() As Byte,
                                                  ByVal response As ref(Of Byte())) As event_comb _
                                                 Implements iquestioner.question
            Get
                Return _iquestioner.question_redirect(Me, request, response)
            End Get
        End Property

        Default Public ReadOnly Property question(ByVal request As command,
                                                  ByVal response As Func(Of command, Boolean)) As event_comb _
                                                 Implements iquestioner.question
            Get
                Return _iquestioner.question_redirect(Me, request, response)
            End Get
        End Property

        Default Public ReadOnly Property question(ByVal request As command,
                                                  ByVal response As Func(Of Boolean)) As event_comb _
                                                 Implements iquestioner.question
            Get
                Return _iquestioner.question_redirect(Me, request, response)
            End Get
        End Property

        Default Public ReadOnly Property question(ByVal request As command) As event_comb _
                                                 Implements iquestioner.question
            Get
                Return _iquestioner.question_redirect(Me, request)
            End Get
        End Property
    End Class

    <test>
    Private Shared Sub question_redirect_overloads_forward_cancel_and_timeout_and_preserve_sentinels()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For mode As Int32 = 0 To 3
                Dim q As New blocking_iquestioner()
                Dim sentinel() As Byte = {7, 8, 9}
                Dim bytes_resp As New ref(Of Byte())(sentinel)
                Dim cb_called As Boolean = False
                Dim ec As event_comb = Nothing
                If mode = 0 Then
                    ec = q(New Byte() {1, 2}, bytes_resp)
                ElseIf mode = 1 Then
                    ec = q(New command(), Function(ByVal c As command) As Boolean
                                              cb_called = True
                                              Return True
                                          End Function)
                ElseIf mode = 2 Then
                    ec = q(New command(), Function() As Boolean
                                              cb_called = True
                                              Return True
                                          End Function)
                Else
                    ec = q(New command())
                End If
                Try
                    assert_begin(ec)
                    assertion.is_true(q.started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+q.inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(sleep_wait_until(Function() (+q.inner_ec).end(), 1, 2000))
                    assertion.is_false((+q.inner_ec).end_result())
                    assertion.reference_equal(+bytes_resp, sentinel)
                    assertion.is_false(cb_called)
                Finally
                    q.gate.mark()
                    If Not (+q.inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+q.inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
