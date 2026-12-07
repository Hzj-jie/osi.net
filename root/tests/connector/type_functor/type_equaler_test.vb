
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_equaler_test
    <test>
    <repeat(10000)>
    Private Shared Sub int_case()
        Dim x As Int32 = 0
        Dim y As Int32 = 0
        x = rnd_int()
        y = rnd_int()
        assertion.equal(equal(x, y), type_equaler.equal(GetType(Int32), GetType(Int32), x, y))
        assertion.equal(type_equaler.equal(GetType(Int32), GetType(Int32), x, x), True)
        assertion.equal(type_equaler.equal(GetType(Int32), GetType(Int32), y, y), True)

        assertion.equal(equal(x, y), type_equaler.infer_equal(x, y))
        assertion.equal(type_equaler.infer_equal(x, x), True)
        assertion.equal(type_equaler.infer_equal(y, y), True)
    End Sub

    <test>
    <repeat(10000)>
    Private Shared Sub string_case()
        Dim x As String = Nothing
        Dim y As String = Nothing
        x = rnd_utf8_chars(rnd_int(10, 1000))
        y = rnd_utf8_chars(rnd_int(10, 1000))
        assertion.equal(equal(x, y), type_equaler.equal(GetType(String), GetType(String), x, y))
        assertion.equal(type_equaler.equal(GetType(String), GetType(String), x, x), True)
        assertion.equal(type_equaler.equal(GetType(String), GetType(String), y, y), True)

        assertion.equal(equal(x, y), type_equaler.infer_equal(x, y))
        assertion.equal(type_equaler.infer_equal(x, x), True)
        assertion.equal(type_equaler.infer_equal(y, y), True)
    End Sub

    Private NotInheritable Class non_null_equatable
        Public ReadOnly v As Int32

        Shared Sub New()
            equaler.register(Function(ByVal i As non_null_equatable, ByVal j As non_null_equatable) As Boolean
                                 assert(Not i Is Nothing)
                                 assert(Not j Is Nothing)
                                 Return i.v = j.v
                             End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class unregistered_type
    End Class

    <test>
    Private Shared Sub handles_null_arguments_without_invoking_registered_equaler()
        Dim o As Boolean = False

        assertion.is_false(type_equaler.equal(GetType(String), GetType(String), Nothing, ""))
        assertion.is_false(type_equaler.equal(GetType(String), GetType(String), "", Nothing))
        assertion.is_true(type_equaler.equal(GetType(String), GetType(String), Nothing, Nothing))

        assertion.is_false(type_equaler.equal(GetType(Byte()), GetType(Byte()), Nothing, New Byte() {}))
        assertion.is_false(type_equaler.equal(GetType(Byte()), GetType(Byte()), New Byte() {}, Nothing))
        assertion.is_true(type_equaler.equal(GetType(Byte()), GetType(Byte()), Nothing, Nothing))

        assertion.is_false(type_equaler.equal(GetType(IPAddress), GetType(IPAddress), Nothing, IPAddress.Loopback))
        assertion.is_false(type_equaler.equal(GetType(IPAddress), GetType(IPAddress), IPAddress.Loopback, Nothing))
        assertion.is_true(type_equaler.equal(GetType(IPAddress), GetType(IPAddress), Nothing, Nothing))

        Dim a As New non_null_equatable(5)
        Dim b As New non_null_equatable(5)
        Dim c As New non_null_equatable(6)
        assertion.is_true(type_equaler.equal(GetType(non_null_equatable), GetType(non_null_equatable), Nothing, a, o))
        assertion.is_false(o)
        assertion.is_false(type_equaler.equal(GetType(non_null_equatable), GetType(non_null_equatable), a, Nothing))
        assertion.is_true(type_equaler.equal(GetType(non_null_equatable), GetType(non_null_equatable), Nothing, Nothing))
        assertion.is_true(type_equaler.equal(GetType(non_null_equatable), GetType(non_null_equatable), a, b))
        assertion.is_false(type_equaler.equal(GetType(non_null_equatable), GetType(non_null_equatable), a, c))

        assertion.is_false(type_equaler.equal(GetType(unregistered_type), GetType(unregistered_type), Nothing, Nothing, o))
        assertion.is_false(type_equaler.equal(GetType(unregistered_type), GetType(unregistered_type), Nothing, New unregistered_type()))
        assertion.is_true(type_equaler.equal(GetType(unregistered_type), GetType(unregistered_type), Nothing, Nothing))
    End Sub

    Private NotInheritable Class lazy_defined_class
        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_defined_class, ByVal j As lazy_defined_class) As Boolean
                                 Return True
                             End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_ref_class
        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_ref_class, ByVal j As lazy_ref_class) As Boolean
                                 Return True
                             End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_equal_class
        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_equal_class, ByVal j As lazy_equal_class) As Boolean
                                 Return True
                             End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_cross_left
    End Class

    Private NotInheritable Class lazy_cross_right
        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_cross_left, ByVal j As lazy_cross_right) As Boolean
                                 Return True
                             End Function)
        End Sub
    End Class

    Private Structure lazy_struct
        Public data() As Byte

        Shared Sub New()
            equaler.register(Function(ByVal i As lazy_struct, ByVal j As lazy_struct) As Boolean
                                 Return equal(i.data, j.data)
                             End Function)
        End Sub
    End Structure

    <test>
    Private Shared Sub lazy_lookup_and_invalid_types()
        assertion.is_true(type_equaler.defined(GetType(lazy_defined_class), GetType(lazy_defined_class)))
        assertion.is_not_null(type_equaler.ref(GetType(lazy_ref_class), GetType(lazy_ref_class)))

        Dim o As Boolean = False
        assertion.is_true(type_equaler.equal(GetType(lazy_equal_class), GetType(lazy_equal_class), Nothing, Nothing, o))
        assertion.is_true(o)

        assertion.is_true(type_equaler.defined(GetType(lazy_cross_left), GetType(lazy_cross_right)))

        Dim s1 As lazy_struct
        s1.data = New Byte() {1, 2}
        Dim s2 As lazy_struct
        s2.data = New Byte() {1, 2}
        Dim s3 As lazy_struct
        s3.data = New Byte() {1, 3}
        assertion.is_true(type_equaler.equal(GetType(lazy_struct), GetType(lazy_struct), s1, s2, o))
        assertion.is_true(o)
        assertion.is_true(type_equaler.equal(GetType(lazy_struct), GetType(lazy_struct), s1, s3, o))
        assertion.is_false(o)

        Dim invalid_types() As Type = {
            Nothing,
            GetType(System.Collections.Generic.List(Of )),
            GetType(Int32).MakeByRefType(),
            GetType(Int32).MakePointerType(),
            GetType(System.Void)
        }
        For Each bad As Type In invalid_types
            assertion.is_false(type_equaler.defined(bad, GetType(Int32)))
            assertion.is_false(type_equaler.defined(GetType(Int32), bad))
            assertion.is_null(type_equaler.ref(bad, GetType(Int32)))
            assertion.is_null(type_equaler.ref(GetType(Int32), bad))
            o = True
            assertion.is_false(type_equaler.equal(bad, GetType(Int32), Nothing, Nothing, o))
            assertion.is_true(o)
            assertion.is_false(type_equaler.equal(GetType(Int32), bad, Nothing, Nothing, o))
            assertion.is_true(o)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
