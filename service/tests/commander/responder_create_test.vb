
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.commander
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

    Private Sub New()
    End Sub
End Class
