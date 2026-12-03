
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.commander
Imports osi.service.device
Imports osi.service.selector
Imports osi.service.transmitter
Imports commander_constants = osi.service.commander.constants
Imports constructor = osi.service.device.constructor

<test>
Public NotInheritable Class target_questioner_test
    <type_attribute()>
    Private NotInheritable Class recording_herald
        Implements herald

        Shared Sub New()
            type_attribute.of(Of recording_herald)().set(trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public send_count As Int32
        Public last_request As command

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            Return sync_async(Sub()
                                  send_count += 1
                                  last_request = i
                              End Sub)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            Return sync_async(Sub()
                                  assert(Not o Is Nothing)
                                  o.set(command.[New](commander_constants.response.success))
                              End Sub)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  assert(Not pending Is Nothing)
                                  pending.set(True)
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub rejects_null_and_duplicate_name_and_attaches_target_name()
        Dim h As New recording_herald()
        Dim tq As target_questioner = target_questioner.ctor("svc-target", New questioner(h))

        Dim resp As New ref(Of command)()
        assertion.is_false(async_sync(tq(DirectCast(Nothing, command), resp)))
        assertion.equal(h.send_count, 0)

        Dim dup As New command()
        dup.attach(commander_constants.parameter.name, "already-set")
        assertion.is_false(async_sync(tq(dup, resp)))
        assertion.equal(h.send_count, 0)

        Dim req As command = command.[New]("echo")
        assertion.is_true(async_sync(tq(req, resp)))
        assertion.equal(h.send_count, 1)
        assertion.is_false(req.has_parameter(commander_constants.parameter.name))
        assertion.is_not_null(h.last_request)
        assertion.is_true(h.last_request.has_parameter(commander_constants.parameter.name))
        assertion.equal(h.last_request.parameter(Of commander_constants.parameter, String)(
                            commander_constants.parameter.name),
                        "svc-target")
        assertion.is_not_null(+resp)
        assertion.is_true((+resp).action_is(commander_constants.response.success))

        assertion.is_true(async_sync(tq(req, resp)))
        assertion.equal(h.send_count, 2)
        assertion.is_false(req.has_parameter(commander_constants.parameter.name))
        assertion.equal(h.last_request.parameter(Of commander_constants.parameter, String)(
                            commander_constants.parameter.name),
                        "svc-target")

        Dim tq2 As target_questioner = target_questioner.ctor("other-target", New questioner(h))
        assertion.is_true(async_sync(tq2(req, resp)))
        assertion.equal(h.send_count, 3)
        assertion.is_false(req.has_parameter(commander_constants.parameter.name))
        assertion.equal(h.last_request.parameter(Of commander_constants.parameter, String)(
                            commander_constants.parameter.name),
                        "other-target")
    End Sub

    <test>
    Private Shared Sub create_rejects_empty_or_missing_target()
        Dim h As New recording_herald()
        Dim q As questioner(Of _true) = New questioner(h)
        For Each args As String In {"--target=", "~target", "--target", "", "--other=1"}
            Dim tq As target_questioner = Nothing
            assertion.is_false(parameter_resolve(AddressOf constructor.resolve, New var(args), q, tq), args)
            assertion.is_null(tq, args)
        Next

        Dim ok As target_questioner = Nothing
        assertion.is_true(parameter_resolve(AddressOf constructor.resolve, New var("--target=foo"), q, ok))
        assertion.is_not_null(ok)
        Dim resp As New ref(Of command)()
        assertion.is_true(async_sync(ok(command.[New]("ping"), resp)))
        assertion.equal(h.last_request.parameter(Of commander_constants.parameter, String)(
                            commander_constants.parameter.name),
                        "foo")
    End Sub

    Private Sub New()
    End Sub
End Class
