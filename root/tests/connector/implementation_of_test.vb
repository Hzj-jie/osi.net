
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class implementation_of_test
    Private Interface test_iface
        Function id() As Int32
    End Interface

    Private NotInheritable Class test_impl
        Implements test_iface

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function id() As Int32 Implements test_iface.id
            Return v
        End Function
    End Class

    <test>
    Private Shared Sub from_instance_and_from_constructor_override_resolver()
        Dim local_inst As test_iface = New test_impl(1)
        Dim calls As Int32 = 0
        Dim factory As Func(Of test_iface) = Function() As test_iface
                                                 calls += 1
                                                 Return New test_impl(10 + calls)
                                             End Function

        Dim impl_i As implementation_of(Of test_iface) = implementation_of(Of test_iface).from_instance(local_inst)
        Dim impl_f As implementation_of(Of test_iface) = implementation_of(Of test_iface).from_constructor(factory)

        Dim r As Func(Of test_iface) = Nothing
        Dim o As test_iface = Nothing

        assertion.is_false(implementation_of(Of test_iface).[default].resolver(r))
        assertion.is_true(impl_i.resolver(r))
        assertion.reference_equal(r(), local_inst)
        assertion.is_true(impl_i.resolve(o))
        assertion.reference_equal(o, local_inst)

        r = Nothing
        o = Nothing
        assertion.is_true(impl_f.resolver(r))
        assertion.reference_equal(r, factory)
        assertion.equal(r().id(), 11)
        assertion.is_true(impl_f.resolve(o))
        assertion.equal(o.id(), 12)

        Dim global_inst As test_iface = New test_impl(999)
        Using implementation_of(Of test_iface).scoped_register(global_inst)
            r = Nothing
            assertion.is_true(implementation_of(Of test_iface).[default].resolver(r))
            assertion.reference_equal(r(), global_inst)

            r = Nothing
            o = Nothing
            assertion.is_true(impl_i.resolver(r))
            assertion.reference_equal(r(), local_inst)
            assertion.is_true(impl_i.resolve(o))
            assertion.reference_equal(o, local_inst)

            r = Nothing
            o = Nothing
            assertion.is_true(impl_f.resolver(r))
            assertion.reference_equal(r, factory)
            assertion.equal(r().id(), 13)
            assertion.is_true(impl_f.resolve(o))
            assertion.equal(o.id(), 14)
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
