
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander
Imports osi.service.device
Imports commander_constants = osi.service.commander.constants

<test>
Public NotInheritable Class dispatcher_test
    <test>
    Private Shared Sub register_copies_action_key()
        Dim d As New dispatcher()
        Dim key() As Byte = {1, 2, 3}
        Dim calls1 As Int32 = 0
        Dim calls2 As Int32 = 0
        assertion.is_true(d.register(key,
                                     Function(i As command, o As command) As event_comb
                                         calls1 += 1
                                         Return event_comb.succeeded()
                                     End Function))
        key(0) = 9
        key(1) = 9
        key(2) = 9

        Dim req_ok As command = command.[New]().attach(New Byte() {1, 2, 3})
        Dim req_mutated As command = command.[New]().attach(New Byte() {9, 9, 9})
        assertion.is_true(async_sync(d.execute(req_ok, command.[New]())))
        assertion.equal(calls1, 1)
        assertion.is_false(async_sync(d.execute(req_mutated, command.[New]())))
        assertion.equal(calls1, 1)

        Dim replace_key() As Byte = {1, 2, 3}
        assertion.is_true(d.register(replace_key,
                                     Function(i As command, o As command) As event_comb
                                         calls2 += 1
                                         Return event_comb.succeeded()
                                     End Function,
                                     replace:=True))
        replace_key(0) = 8
        replace_key(1) = 8
        replace_key(2) = 8

        assertion.is_true(async_sync(d.execute(req_ok, command.[New]())))
        assertion.equal(calls1, 1)
        assertion.equal(calls2, 1)
        assertion.is_false(async_sync(d.execute(command.[New]().attach(New Byte() {8, 8, 8}), command.[New]())))

        assertion.is_true(d.erase(New Byte() {1, 2, 3}))
        assertion.is_false(async_sync(d.execute(req_ok, command.[New]())))
    End Sub

    Private NotInheritable Class target_item
    End Class

    <test>
    Private Shared Sub target_dispatcher_releases_device_when_callback_returns_nothing()
        Dim pool_name As String = guid_str()
        Dim item As New target_item()
        Dim pool As delay_generate_device_pool(Of target_item) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As target_item
                                                                               Return item
                                                                           End Function),
                                             uint32_1,
                                             pool_name)
        assertion.is_true(device_pool_manager(Of target_item).register(pool_name, pool))
        Try
            Dim d As New dispatcher()
            Dim td As New target_dispatcher(Of target_item)(d)
            Dim action() As Byte = {7, 8, 9}
            Dim called As Boolean = False
            assertion.is_true(td.register(action,
                                          Function(t As target_item, i As command, o As command) As event_comb
                                              assertion.reference_equal(t, item)
                                              called = True
                                              Return Nothing
                                          End Function))
            Dim req As command = command.[New]().attach(action).attach(commander_constants.parameter.name, pool_name)
            assertion.is_false(async_sync(d.execute(req, command.[New]())))
            assertion.is_true(called)
            assertion.equal(pool.free_count(), uint32_1)
            assertion.equal(pool.total_count(), uint32_1)

            Dim dev As idevice(Of target_item) = Nothing
            assertion.is_true(pool.get(dev))
            assertion.reference_equal(dev.get(), item)
            assertion.is_true(pool.release(dev))
        Finally
            device_pool_manager(Of target_item).retire(pool_name)
        End Try
    End Sub

    <test>
    Private Shared Sub target_dispatcher_releases_device_on_cancel_timeout_and_throw()
        Dim pool_name As String = guid_str()
        Dim item As New target_item()
        Dim pool As delay_generate_device_pool(Of target_item) =
            delay_generate_device_pool.[New](delegate_device_creator.[New](Function() As target_item
                                                                               Return item
                                                                           End Function),
                                             uint32_1,
                                             pool_name)
        assertion.is_true(device_pool_manager(Of target_item).register(pool_name, pool))
        Try
            Dim d As New dispatcher()
            Dim td As New target_dispatcher(Of target_item)(d)
            Dim action() As Byte = {7, 8, 10}
            Dim started As signal_event = Nothing
            Dim gate As signal_event = Nothing
            Dim done As signal_event = Nothing
            Dim should_throw As Boolean = False
            assertion.is_true(td.register(action,
                                          Function(t As target_item, i As command, o As command) As event_comb
                                              assertion.reference_equal(t, item)
                                              If should_throw Then
                                                  Throw New InvalidOperationException("injected_target_dispatcher_error")
                                              End If
                                              Dim s As signal_event = started
                                              Dim g As signal_event = gate
                                              Dim dn As signal_event = done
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
                                                                        If Not dn Is Nothing Then
                                                                            dn.mark()
                                                                        End If
                                                                        Return goto_end()
                                                                    End Function)
                                          End Function))
            Dim req As command = command.[New]().attach(action).attach(commander_constants.parameter.name, pool_name)
            For Each use_timeout As Boolean In New Boolean() {False, True}
                started = New signal_event()
                gate = New signal_event()
                done = New signal_event()
                Dim ec As event_comb = d.execute(req, command.[New]())
                Try
                    assert_begin(ec)
                    assertion.is_true(started.wait(seconds_to_milliseconds(5)))
                    assertion.equal(pool.free_count(), uint32_0)
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
                    assertion.is_false(ec.end_result())
                    assertion.equal(pool.free_count(), uint32_0)
                Finally
                    gate.mark()
                    assertion.is_true(done.wait(seconds_to_milliseconds(5)))
                End Try
                assertion.is_true(sleep_wait_until(Function() pool.free_count() = uint32_1,
                                                   1,
                                                   seconds_to_milliseconds(5)))
            Next

            started = Nothing
            gate = Nothing
            done = Nothing
            should_throw = True
            assertion.is_false(async_sync(d.execute(req, command.[New]())))
            assertion.equal(pool.free_count(), uint32_1)

            should_throw = False
            assertion.is_true(async_sync(d.execute(req, command.[New]())))
            assertion.equal(pool.free_count(), uint32_1)
        Finally
            device_pool_manager(Of target_item).retire(pool_name)
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class dispatcher_cancel_test
    <osi.root.utils.type_attribute()>
    Private NotInheritable Class single_request_herald
        Implements herald

        Shared Sub New()
            osi.root.utils.type_attribute.of(Of single_request_herald)().set(
                osi.service.transmitter.trait.[New]().with_transmit_mode(osi.service.transmitter.trait.mode_t.duplex))
        End Sub

        Private ReadOnly req As command

        Public Sub New(ByVal req As command)
            Me.req = req
        End Sub

        Public Function send(ByVal i As command) As event_comb Implements osi.service.transmitter.T_injector(Of command).send
            Return event_comb.succeeded()
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements osi.service.transmitter.T_pump(Of command).receive
            Return sync_async(Sub() osi.root.utils.eva(o, req))
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements osi.service.transmitter.sensor.sense
            Return sync_async(Sub() osi.root.utils.eva(pending, True))
        End Function
    End Class

    <test>
    Private Shared Sub execute_forwards_cancel_and_timeout_directly_and_via_herald_responder()
        Dim action() As Byte = {4, 5, 6}
        For Each via_responder As Boolean In New Boolean() {False, True}
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim started As New signal_event()
                Dim gate As New signal_event()
                Dim inner_ec As New ref(Of event_comb)()
                Dim d As New dispatcher()
                assertion.is_true(d.register(action,
                                             Function(ByVal i As command, ByVal o As command) As event_comb
                                                 Dim ie As New event_comb(
                                                     Function() As Boolean
                                                         started.mark()
                                                         Return waitfor(gate) AndAlso goto_next()
                                                     End Function,
                                                     Function() As Boolean
                                                         o.attach(commander_constants.response.invalid_request)
                                                         Return goto_end()
                                                     End Function)
                                                 inner_ec.set(ie)
                                                 Return ie
                                             End Function))
                Dim req As command = command.[New]().attach(action)
                Dim resp As command = command.[New]()
                Dim ec As event_comb =
                    If(via_responder,
                       New herald_responder(Of osi.root.template._false)(New single_request_herald(req), 5000, d).respond(),
                       d.execute(req, resp))
                Try
                    assert_begin(ec)
                    assertion.is_true(started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000))
                    assertion.is_false((+inner_ec).end_result())
                Finally
                    gate.mark()
                    If Not (+inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class executor_wrapper_cancel_test
    <test>
    Private Shared Sub all_constructor_modes_forward_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            For mode As Int32 = 0 To 2
                Dim started As New signal_event()
                Dim gate As New signal_event()
                Dim inner_ec As New ref(Of event_comb)()
                Dim make_inner As Func(Of Action, event_comb) =
                    Function(ByVal on_done As Action) As event_comb
                        Dim ie As New event_comb(Function() As Boolean
                                                     started.mark()
                                                     Return waitfor(gate) AndAlso goto_next()
                                                 End Function,
                                                 Function() As Boolean
                                                     on_done()
                                                     Return goto_end()
                                                 End Function)
                        inner_ec.set(ie)
                        Return ie
                    End Function
                Dim w As executor_wrapper = Nothing
                If mode = 0 Then
                    w = New executor_wrapper(Function(ByVal i As command, ByVal o As command) As event_comb
                                                 Return make_inner(Sub() o.attach(commander_constants.response.success))
                                             End Function)
                ElseIf mode = 1 Then
                    w = New executor_wrapper(Function(ByVal i() As Byte, ByVal o As ref(Of Byte())) As event_comb
                                                 Return make_inner(Sub() o.set(New Byte() {9, 9}))
                                             End Function)
                Else
                    w = New executor_wrapper(Function(ByVal i As String, ByVal o As ref(Of String)) As event_comb
                                                 Return make_inner(Sub() o.set("reply"))
                                             End Function)
                End If
                Dim req As command = command.[New]().attach(str_bytes("req"))
                Dim resp As command = command.[New]()
                Dim ec As event_comb = w.execute(req, resp)
                Try
                    assert_begin(ec)
                    assertion.is_true(started.wait(2000))
                    assertion.is_true(sleep_wait_until(Function() (+inner_ec).pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                    assertion.is_false(ec.end_result())
                    assertion.is_true(sleep_wait_until(Function() (+inner_ec).end(), 1, 2000))
                    assertion.is_false((+inner_ec).end_result())
                    assertion.is_true(isemptyarray(resp.action()))
                Finally
                    gate.mark()
                    If Not (+inner_ec) Is Nothing Then
                        sleep_wait_until(Function() (+inner_ec).end(), 1, 2000)
                    End If
                End Try
            Next
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
