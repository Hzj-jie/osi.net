
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_comparer_test
    <test>
    <repeat(10000)>
    Private Shared Sub int_case()
        Dim x As Int32 = 0
        Dim y As Int32 = 0
        x = rnd_int()
        y = rnd_int()

        assertion.equal(compare(x, y), type_comparer.compare(GetType(Int32), GetType(Int32), x, y))
        assertion.equal(type_comparer.compare(GetType(Int32), GetType(Int32), x, x), 0)
        assertion.equal(type_comparer.compare(GetType(Int32), GetType(Int32), y, y), 0)

        assertion.equal(compare(x, y), type_comparer.infer_compare(x, y))
        assertion.equal(type_comparer.infer_compare(x, x), 0)
        assertion.equal(type_comparer.infer_compare(y, y), 0)
    End Sub

    <test>
    <repeat(10000)>
    Private Shared Sub string_case()
        Dim x As String = Nothing
        Dim y As String = Nothing
        x = rnd_utf8_chars(rnd_int(10, 1000))
        y = rnd_utf8_chars(rnd_int(10, 1000))

        assertion.equal(compare(x, y), type_comparer.compare(GetType(String), GetType(String), x, y))
        assertion.equal(type_comparer.compare(GetType(String), GetType(String), x, x), 0)
        assertion.equal(type_comparer.compare(GetType(String), GetType(String), y, y), 0)

        assertion.equal(compare(x, y), type_comparer.infer_compare(x, y))
        assertion.equal(type_comparer.infer_compare(x, x), 0)
        assertion.equal(type_comparer.infer_compare(y, y), 0)
    End Sub

    Private NotInheritable Class non_null_comparable
        Public ReadOnly v As Int32

        Shared Sub New()
            comparer.register(Function(ByVal i As non_null_comparable, ByVal j As non_null_comparable) As Int32
                                  assert(Not i Is Nothing)
                                  assert(Not j Is Nothing)
                                  Return compare(i.v, j.v)
                              End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class unregistered_type
    End Class

    <test>
    Private Shared Sub handles_null_arguments_without_invoking_registered_comparer()
        Dim o As Int32 = 0

        assertion.is_true(type_comparer.compare(GetType(String), GetType(String), Nothing, "", o))
        assertion.equal(o, -1)
        assertion.equal(type_comparer.compare(GetType(String), GetType(String), Nothing, ""), compare(DirectCast(Nothing, String), ""))
        assertion.equal(type_comparer.compare(GetType(String), GetType(String), "", Nothing), 1)
        assertion.equal(type_comparer.compare(GetType(String), GetType(String), Nothing, Nothing), 0)

        assertion.is_true(type_comparer.compare(GetType(Byte()), GetType(Byte()), Nothing, New Byte() {}, o))
        assertion.equal(o, -1)
        assertion.equal(type_comparer.compare(GetType(Byte()), GetType(Byte()), New Byte() {}, Nothing), 1)
        assertion.equal(type_comparer.compare(GetType(Byte()), GetType(Byte()), Nothing, Nothing), 0)

        assertion.is_true(type_comparer.compare(GetType(IPAddress), GetType(IPAddress), Nothing, IPAddress.Loopback, o))
        assertion.equal(o, -1)
        assertion.equal(type_comparer.compare(GetType(IPAddress), GetType(IPAddress), IPAddress.Loopback, Nothing), 1)
        assertion.equal(type_comparer.compare(GetType(IPAddress), GetType(IPAddress), Nothing, Nothing), 0)

        Dim a As New non_null_comparable(1)
        Dim b As New non_null_comparable(2)
        assertion.is_true(type_comparer.compare(GetType(non_null_comparable), GetType(non_null_comparable), Nothing, a, o))
        assertion.equal(o, -1)
        assertion.equal(type_comparer.compare(GetType(non_null_comparable), GetType(non_null_comparable), a, Nothing), 1)
        assertion.equal(type_comparer.compare(GetType(non_null_comparable), GetType(non_null_comparable), Nothing, Nothing), 0)
        assertion.equal(type_comparer.compare(GetType(non_null_comparable), GetType(non_null_comparable), a, b), -1)

        ' Unregistered pair must still return False from 5-arg compare even with Nothing operands.
        assertion.is_false(type_comparer.compare(GetType(unregistered_type), GetType(unregistered_type), Nothing, Nothing, o))
        assertion.equal(type_comparer.compare(GetType(unregistered_type), GetType(unregistered_type), Nothing, New unregistered_type()), -1)
    End Sub

    Private NotInheritable Class lazy_defined_class
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_defined_class, ByVal j As lazy_defined_class) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_ref_class
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_ref_class, ByVal j As lazy_ref_class) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_compare_class
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_compare_class, ByVal j As lazy_compare_class) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_cross_left
    End Class

    Private NotInheritable Class lazy_cross_right
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cross_left, ByVal j As lazy_cross_right) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private Structure lazy_struct
        Public data() As Byte

        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_struct, ByVal j As lazy_struct) As Int32
                                  Return compare(i.data, j.data)
                              End Function)
        End Sub
    End Structure

    <test>
    Private Shared Sub lazy_lookup_and_invalid_types()
        assertion.is_true(type_comparer.defined(GetType(lazy_defined_class), GetType(lazy_defined_class)))
        assertion.is_not_null(type_comparer.ref(GetType(lazy_ref_class), GetType(lazy_ref_class)))

        Dim o As Int32 = 42
        assertion.is_true(type_comparer.compare(GetType(lazy_compare_class), GetType(lazy_compare_class), Nothing, Nothing, o))
        assertion.equal(o, 0)

        assertion.is_true(type_comparer.defined(GetType(lazy_cross_left), GetType(lazy_cross_right)))

        Dim s1 As lazy_struct
        s1.data = New Byte() {1, 2}
        Dim s2 As lazy_struct
        s2.data = New Byte() {1, 2}
        Dim s3 As lazy_struct
        s3.data = New Byte() {1, 3}
        assertion.is_true(type_comparer.compare(GetType(lazy_struct), GetType(lazy_struct), s1, s2, o))
        assertion.equal(o, 0)
        assertion.is_true(type_comparer.compare(GetType(lazy_struct), GetType(lazy_struct), s1, s3, o))
        assertion.less(o, 0)

        Dim invalid_types() As Type = {
            Nothing,
            GetType(System.Collections.Generic.List(Of )),
            GetType(Int32).MakeByRefType(),
            GetType(Int32).MakePointerType(),
            GetType(System.Void)
        }
        For Each bad As Type In invalid_types
            assertion.is_false(type_comparer.defined(bad, GetType(Int32)))
            assertion.is_false(type_comparer.defined(GetType(Int32), bad))
            assertion.is_null(type_comparer.ref(bad, GetType(Int32)))
            assertion.is_null(type_comparer.ref(GetType(Int32), bad))
            o = 42
            assertion.is_false(type_comparer.compare(bad, GetType(Int32), Nothing, Nothing, o))
            assertion.equal(o, 42)
            assertion.is_false(type_comparer.compare(GetType(Int32), bad, Nothing, Nothing, o))
            assertion.equal(o, 42)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
