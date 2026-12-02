
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class invoker_post_alloc_bind_test
    Private NotInheritable Class test_class
        Inherits cd_object(Of test_class)
        Public value As Int32 = 0

        Public Sub check()
            assertion.equal(value, 0)
            value += 1
        End Sub
    End Class

    <test>
    Private Shared Sub allocate_new_object()
        Dim i As invoker(Of Action) = Nothing
        i = invoker.of(i).
                with_type(Of test_class).
                with_binding_flags(binding_flags.instance_public_method).
                with_name("check").
                build()
        assert(i.post_binding())
        Dim base_constructed As UInt32 = test_class.constructed()
        For j As UInt32 = 0 To 10
            assertion.equal(test_class.constructed(), base_constructed + j)
            i.post_alloc_bind()()
        Next
        assertion.equal(test_class.constructed(), base_constructed + CUInt(11))
    End Sub

    Private Structure test_struct
        Public value As Int32

        Public Sub check()
            assertion.equal(value, 0)
            value += 1
        End Sub
    End Structure

    <test>
    Private Shared Sub allocate_struct()
        Dim i As invoker(Of Action) = Nothing
        i = invoker.of(i).
                with_type(Of test_struct).
                with_binding_flags(binding_flags.instance_public_method).
                with_name("check").
                build()
        assert(i.post_binding())
        For j As UInt32 = 0 To 10
            i.post_alloc_bind()()
        Next
    End Sub

    Private NotInheritable Class test_class2
        Public Function increment(ByVal i As Int32) As Int32
            Return i + 1
        End Function
    End Class

    <test>
    Private Shared Sub forward_parameter_and_return()
        Dim i As invoker(Of Func(Of Int32, Int32)) = Nothing
        i = invoker.of(i).
                with_type(Of test_class2).
                with_binding_flags(binding_flags.instance_public_method).
                with_name("increment").
                build()
        assert(i.post_binding())
        For j As Int32 = 0 To 10
            assertion.equal(i.post_alloc_bind()(j), j + 1)
        Next
    End Sub

    Private NotInheritable Class test_class3
        Public Sub New()
            Throw New Exception()
        End Sub

        Public Sub exec()
        End Sub
    End Class

    <test>
    Private Shared Sub forward_exceptions_from_constructor()
        Dim i As invoker(Of Action) = Nothing
        i = invoker.of(i).
                with_type(Of test_class3).
                with_binding_flags(binding_flags.instance_public_method).
                with_name("exec").
                build()
        assert(i.post_binding())
        assertion.is_true(i.post_alloc_bind(Nothing))

        ' TODO: not testable
        'assertion.thrown(Sub()
        '                 i.post_alloc_bind()()
        '             End Sub)
    End Sub

    Private NotInheritable Class test_class4
        Public Sub exec()
            Throw New Exception()
        End Sub
    End Class

    <test>
    Private Shared Sub forward_exceptions_from_invoke()
        Dim i As invoker(Of Action) = Nothing
        i = invoker.of(i).
                with_type(Of test_class4).
                with_binding_flags(binding_flags.instance_public_method).
                with_name("exec").
                build()
        assert(i.post_binding())
        i.post_alloc_bind()
        assertion.thrown(Sub()
                             i.post_alloc_bind()()
                         End Sub)
    End Sub

    Private Interface test_int
        Sub exec()
    End Interface

    <test>
    Private Shared Sub not_allocatable()
        Dim i As invoker(Of Action) = Nothing
        i = invoker.of(i).
                with_type(Of test_int).
                with_binding_flags(binding_flags.instance_public_method).
                with_name("exec").
                build()
        assert(i.post_binding())
        assertion.is_true(i.post_alloc_bind(Nothing))
        ' TODO: not testable
        'assertion.thrown(Sub()
        '                 i.post_alloc_bind()()
        '             End Sub)
    End Sub

    Private MustInherit Class abstract_base
        Public Function read_tag(ByVal prefix As String) As String
            Return prefix + tag()
        End Function

        Protected MustOverride Function tag() As String
    End Class

    Private NotInheritable Class concrete_derived_from_abstract
        Inherits abstract_base

        Protected Overrides Function tag() As String
            Return "from_abstract_derived"
        End Function
    End Class

    Private Class concrete_base
        Public Function read_tag(ByVal prefix As String) As String
            Return prefix + tag()
        End Function

        Protected Overridable Function tag() As String
            Return "from_base"
        End Function
    End Class

    Private NotInheritable Class concrete_derived_override
        Inherits concrete_base

        Protected Overrides Function tag() As String
            Return "from_derived_override"
        End Function
    End Class

    <test>
    Private Shared Sub inherited_method_allocates_reflected_derived_type()
        Dim i1 As invoker(Of Func(Of String, String)) = Nothing
        i1 = invoker.of(i1).
                 with_type(Of concrete_derived_from_abstract)().
                 with_binding_flags(binding_flags.instance_public_method).
                 with_name("read_tag").
                 build()
        assert(i1.post_binding())
        assertion.reference_equal(i1.target_type(), GetType(concrete_derived_from_abstract))
        assertion.equal(i1.post_alloc_bind()("p:"), "p:from_abstract_derived")

        Dim i2 As invoker(Of Func(Of String, String)) = Nothing
        i2 = invoker.of(i2).
                 with_type(Of concrete_derived_override)().
                 with_binding_flags(binding_flags.instance_public_method).
                 with_name("read_tag").
                 build()
        assert(i2.post_binding())
        assertion.reference_equal(i2.target_type(), GetType(concrete_derived_override))
        assertion.equal(i2.post_alloc_bind()("p:"), "p:from_derived_override")
    End Sub

    Private Sub New()
    End Sub
End Class
