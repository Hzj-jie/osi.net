
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class equal_test
    Inherits [case]

    Private Shared Function basic_cases() As Boolean
        assertion.is_true(equal(1, 1))
        assertion.is_false(equal(1, 10))
        assertion.is_true(equal(True, True))
        assertion.is_true(equal(default_str, default_str))
        assertion.is_true(equal([default](Of Object).null, default_str))
        assertion.is_true(equal(1, 1.0))
        Return True
    End Function

    Private Class test_class
        Implements IEquatable(Of test_class)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As test_class) As Boolean _
                                        Implements IEquatable(Of test_class).Equals
            If other Is Nothing Then
                Return False
            Else
                Return v = other.v
            End If
        End Function
    End Class

    Private Class test_class2
        Implements IEquatable(Of Object), IEquatable(Of test_class)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As test_class) As Boolean _
            Implements IEquatable(Of test_class).Equals
            If other Is Nothing Then
                Return False
            Else
                Return v = other.v
            End If
        End Function

        Public Overloads Function Equals(ByVal obj As Object) As Boolean Implements IEquatable(Of Object).Equals
            If TypeOf obj Is test_class2 Then
                Return v = direct_cast(Of test_class2)(obj).v
            ElseIf TypeOf obj Is test_class Then
                Return v = direct_cast(Of test_class)(obj).v
            Else
                Return False
            End If
        End Function
    End Class

    Private Shared Function iequality_case() As Boolean
        assertion.is_true(equal(New test_class(1), New test_class(1)))
        assertion.is_false(equal(New test_class(10), New test_class(2)))
        assertion.is_false(equal(Of test_class, test_class)(New test_class(10), Nothing))
        assertion.is_true(equal(New test_class(10), New test_class2(10)))
        assertion.is_false(equal(New test_class(10), New test_class2(101)))
        assertion.is_true(equal(New test_class2(10), New test_class(10)))
        assertion.is_false(equal(New test_class2(101), New test_class(10)))
        assertion.is_true(equal(direct_cast(Of Object)(New test_class2(10)), New test_class(10)))
        assertion.is_true(equal(direct_cast(Of Object)(New test_class2(10)),
                          direct_cast(Of Object)(New test_class(10))))
        assertion.is_true(equal(New test_class2(10), direct_cast(Of Object)(New test_class(10))))
        assertion.is_false(equal(direct_cast(Of Object)(New test_class2(101)), New test_class(10)))
        assertion.is_false(equal(direct_cast(Of Object)(New test_class2(101)),
                           direct_cast(Of Object)(New test_class(10))))
        assertion.is_false(equal(New test_class2(10), direct_cast(Of Object)(New test_class(101))))
        Return True
    End Function

    Private Class test_class3
        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            If TypeOf obj Is test_class3 Then
                Return v = direct_cast(Of test_class3)(obj).v
            Else
                Return False
            End If
        End Function
    End Class

    Private Shared Function object_equals_case() As Boolean
        assertion.is_true(equal(New test_class3(10), New test_class3(10)))
        assertion.is_false(equal(New test_class3(10), New test_class3(101)))
        Return True
    End Function

    Private Structure test_structure
        Public a As Int32
        Public b As Int32
        Public c As Boolean

        Public Sub New(ByVal a As Int32, ByVal b As Int32, ByVal c As Boolean)
            Me.a = a
            Me.b = b
            Me.c = c
        End Sub
    End Structure

    Private Shared Function value_type_equals_case() As Boolean
        assertion.is_true(equal(New test_structure(1, 1, True), New test_structure(1, 1, True)))
        assertion.is_true(equal(New test_structure(-1, -1, False), New test_structure(-1, -1, False)))
        assertion.is_false(equal(New test_structure(-1, -1, False), New test_structure(-1, -1, True)))
        Return True
    End Function

    Private Interface iequatable_inf
        Inherits IEquatable(Of iequatable_inf)

        Function value() As Int32
    End Interface

    Private NotInheritable Class iequatable_inf_impl
        Implements iequatable_inf

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function value() As Int32 Implements iequatable_inf.value
            Return v
        End Function

        Public Overloads Function Equals(ByVal other As iequatable_inf) As Boolean _
                                        Implements IEquatable(Of iequatable_inf).Equals
            Return Not other Is Nothing AndAlso v = other.value()
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return False
        End Function
    End Class

    Private Interface iequatable_obj_inf
        Inherits IEquatable(Of Object)

        Function value() As Int32
    End Interface

    Private NotInheritable Class iequatable_obj_impl
        Implements iequatable_obj_inf

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function value() As Int32 Implements iequatable_obj_inf.value
            Return v
        End Function

        Public Function eq_obj(ByVal obj As Object) As Boolean Implements IEquatable(Of Object).Equals
            Dim other As iequatable_obj_inf = TryCast(obj, iequatable_obj_inf)
            Return Not other Is Nothing AndAlso v = other.value()
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return False
        End Function
    End Class

    Private Shared Function interface_iequatable_case() As Boolean
        Dim a As iequatable_inf = New iequatable_inf_impl(7)
        Dim b As iequatable_inf = New iequatable_inf_impl(7)
        Dim c As iequatable_inf = New iequatable_inf_impl(8)
        assertion.is_true(equal(a, b))
        assertion.is_false(equal(a, c))

        Dim ea As IEquatable(Of iequatable_inf) = a
        assertion.is_true(equal(ea, b))
        assertion.is_false(equal(ea, c))
        assertion.is_true(equal(b, ea))
        assertion.is_false(equal(c, ea))

        Dim oa As iequatable_obj_inf = New iequatable_obj_impl(11)
        Dim ob As iequatable_obj_inf = New iequatable_obj_impl(11)
        Dim oc As iequatable_obj_inf = New iequatable_obj_impl(12)
        assertion.is_true(equal(oa, ob))
        assertion.is_false(equal(oa, oc))
        Return True
    End Function

    Private Class eq_base
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Class eq_derived
        Inherits eq_base

        Public Sub New(ByVal v As Int32)
            MyBase.New(v)
        End Sub
    End Class

    Private Shared Function equaler_inheritance_case() As Boolean
        equaler(Of eq_derived, eq_base).register(
            Function(ByVal i As eq_derived, ByVal j As eq_base) As Boolean
                Return i.v = j.v
            End Function)
        Try
            assertion.is_true(equaler(Of eq_derived, eq_base).defined())
            assertion.is_true(equaler(Of eq_base, eq_derived).defined())
            assertion.is_true(type_equaler.defined(GetType(eq_derived), GetType(eq_base)))
            assertion.is_true(type_equaler.defined(GetType(eq_base), GetType(eq_derived)))
            assertion.is_true(equal(New eq_derived(5), New eq_base(5)))
            assertion.is_false(equal(New eq_derived(5), New eq_base(6)))
            assertion.is_true(equal(New eq_base(5), New eq_derived(5)))
            assertion.is_false(equal(New eq_base(5), New eq_derived(6)))
        Finally
            equaler(Of eq_derived, eq_base).unregister()
        End Try
        assertion.is_false(equaler(Of eq_derived, eq_base).defined())
        assertion.is_false(equaler(Of eq_base, eq_derived).defined())
        assertion.is_false(type_equaler.defined(GetType(eq_derived), GetType(eq_base)))
        assertion.is_false(type_equaler.defined(GetType(eq_base), GetType(eq_derived)))
        Return True
    End Function

    Private Class eq_a
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Class eq_b
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Shared Function runtime_and_object_equaler_case() As Boolean
        assertion.is_false(runtime_equal(CObj(1), CObj("abc")))
        assertion.is_true(runtime_equal(CObj(1), CObj(1L)))
        assertion.is_false(runtime_equal(CObj(1), CObj(2L)))

        equaler(Of eq_a, eq_b).register(Function(ByVal i As eq_a, ByVal j As eq_b) As Boolean
                                            Return i.v = j.v
                                        End Function)
        Try
            Dim a1 As New eq_a(7)
            Dim b1 As New eq_b(7)
            Dim b2 As New eq_b(8)
            assertion.is_true(equal(CObj(a1), CObj(b1)))
            assertion.is_false(equal(CObj(a1), CObj(b2)))
            assertion.is_true(equal(CObj(b1), CObj(a1)))
            assertion.is_false(equal(CObj(b2), CObj(a1)))
            assertion.is_true(equal(Of Object, eq_b)(CObj(a1), b1))
            assertion.is_false(equal(Of Object, eq_b)(CObj(a1), b2))
            assertion.is_true(equal(Of eq_a, Object)(a1, CObj(b1)))
            assertion.is_false(equal(Of eq_a, Object)(a1, CObj(b2)))
            assertion.is_true(equal(Of Object, eq_a)(CObj(b1), a1))
            assertion.is_false(equal(Of eq_b, Object)(b2, CObj(a1)))
            assertion.is_true(runtime_equal(CObj(a1), CObj(b1)))
            assertion.is_false(runtime_equal(CObj(a1), CObj(b2)))
            assertion.is_true(runtime_equal(CObj(b1), CObj(a1)))
            assertion.is_false(runtime_equal(CObj(b2), CObj(a1)))
        Finally
            equaler(Of eq_a, eq_b).unregister()
        End Try
        Return True
    End Function

    Private NotInheritable Class obj_equatable_target
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class obj_equatable_only
        Implements IEquatable(Of Object)

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function eq_obj(ByVal obj As Object) As Boolean Implements IEquatable(Of Object).Equals
            Dim t As obj_equatable_target = TryCast(obj, obj_equatable_target)
            Return Not t Is Nothing AndAlso v = t.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return False
        End Function
    End Class

    Private Shared Function runtime_iequatable_of_object_case() As Boolean
        Dim c As New obj_equatable_only(17)
        Dim t_eq As New obj_equatable_target(17)
        Dim t_ne As New obj_equatable_target(18)

        assertion.is_true(equal(c, t_eq))
        assertion.is_false(equal(c, t_ne))
        assertion.is_true(equal(t_eq, c))
        assertion.is_false(equal(t_ne, c))
        assertion.is_true(equal(CObj(c), CObj(t_eq)))
        assertion.is_false(equal(CObj(c), CObj(t_ne)))
        assertion.is_true(equal(CObj(t_eq), CObj(c)))
        assertion.is_false(equal(CObj(t_ne), CObj(c)))
        assertion.is_true(equal(Of Object, obj_equatable_target)(CObj(c), t_eq))
        assertion.is_false(equal(Of Object, obj_equatable_target)(CObj(c), t_ne))
        assertion.is_true(equal(Of obj_equatable_target, Object)(t_eq, CObj(c)))
        assertion.is_false(equal(Of obj_equatable_target, Object)(t_ne, CObj(c)))
        Return True
    End Function

    Private Structure lazy_eq_struct
        Public id As Int32
        Public data() As Byte

        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_eq_struct, ByVal j As lazy_eq_struct) As Boolean
                                 Return i.id = j.id AndAlso equal(i.data, j.data)
                             End Function)
        End Sub
    End Structure

    Private Structure lazy_eq_direct_struct
        Public data() As Byte

        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_eq_direct_struct, ByVal j As lazy_eq_direct_struct) As Boolean
                                 Return equal(i.data, j.data)
                             End Function)
        End Sub
    End Structure

    Private NotInheritable Class lazy_eq_defined_class
        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_eq_defined_class, ByVal j As lazy_eq_defined_class) As Boolean
                                 Return True
                             End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_eq_ref_class
        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_eq_ref_class, ByVal j As lazy_eq_ref_class) As Boolean
                                 Return True
                             End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_eq_left
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class lazy_eq_right
        Public ReadOnly v As Int32

        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_eq_left, ByVal j As lazy_eq_right) As Boolean
                                 Return i.v = j.v
                             End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Shared Function lazy_equaler_case() As Boolean
        Dim s1 As lazy_eq_struct
        s1.id = 3
        s1.data = New Byte() {1, 2}
        Dim s2 As lazy_eq_struct
        s2.id = 3
        s2.data = New Byte() {1, 2}
        Dim s3 As lazy_eq_struct
        s3.id = 3
        s3.data = New Byte() {1, 3}
        assertion.is_true(equal(s1, s2))
        assertion.is_false(equal(s1, s3))

        Dim d1 As lazy_eq_direct_struct
        d1.data = New Byte() {9, 8}
        Dim d2 As lazy_eq_direct_struct
        d2.data = New Byte() {9, 8}
        assertion.is_true(equaler(Of lazy_eq_direct_struct, lazy_eq_direct_struct).equal(d1, d2))

        assertion.is_true(equaler(Of lazy_eq_defined_class, lazy_eq_defined_class).defined())
        assertion.is_not_null(equaler(Of lazy_eq_ref_class, lazy_eq_ref_class).ref())

        assertion.is_true(equaler(Of lazy_eq_left, lazy_eq_right).defined())
        assertion.is_true(equaler(Of lazy_eq_right, lazy_eq_left).defined())
        assertion.is_not_null(equaler(Of lazy_eq_left, lazy_eq_right).ref())
        assertion.is_true(equal(New lazy_eq_left(5), New lazy_eq_right(5)))
        assertion.is_false(equal(New lazy_eq_left(5), New lazy_eq_right(6)))
        Return True
    End Function

    Private NotInheritable Class arg_ex_comparable
        Implements IComparable

        Private ReadOnly eq_result As Boolean

        Public Sub New(ByVal eq_result As Boolean)
            Me.eq_result = eq_result
        End Sub

        Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
            Throw New ArgumentException("incompatible type")
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return eq_result
        End Function
    End Class

    Private NotInheritable Class invalid_op_comparable
        Implements IComparable

        Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
            Throw New InvalidOperationException("compare failure")
        End Function
    End Class

    Private NotInheritable Class assert_fail_comparable
        Implements IComparable

        Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
            assert(False)
            Return 0
        End Function
    End Class

    Private Shared Function runtime_compare_exception_case() As Boolean
        Dim other As New Object()
        assertion.is_false(runtime_equal(New arg_ex_comparable(False), other))
        assertion.is_true(runtime_equal(New arg_ex_comparable(True), other))
        assertion.is_false(runtime_equal(other, New arg_ex_comparable(False)))

        assertion.thrown(Of InvalidOperationException)(
            Sub()
                runtime_equal(New invalid_op_comparable(), other)
            End Sub)
        assertion.thrown(Of InvalidOperationException)(
            Sub()
                runtime_equal(other, New invalid_op_comparable())
            End Sub)

        assertion.death(
            Sub()
                runtime_equal(New assert_fail_comparable(), other)
            End Sub)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return basic_cases() AndAlso
               iequality_case() AndAlso
               object_equals_case() AndAlso
               value_type_equals_case() AndAlso
               interface_iequatable_case() AndAlso
               equaler_inheritance_case() AndAlso
               runtime_and_object_equaler_case() AndAlso
               runtime_iequatable_of_object_case() AndAlso
               lazy_equaler_case() AndAlso
               runtime_compare_exception_case()
    End Function
End Class
