
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class struct_reflector_test
    Private NotInheritable Class c
        Public a As String
        Public b As vector(Of Int32)
        Public c As Boolean
    End Class

    <test>
    Private Shared Sub empty_class_case()
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(New c(), vs))
        assertion.equal(array_size_i(vs), 3)
        Dim o As c = Nothing
        assertion.is_true(struct.assemble(vs, o))
        assertion.is_null(o.a)
        assertion.is_null(o.b)
        assertion.is_false(o.c)
    End Sub

    <test>
    Private Shared Sub class_with_value_case()
        Dim e As New c()
        e.a = guid_str()
        e.b = vector.emplace_of(rnd_int(), rnd_int(), rnd_int())
        e.c = rnd_bool()
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(e, vs))
        assertion.equal(array_size_i(vs), 3)
        Dim o As c = Nothing
        assertion.is_true(struct.assemble(vs, o))
        assertion.equal(e.a, o.a)
        assertion.equal(e.b, o.b)
        assertion.equal(e.c, o.c)

        assertion.reference_equal(e.a, o.a)
        assertion.reference_equal(e.b, o.b)
    End Sub

    Private Structure s
        Public a As String
        Public b As vector(Of Int32)
        Public c As Boolean
    End Structure

    <test>
    Private Shared Sub struct_case()
        Dim e As New s()
        e.a = guid_str()
        e.b = vector.emplace_of(rnd_int(), rnd_int(), rnd_int())
        e.c = rnd_bool()
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(e, vs))
        assertion.equal(array_size_i(vs), 3)
        Dim o As s = Nothing
        assertion.is_true(struct.assemble(vs, o))
        assertion.equal(e.a, o.a)
        assertion.equal(e.b, o.b)
        assertion.equal(e.c, o.c)

        assertion.reference_equal(e.a, o.a)
        assertion.reference_equal(e.b, o.b)
    End Sub

    Private NotInheritable Class c2
        Public ReadOnly a As String

        Public Sub New()
            a = guid_str()
        End Sub
    End Class

    <test>
    Private Shared Sub readonly_variables_case()
        Dim a As New c2()
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(a, vs))
        assertion.equal(array_size_i(vs), 1)
        Dim b As c2 = Nothing
        assertion.is_true(struct.assemble(vs, b))
        assertion.equal(a.a, b.a)
        assertion.reference_equal(a.a, b.a)
    End Sub

    Private NotInheritable Class c3
        Private a As String

        Public Sub New()
            a = guid_str()
        End Sub

        Public Function g() As String
            Return a
        End Function
    End Class

    <test>
    Private Shared Sub should_ignore_non_public_variables()
        Dim a As New c3()
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(a, vs))
        assertion.equal(array_size_i(vs), 0)
        Dim b As c3 = Nothing
        assertion.is_true(struct.assemble(vs, b))
        assertion.not_equal(a.g(), b.g())
        assertion.not_reference_equal(a.g(), b.g())
    End Sub

    Private NotInheritable Class c_with_static
        Public Const constant_v As Int32 = 123
        Public Shared shared_v As Int32 = 456
        Public instance_v As Int32
    End Class

    <test>
    Private Shared Sub ignores_shared_and_const_fields()
        c_with_static.shared_v = 456
        Dim e As New c_with_static()
        e.instance_v = 77
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(e, vs))
        assertion.equal(array_size_i(vs), 1)
        assertion.equal(vs(0).name, "instance_v")

        c_with_static.shared_v = 789
        Dim o As c_with_static = Nothing
        assertion.is_true(struct.assemble(vs, o))
        assertion.is_not_null(o)
        assertion.equal(o.instance_v, 77)
        assertion.equal(c_with_static.shared_v, 789)
    End Sub

    Private Structure s_with_private
        Public a As Int32
        Private hidden As Int32

        Public Sub New(ByVal a As Int32, ByVal hidden As Int32)
            Me.a = a
            Me.hidden = hidden
        End Sub

        Public Function get_hidden() As Int32
            Return hidden
        End Function
    End Structure

    <test>
    Private Shared Sub assemble_preserves_output_on_failure_and_uses_fresh_value_type()
        Dim prev_c As New c()
        prev_c.a = "keep"
        Dim saved_c As c = prev_c
        assertion.is_false(struct.assemble(New Object() {"x", "not-a-vector", True}, prev_c))
        assertion.reference_equal(prev_c, saved_c)
        assertion.equal(prev_c.a, "keep")

        Dim prev_s As New s()
        prev_s.a = "keep"
        prev_s.c = True
        assertion.is_false(struct.assemble(New Object() {"x", "not-a-vector", False}, prev_s))
        assertion.equal(prev_s.a, "keep")
        assertion.is_true(prev_s.c)

        Dim sv As New s_with_private(1, 999)
        assertion.is_true(struct.assemble(New Object() {42}, sv))
        assertion.equal(sv.a, 42)
        assertion.equal(sv.get_hidden(), 0)
    End Sub

    Private Structure s_with_asserting_ctor
        Public ReadOnly a As Double
        Public ReadOnly b As Double

        Public Sub New(ByVal a As Double, ByVal b As Double)
            assert(a > 0 OrElse b > 0)
            Me.a = a
            Me.b = b
        End Sub
    End Structure

    <test>
    Private Shared Sub assemble_value_type_does_not_invoke_parameterized_constructor()
        Dim src As New s_with_asserting_ctor(0.25, 0.75)
        Dim vs() As struct.variable = Nothing
        assertion.is_true(struct.disassemble(src, vs))
        assertion.equal(array_size_i(vs), 2)
        Dim dst As s_with_asserting_ctor = Nothing
        assertion.is_true(struct.assemble(vs, dst))
        assertion.equal(dst.a, 0.25)
        assertion.equal(dst.b, 0.75)
    End Sub

    <test>
    Private Shared Sub disassemble_null_reference_returns_false()
        Dim vs() As struct.variable = Nothing
        assertion.is_false(struct.disassemble(DirectCast(Nothing, c), vs))
        assertion.is_null(vs)
        assertion.is_false(struct.disassemble(DirectCast(Nothing, c3), vs))
        assertion.is_null(vs)
    End Sub

    Private Sub New()
    End Sub
End Class
