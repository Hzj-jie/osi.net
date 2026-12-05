
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.commander
Imports osi.service.device
Imports osi.service.selector
Imports constructor = osi.service.device.constructor

<test>
Public NotInheritable Class responder_create_test
    <test>
    Private Shared Sub create_with_name_outside_event_comb()
        Dim exec As New dispatcher()
        Dim stopping As Func(Of Boolean) = Function() As Boolean
                                               Return False
                                           End Function
        Dim r As responder = Nothing
        assertion.is_true(parameter_resolve(AddressOf constructor.resolve,
                                            New var("--name=responder_create_test_name"),
                                            DirectCast(exec, executor),
                                            stopping,
                                            r))
        assertion.is_not_null(r)

        Dim r2 As responder = Nothing
        assertion.is_true(parameter_resolve(AddressOf constructor.resolve,
                                            New var("--name=responder_create_test_name --pending-request-timeout-ms=5000"),
                                            DirectCast(exec, executor),
                                            stopping,
                                            r2))
        assertion.is_not_null(r2)
    End Sub

    <test>
    Private Shared Sub create_with_name_inside_event_comb_does_not_end_caller()
        Dim exec As New dispatcher()
        Dim stopping As Func(Of Boolean) = Function() As Boolean
                                               Return False
                                           End Function
        Dim r As responder = Nothing
        Dim second_step_ran As Boolean = False
        Dim ec As New event_comb(Function() As Boolean
                                     Return assertion.is_true(parameter_resolve(
                                                AddressOf constructor.resolve,
                                                New var("--name=responder_create_test_ec"),
                                                DirectCast(exec, executor),
                                                stopping,
                                                r)) AndAlso
                                            goto_next()
                                 End Function,
                                 Function() As Boolean
                                     second_step_ran = True
                                     Return goto_end()
                                 End Function)
        assertion.is_true(async_sync(ec))
        assertion.is_true(second_step_ran)
        assertion.is_not_null(r)
    End Sub

    <test>
    Private Shared Sub create_without_name_or_valid_herald_fails()
        Dim exec As New dispatcher()
        Dim stopping As Func(Of Boolean) = Function() As Boolean
                                               Return False
                                           End Function
        Dim r As responder = Nothing
        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             New var(""),
                                             DirectCast(exec, executor),
                                             stopping,
                                             r))
        assertion.is_null(r)

        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             New var("--herald-type=nonexistent_herald_type"),
                                             DirectCast(exec, executor),
                                             stopping,
                                             r))
        assertion.is_null(r)
    End Sub

    <test>
    Private Shared Sub create_rejects_null_args_and_empty_name()
        Dim exec As New dispatcher()
        Dim stopping As Func(Of Boolean) = Function() As Boolean
                                               Return False
                                           End Function
        Dim r As responder = Nothing
        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             DirectCast(Nothing, var),
                                             DirectCast(exec, executor),
                                             stopping,
                                             r))
        assertion.is_null(r)

        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             New var("--name=responder_create_test_null_exec"),
                                             DirectCast(Nothing, executor),
                                             stopping,
                                             r))
        assertion.is_null(r)

        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             New var("~name"),
                                             DirectCast(exec, executor),
                                             stopping,
                                             r))
        assertion.is_null(r)

        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             New var("--name="),
                                             DirectCast(exec, executor),
                                             stopping,
                                             r))
        assertion.is_null(r)

        assertion.is_false(parameter_resolve(AddressOf constructor.resolve,
                                             New var("--name=responder_create_test_null_stopping"),
                                             DirectCast(exec, executor),
                                             DirectCast(Nothing, Func(Of Boolean)),
                                             r))
        assertion.is_null(r)
    End Sub

    <test>
    Private Shared Sub questioner_create_with_null_var_returns_false()
        Dim q As questioner = Nothing
        assertion.is_false(questioner.create(DirectCast(Nothing, var), q))
        assertion.is_null(q)
        Dim q2 As questioner(Of _true) = Nothing
        assertion.is_false(questioner.create(DirectCast(Nothing, var), q2))
        assertion.is_null(q2)
    End Sub

    <test>
    Private Shared Sub questioner_create_rejects_empty_name()
        Dim q As questioner = Nothing
        assertion.is_false(questioner.create(New var("~name"), q))
        assertion.is_null(q)
        assertion.is_false(questioner.create(New var("--name="), q))
        assertion.is_null(q)

        Dim q2 As questioner(Of _true) = Nothing
        assertion.is_false(questioner.create(New var("~name"), q2))
        assertion.is_null(q2)
        assertion.is_false(questioner.create(New var("--name="), q2))
        assertion.is_null(q2)
    End Sub

    <test>
    Private Shared Sub non_continuous_pool_responder_respond_all_serves_and_stops()
        Dim client_h As New mock_herald()
        Dim server_h As mock_herald = client_h.the_other_end()
        Dim created As Int32 = 0
        Dim pool As idevice_pool(Of herald) =
            one_off_device_pool.[New](
                delegate_device_creator.[New](Of herald)(
                    Function() As idevice(Of herald)
                        If Threading.Interlocked.Increment(created) = 1 Then
                            Return DirectCast(server_h, herald).make_device()
                        End If
                        Return Nothing
                    End Function),
                uint32_1)
        Dim exec As New dispatcher()
        Dim executed As Int32 = 0
        Dim action() As Byte = {1, 2, 3}
        assertion.is_true(exec.register(action,
                                        Function(i As command, o As command) As event_comb
                                            Threading.Interlocked.Increment(executed)
                                            Return event_comb.succeeded()
                                        End Function))
        assertion.is_true((New responder(Of _false)(pool, npos, exec)).respond_all())

        Dim req As command = command.[New]().attach(action)
        assertion.is_true(async_sync(client_h.send(req)))
        Dim resp As New ref(Of command)()
        assertion.is_true(async_sync(client_h.receive(resp)))
        assertion.is_not_null(+resp)
        assertion.is_true((+resp).action_is(osi.service.commander.constants.response.success))
        assertion.equal(executed, 1)

        assertion.is_true(sleep_wait_until(Function() As Boolean
                                               Return pool.total_count() = uint32_0
                                           End Function,
                                           1,
                                           seconds_to_milliseconds(5)))
        assertion.equal(pool.total_count(), uint32_0)
        pool.close()
        assertion.is_true(pool.expired())
        assertion.is_true((New responder(Of _false)(pool, npos, exec)).respond_all())
        assertion.equal(created, 1)
    End Sub

    <test>
    Private Shared Sub non_continuous_name_responder_without_stopping_serves_and_stops()
        Dim pool_name As String = guid_str()
        Dim client_h As New mock_herald()
        Dim server_h As mock_herald = client_h.the_other_end()
        Dim created As Int32 = 0
        Dim pool As idevice_pool(Of herald) =
            one_off_device_pool.[New](
                delegate_device_creator.[New](Of herald)(
                    Function() As idevice(Of herald)
                        If Threading.Interlocked.Increment(created) = 1 Then
                            Return DirectCast(server_h, herald).make_device()
                        End If
                        Return Nothing
                    End Function),
                uint32_1)
        assertion.is_true(device_pool_manager.register(pool_name, pool))
        Try
            Dim exec As New dispatcher()
            Dim executed As Int32 = 0
            Dim action() As Byte = {4, 5, 6}
            assertion.is_true(exec.register(action,
                                            Function(i As command, o As command) As event_comb
                                                Threading.Interlocked.Increment(executed)
                                                Return event_comb.succeeded()
                                            End Function))
            assertion.is_true((New responder(Of _false)(pool_name, npos, exec)).respond_all())

            Dim req As command = command.[New]().attach(action)
            assertion.is_true(async_sync(client_h.send(req)))
            Dim resp As New ref(Of command)()
            assertion.is_true(async_sync(client_h.receive(resp)))
            assertion.is_not_null(+resp)
            assertion.is_true((+resp).action_is(osi.service.commander.constants.response.success))
            assertion.equal(executed, 1)

            assertion.is_true(sleep_wait_until(Function() As Boolean
                                                   Return pool.total_count() = uint32_0
                                               End Function,
                                               1,
                                               seconds_to_milliseconds(5)))
        Finally
            device_pool_manager(Of herald).retire(pool_name)
        End Try
    End Sub

    <test>
    Private Shared Sub continuous_name_responder_picks_up_replaced_pool()
        Dim pool_name As String = guid_str()
        Dim client1 As New mock_herald()
        Dim server1 As mock_herald = client1.the_other_end()
        Dim created1 As Int32 = 0
        Dim pool1 As idevice_pool(Of herald) =
            one_off_device_pool.[New](
                delegate_device_creator.[New](Of herald)(
                    Function() As idevice(Of herald)
                        If Threading.Interlocked.Increment(created1) = 1 Then
                            Return DirectCast(server1, herald).make_device()
                        End If
                        Return Nothing
                    End Function),
                uint32_1)

        Dim client2 As New mock_herald()
        Dim server2 As mock_herald = client2.the_other_end()
        Dim created2 As Int32 = 0
        Dim pool2 As idevice_pool(Of herald) =
            one_off_device_pool.[New](
                delegate_device_creator.[New](Of herald)(
                    Function() As idevice(Of herald)
                        If Threading.Interlocked.Increment(created2) = 1 Then
                            Return DirectCast(server2, herald).make_device()
                        End If
                        Return Nothing
                    End Function),
                uint32_1)

        Dim stopping As New ref(Of singleentry)()
        Dim exec As New dispatcher()
        Dim executed As Int32 = 0
        Dim action() As Byte = {7, 8, 9}
        assertion.is_true(exec.register(action,
                                        Function(i As command, o As command) As event_comb
                                            Threading.Interlocked.Increment(executed)
                                            Return event_comb.succeeded()
                                        End Function))

        assertion.is_true(device_pool_manager.register(pool_name, pool1))
        Try
            Dim r As New name_responder(Of _true)(pool_name,
                                                  50,
                                                  exec,
                                                  Function() As Boolean
                                                      Return stopping.in_use()
                                                  End Function,
                                                  device_change_check_interval_ms:=20)
            assertion.is_true(r.respond_all())

            Dim req1 As command = command.[New]().attach(action)
            assertion.is_true(async_sync(client1.send(req1)))
            Dim resp1 As New ref(Of command)()
            assertion.is_true(async_sync(client1.receive(resp1)))
            assertion.is_not_null(+resp1)
            assertion.is_true((+resp1).action_is(osi.service.commander.constants.response.success))
            assertion.equal(executed, 1)

            assertion.is_true(device_pool_manager(Of herald).retire(pool_name))
            assertion.is_true(device_pool_manager.register(pool_name, pool2))

            Dim req2 As command = command.[New]().attach(action)
            assertion.is_true(async_sync(client2.send(req2)))
            Dim resp2 As New ref(Of command)()
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(client2.receive(resp2)))
            End Using
            assertion.is_not_null(+resp2)
            assertion.is_true((+resp2).action_is(osi.service.commander.constants.response.success))
            assertion.equal(executed, 2)
        Finally
            stopping.mark_in_use()
            device_pool_manager(Of herald).retire(pool_name)
            assertion.is_true(sleep_wait_until(Function() As Boolean
                                                   Return pool1.total_count() = uint32_0 AndAlso
                                                          pool2.total_count() = uint32_0
                                               End Function,
                                               1,
                                               seconds_to_milliseconds(5)))
            sleep(60)
        End Try
    End Sub

    <test>
    Private Shared Sub continuous_name_responder_wakes_promptly_on_expiration()
        Dim pool_name As String = guid_str()
        Dim stopping As New ref(Of singleentry)()
        Dim stopping_calls As New atomic_int()
        Dim exec As New dispatcher()
        Dim r As New name_responder(Of _true)(pool_name,
                                              50,
                                              exec,
                                              Function() As Boolean
                                                  stopping_calls.increment()
                                                  Return stopping.in_use()
                                              End Function,
                                              device_change_check_interval_ms:=minutes_to_milliseconds(60))
        assertion.is_true(r.respond_all())
        assertion.is_true(sleep_wait_until(Function() +stopping_calls >= 1, 1, 5000))
        sleep(20)
        Dim before_stop As Int32 = +stopping_calls
        stopping.mark_in_use()
        queue_runner.trigger()
        Using assertion.timelimited_operation(0, 5000)
            assertion.is_true(sleep_wait_until(Function() +stopping_calls > before_stop, 1, 5000))
        End Using
        sleep(30)

        Dim created As New atomic_int()
        Dim pool As idevice_pool(Of herald) =
            one_off_device_pool.[New](
                delegate_device_creator.[New](Of herald)(
                    Function() As idevice(Of herald)
                        created.increment()
                        Return Nothing
                    End Function),
                uint32_1)
        assertion.is_true(device_pool_manager.register(pool_name, pool))
        Try
            queue_runner.trigger()
            sleep(50)
            assertion.equal(+created, 0)
        Finally
            device_pool_manager(Of herald).retire(pool_name)
        End Try
    End Sub

    Private NotInheritable Class null_on_action_executor
        Implements executor

        Private ReadOnly null_action() As Byte
        Private ReadOnly ok_action() As Byte
        Public ReadOnly calls As New atomic_int()

        Public Sub New(ByVal null_action() As Byte, ByVal ok_action() As Byte)
            Me.null_action = null_action
            Me.ok_action = ok_action
        End Sub

        Public Function execute(ByVal i As command, ByVal o As command) As event_comb Implements executor.execute
            calls.increment()
            If i.action_is(null_action) Then
                Return Nothing
            End If
            If i.action_is(ok_action) Then
                Return event_comb.succeeded()
            End If
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub continuous_herald_responder_returns_failure_and_continues_on_null_executor()
        Dim client_h As New mock_herald()
        Dim server_h As mock_herald = client_h.the_other_end()
        Dim null_action() As Byte = {11, 12, 13}
        Dim ok_action() As Byte = {14, 15, 16}
        Dim exec As New null_on_action_executor(null_action, ok_action)
        Dim stopping As New ref(Of singleentry)()
        Dim r As New herald_responder(Of _true)(server_h,
                                                seconds_to_milliseconds(5),
                                                exec,
                                                Function() As Boolean
                                                    Return stopping.in_use()
                                                End Function)
        Dim r_ec As event_comb = r.respond()
        assert_begin(r_ec)
        Try
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(async_sync(client_h.send(command.[New]().attach(null_action))))
                Dim resp1 As New ref(Of command)()
                assertion.is_true(async_sync(client_h.receive(resp1)))
                assertion.is_not_null(+resp1)
                assertion.is_true((+resp1).action_is(osi.service.commander.constants.response.failure))

                assertion.is_true(async_sync(client_h.send(command.[New]().attach(ok_action))))
                Dim resp2 As New ref(Of command)()
                assertion.is_true(async_sync(client_h.receive(resp2)))
                assertion.is_not_null(+resp2)
                assertion.is_true((+resp2).action_is(osi.service.commander.constants.response.success))
            End Using
            assertion.equal(+exec.calls, 2)
        Finally
            stopping.mark_in_use()
            async_sync(client_h.send(command.[New](osi.service.commander.constants.action.ping)))
            assertion.is_true(sleep_wait_until(Function() r_ec.end(), 1, seconds_to_milliseconds(5)))
        End Try
    End Sub

    <test>
    Private Shared Sub pool_responder_respond_one_of_releases_device_after_cancel_or_timeout()
        Dim client_h As New mock_herald()
        Dim server_h As mock_herald = client_h.the_other_end()
        Dim pool As idevice_pool(Of herald) =
            delay_generate_device_pool.[New](
                delegate_device_creator.[New](Of herald)(
                    Function() As idevice(Of herald)
                        Return DirectCast(server_h, herald).make_device()
                    End Function),
                uint32_1)
        Dim started As New signal_event()
        Dim gate As New signal_event()
        Dim exec As New dispatcher()
        Dim action() As Byte = {21, 22, 23}
        assertion.is_true(exec.register(action,
                                        Function(ByVal i As command, ByVal o As command) As event_comb
                                            Return New event_comb(Function() As Boolean
                                                                      started.mark()
                                                                      Return waitfor(gate) AndAlso goto_end()
                                                                  End Function)
                                        End Function))
        Dim r As New pool_responder(Of _false)(pool, seconds_to_milliseconds(5), exec)
        Try
            Dim ec As event_comb = r.respond_one_of()
            assert_begin(ec)
            assertion.is_true(async_sync(client_h.send(command.[New]().attach(action))))
            assertion.is_true(started.wait(seconds_to_milliseconds(10)))
            assertion.equal(pool.free_count(), uint32_0)
            assertion.equal(pool.total_count(), uint32_1)

            ec.cancellation_control.timeout(50)
            If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(10))) Then
                assertion.is_false(ec.end_result())
            End If

            gate.mark()
            Dim resp As New ref(Of command)()
            assertion.is_true(async_sync(client_h.receive(resp)))
            assertion.is_not_null(+resp)
            assertion.is_true((+resp).action_is(osi.service.commander.constants.response.success))
            assertion.is_true(sleep_wait_until(Function() pool.free_count() = uint32_1,
                                               1,
                                               seconds_to_milliseconds(5)))
            assertion.equal(pool.total_count(), uint32_1)
            Using assertion.timelimited_operation(0, 5000)
                pool.close()
            End Using
            assertion.is_true(pool.expired())
        Finally
            gate.mark()
            If Not pool.expired() Then
                sleep_wait_until(Function() pool.free_count() = pool.total_count(), 1, seconds_to_milliseconds(5))
                pool.close()
            End If
        End Try
    End Sub

    <type_attribute()>
    Private NotInheritable Class blocking_cancel_herald
        Implements herald

        Shared Sub New()
            type_attribute.of(Of blocking_cancel_herald)().set(
                osi.service.transmitter.trait.[New]().with_transmit_mode(osi.service.transmitter.trait.mode_t.duplex))
        End Sub

        Public ReadOnly block_stage As String
        Public ReadOnly req_action() As Byte
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()
        Public recv_calls As Int32

        Public Sub New(ByVal block_stage As String, ByVal req_action() As Byte)
            Me.block_stage = block_stage
            Me.req_action = req_action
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

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements osi.service.transmitter.sensor.sense
            If block_stage = "sense" Then
                Return make_block()
            End If
            Return sync_async(Sub() pending.set(True))
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb _
                               Implements osi.service.transmitter.T_pump(Of command).receive
            recv_calls += 1
            If block_stage = "receive" OrElse (block_stage = "receive2" AndAlso recv_calls = 2) Then
                Return make_block()
            End If
            Return sync_async(Sub() o.set(command.[New]().attach(req_action)))
        End Function

        Public Function send(ByVal i As command) As event_comb _
                            Implements osi.service.transmitter.T_injector(Of command).send
            If block_stage = "send" Then
                Return make_block()
            End If
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class direct_executor
        Implements executor

        Private ReadOnly fn As Func(Of command, command, event_comb)

        Public Sub New(ByVal fn As Func(Of command, command, event_comb))
            Me.fn = fn
        End Sub

        Public Function execute(ByVal i As command, ByVal o As command) As event_comb Implements executor.execute
            Return fn(i, o)
        End Function
    End Class

    <test>
    Private Shared Sub herald_responder_forwards_cancel_and_timeout()
        Dim action() As Byte = {31, 32, 33}
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For Each stage As String In New String() {"sense", "receive", "execute", "send", "receive2"}
                Dim h As New blocking_cancel_herald(stage, action)
                Dim exec_started As New signal_event()
                Dim exec_gate As New signal_event()
                Dim exec_inner As New ref(Of event_comb)()
                Dim exec As executor = New direct_executor(
                    Function(ByVal i As command, ByVal o As command) As event_comb
                        If stage = "execute" Then
                            Dim ie As New event_comb(Function() As Boolean
                                                         exec_started.mark()
                                                         Return waitfor(exec_gate) AndAlso goto_next()
                                                     End Function,
                                                     Function() As Boolean
                                                         Return goto_end()
                                                     End Function)
                            exec_inner.set(ie)
                            Return ie
                        End If
                        Return event_comb.succeeded()
                    End Function)
                Dim i_ref As ref(Of event_comb) = If(stage = "execute", exec_inner, h.inner_ec)
                Try
                    Dim outer As event_comb =
                        If(stage = "receive2",
                           (New herald_responder(Of _true)(h, 5000, exec, Function() False)).respond(),
                           (New herald_responder(Of _false)(h, 5000, exec)).respond())
                    Dim s_ev As signal_event = If(stage = "execute", exec_started, h.started)
                    assert_begin(outer)
                    assertion.is_true(s_ev.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+i_ref).pending(), 1, 2000))
                    If use_timeout Then
                        outer.cancellation_control.timeout(30)
                    Else
                        outer.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() outer.end(), 1, 2000))
                    assertion.is_false(outer.end_result())
                    If stage <> "sense" Then
                        assertion.is_true(sleep_wait_until(Function() (+i_ref).end(), 1, 2000))
                        assertion.is_false((+i_ref).end_result())
                    End If
                Finally
                    h.gate.mark()
                    exec_gate.mark()
                    If Not (+i_ref) Is Nothing Then
                        assertion.is_true(sleep_wait_until(Function() (+i_ref).end(), 1, 2000))
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private NotInheritable Class throwing_herald_device
        Implements idevice(Of herald)

        Public Event closing() Implements idevice(Of herald).closing
        Private is_closed As Boolean

        Public Function [get]() As herald Implements idevice(Of herald).get
            Throw New InvalidOperationException("injected_pool_responder_error")
        End Function

        Public Sub close() Implements idevice(Of herald).close
            If Not is_closed Then
                is_closed = True
                RaiseEvent closing()
            End If
        End Sub

        Public Function closed() As Boolean Implements idevice(Of herald).closed
            Return is_closed
        End Function

        Public Function identity() As String Implements idevice(Of herald).identity
            Return "throwing_herald_device"
        End Function

        Public Function is_valid() As Boolean Implements idevice(Of herald).is_valid
            Return Not is_closed
        End Function

        Public Sub check() Implements idevice(Of herald).check
        End Sub
    End Class

    <test>
    Private Shared Sub pool_responder_respond_one_of_releases_device_when_create_throws()
        Dim dev As New throwing_herald_device()
        Dim pool As delay_generate_device_pool(Of herald) =
            delay_generate_device_pool.[New](
                delegate_device_creator.[New](Of herald)(Function() As idevice(Of herald)
                                                             Return dev
                                                         End Function),
                uint32_1)
        Dim r As New pool_responder(Of _false)(pool, seconds_to_milliseconds(5), New dispatcher())
        Try
            assertion.is_false(async_sync(r.respond_one_of()))
            assertion.equal(pool.free_count(), uint32_1)
            assertion.equal(pool.total_count(), uint32_1)
            Using assertion.timelimited_operation(0, 2000)
                pool.close()
            End Using
            assertion.is_true(pool.expired())
        Finally
            If Not pool.expired() Then
                pool.close()
            End If
        End Try
    End Sub

    <test>
    Private Shared Sub name_responder_respond_one_of_forwards_cancel_and_timeout_and_drains_pool()
        Dim action() As Byte = New Byte() {1, 2, 3}
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim pool_name As String = guid_str()
            Dim h As New blocking_cancel_herald("receive", action)
            Dim pool As delay_generate_device_pool(Of herald) =
                delay_generate_device_pool.[New](
                    delegate_device_creator.[New](Function() As herald
                                                      Return h
                                                  End Function),
                    uint32_1,
                    pool_name)
            assertion.is_true(device_pool_manager(Of herald).register(pool_name, pool))
            Dim nr As New name_responder(Of _false)(pool_name, seconds_to_milliseconds(5), New dispatcher())
            Try
                Dim ec As event_comb = nr.respond_one_of()
                assert_begin(ec)
                assertion.is_true(h.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+h.inner_ec).pending(), 1, 2000))
                Using assertion.timelimited_operation(0, 2000)
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                        assertion.is_false(ec.end_result())
                    End If
                End Using
                h.gate.mark()
                assertion.is_true(sleep_wait_until(Function() (+h.inner_ec).end(), 1, 2000))
                assertion.is_true(sleep_wait_until(Function() pool.free_count() = uint32_1, 1, 2000))
            Finally
                h.gate.mark()
                If Not (+h.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+h.inner_ec).end(), 1, 2000)
                End If
                sleep_wait_until(Function() pool.free_count() = uint32_1, 1, 2000)
                device_pool_manager(Of herald).retire(pool_name)
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
