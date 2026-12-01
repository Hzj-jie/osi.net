
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

Friend Module _delegate2_test
    Friend Sub action()
    End Sub
End Module

<test>
Public NotInheritable Class delegate2_test
    <test>
    Private Shared Sub module_method_identity()
        Dim v As Action = AddressOf _delegate2_test.action
        assertion.equal(v.method_identity(), "osi.tests.root.connector._delegate2_test:action")

        Dim o As invoker(Of Action) = Nothing
        assertion.is_true(typeless_invoker.of(Of Action)().
                              for_static_methods().
                              with_fully_qualifed_name(v.method_identity()).
                              build(o))
    End Sub

    Private NotInheritable Class pin_target
        Public Sub noop()
        End Sub
    End Class

    <test>
    Private Shared Sub multicast_delegate_is_pinning_object()
        Dim o1 As New pin_target()
        Dim o2 As New pin_target()
        Dim o3 As New pin_target()
        Dim o4 As New pin_target()
        Dim d1 As Action = AddressOf o1.noop
        Dim d2 As Action = AddressOf o2.noop
        Dim d3 As Action = AddressOf o3.noop
        Dim static_d As Action = AddressOf _delegate2_test.action

        assertion.is_false(delegate_is_pinning_object(Nothing, o1))
        assertion.is_false(d1.is_pinning_object(Nothing))
        assertion.is_false(static_d.is_pinning_object(o1))
        assertion.is_true(d1.is_pinning_object(o1))
        assertion.is_false(d1.is_pinning_object(o2))

        Dim combined2 As [Delegate] = [Delegate].Combine(d1, d2)
        assertion.is_true(combined2.is_pinning_object(o1))
        assertion.is_true(combined2.is_pinning_object(o2))
        assertion.is_false(combined2.is_pinning_object(o3))

        Dim combined3 As [Delegate] = [Delegate].Combine(d1, d2, d3)
        assertion.is_true(combined3.is_pinning_object(o1))
        assertion.is_true(combined3.is_pinning_object(o2))
        assertion.is_true(combined3.is_pinning_object(o3))
        assertion.is_false(combined3.is_pinning_object(o4))

        Dim with_static As [Delegate] = [Delegate].Combine(d1, static_d)
        assertion.is_true(with_static.is_pinning_object(o1))
        assertion.is_false(with_static.is_pinning_object(o2))
    End Sub

    Private Sub New()
    End Sub
End Class
