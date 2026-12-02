
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class invoker_unmatch_signature_test
    Private Shared Sub f1(ByVal i As Int32)
    End Sub

    Private Function f2() As UInt32
        Return 0
    End Function

    <test>
    Private Shared Sub run()
        Dim f1 As Action(Of Int32) = Nothing
        Dim f2 As Func(Of UInt32) = Nothing

        Dim i1 As invoker(Of Action(Of Int32)) = Nothing
        i1 = invoker.of(i1).
                 with_type(Of invoker_unmatch_signature_test)().
                 with_binding_flags(binding_flags.instance_private_method).
                 with_name("f2").
                 build()
        assertion.is_false(i1.pre_binding())
        assertion.is_false(i1.post_binding())
        assertion.is_false(i1.pre_bind(f1))
        assertion.is_false(i1.post_bind(New Object(), f1))

        Dim i2 As invoker(Of Func(Of UInt32)) = Nothing
        i2 = invoker.of(i2).
                 with_type(Of invoker_unmatch_signature_test)().
                 with_binding_flags(binding_flags.static_private_method).
                 with_name("f1").
                 build()
        assertion.is_false(i2.pre_binding())
        assertion.is_false(i2.post_binding())
        assertion.is_false(i2.pre_bind(f2))
        assertion.is_false(i2.post_bind(New Object(), f2))
    End Sub

    <test>
    Private Shared Sub unmatched_methods_do_not_warn_when_suppress_error_is_false()
        Dim static_inv As invoker(Of Func(Of UInt32)) = Nothing
        Dim static_log As String = error_event.capture_log(
            error_type.warning,
            Sub()
                static_inv = invoker.of(static_inv).
                                     with_type(Of invoker_unmatch_signature_test)().
                                     with_binding_flags(binding_flags.static_private_method).
                                     with_name("f1").
                                     with_suppress_error(False).
                                     build()
            End Sub)
        assertion.equal(static_log, "")
        assertion.is_false(static_inv.pre_binding())
        assertion.is_false(static_inv.post_binding())
        assertion.is_true(static_inv.invoke_only())

        Dim bound_inv As invoker(Of Action(Of Int32)) = Nothing
        Dim bound_log As String = error_event.capture_log(
            error_type.warning,
            Sub()
                bound_inv = invoker.of(bound_inv).
                                    with_type(Of invoker_unmatch_signature_test)().
                                    with_object(New invoker_unmatch_signature_test()).
                                    with_binding_flags(binding_flags.instance_private_method).
                                    with_name("f2").
                                    with_suppress_error(False).
                                    build()
            End Sub)
        assertion.equal(bound_log, "")
        assertion.is_false(bound_inv.pre_binding())
        assertion.is_false(bound_inv.post_binding())
        assertion.is_true(bound_inv.invoke_only())
    End Sub

    Private Sub New()
    End Sub
End Class
