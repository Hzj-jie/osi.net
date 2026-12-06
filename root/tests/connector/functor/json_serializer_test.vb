
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class json_serializer_test
    <test>
    Private Shared Sub predefined_types()
        assertion.equal(json_serializer.to_str("ABC"), """ABC""")
        assertion.equal(json_serializer.to_str(True), "True")
        assertion.equal(json_serializer.to_str(100), "100")
        assertion.equal(json_serializer.to_str(100.11), "100.11")
    End Sub

    <test>
    Private Shared Sub type_cases()
        assertion.equal(type_json_serializer.r.to_str("ABC"), """ABC""")
        assertion.equal(type_json_serializer.r.to_str(True), "True")
        assertion.equal(type_json_serializer.r.to_str(100), "100")
        assertion.equal(type_json_serializer.r.to_str(100.11), "100.11")
    End Sub

    <test>
    Private Shared Sub arrays()
        assertion.equal(json_serializer.to_str({"ABC", "BCD"}), "[""ABC"",""BCD""]")
        assertion.equal(json_serializer.to_str({True, False}), "[True,False]")
        assertion.equal(json_serializer.to_str({100, 200}), "[100,200]")
        assertion.equal(json_serializer.to_str({100.11, 100.12}), "[100.11,100.12]")
    End Sub

    <test>
    Private Shared Sub mixed_arrays()
        assertion.equal(json_serializer.to_str(New Object() {"ABC", True, 100, 100.12}),
                        "[""ABC"",True,100,100.12]")
    End Sub

    <test>
    Private Shared Sub type_arrays()
        assertion.equal(type_json_serializer.r.to_str({"ABC", "BCD"}), "[""ABC"",""BCD""]")
        assertion.equal(type_json_serializer.r.to_str({True, False}), "[True,False]")
        assertion.equal(type_json_serializer.r.to_str({100, 200}), "[100,200]")
        assertion.equal(type_json_serializer.r.to_str({100.11, 100.12}), "[100.11,100.12]")
    End Sub

    <test>
    Private Shared Sub type_mixed_arrays()
        assertion.equal(type_json_serializer.r.to_str(New Object() {"ABC", True, 100, 100.12}),
                        "[""ABC"",True,100,100.12]")
    End Sub

    <test>
    Private Shared Sub null_arrays_and_containers()
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, Int32())), "[]")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, String())), "[]")

        Dim v As New vector(Of Int32)()
        assertion.equal(json_serializer.to_str(v), "[]")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, vector(Of Int32))), "[]")

        Dim m As New map(Of String, Int32)()
        assertion.equal(json_serializer.to_str(m), "{}")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, map(Of String, Int32))), "{}")
    End Sub

    Private NotInheritable Class registered_struct_class
        Public ReadOnly a As String
        Public ReadOnly b As Int32
        Public ReadOnly c As Boolean

        Shared Sub New()
            struct(Of registered_struct_class).register()
        End Sub

        Public Sub New(ByVal a As String, ByVal b As Int32, ByVal c As Boolean)
            Me.a = a
            Me.b = b
            Me.c = c
        End Sub
    End Class

    Private Structure registered_struct_value
        Public ReadOnly x As Int32
        Public ReadOnly y As String

        Shared Sub New()
            struct(Of registered_struct_value).register()
        End Sub

        Public Sub New(ByVal x As Int32, ByVal y As String)
            Me.x = x
            Me.y = y
        End Sub
    End Structure

    <test>
    Private Shared Sub registered_struct_includes_field_names()
        assertion.equal(json_serializer.to_str(New registered_struct_class("hello", 42, True)),
                        "{""a"":""hello"",""b"":42,""c"":True}")
        assertion.equal(json_serializer.to_str(New registered_struct_value(7, "ok")),
                        "{""x"":7,""y"":""ok""}")
    End Sub

    Private NotInheritable Class unserializable_type
    End Class

    <test>
    Private Shared Sub arrays_with_null_elements()
        assertion.equal(json_serializer.to_str(New Object() {"ABC", Nothing, 100}),
                        "[""ABC"",null,100]")
        assertion.equal(json_serializer.to_str(New String() {"A", Nothing, "B"}),
                        "[""A"",null,""B""]")
        assertion.equal(json_serializer.to_str(New Object() {Nothing}), "[null]")
        assertion.equal(json_serializer.to_str(New String() {Nothing}), "[null]")
        assertion.equal(type_json_serializer.r.to_str(New Object() {"ABC", Nothing, 100}),
                        "[""ABC"",null,100]")
        assertion.equal(type_json_serializer.r.to_str(New String() {"A", Nothing, "B"}),
                        "[""A"",null,""B""]")

        Using w As New StringWriter()
            assertion.is_false(json_serializer.to_str(New Object() {New unserializable_type()}, w))
        End Using
    End Sub

    Private NotInheritable Class registered_empty_struct_class
        Shared Sub New()
            struct(Of registered_empty_struct_class).register()
        End Sub
    End Class

    Private NotInheritable Class registered_outer_struct_class
        Public ReadOnly inner As registered_struct_class
        Public ReadOnly tag As String

        Shared Sub New()
            struct(Of registered_outer_struct_class).register()
        End Sub

        Public Sub New(ByVal inner As registered_struct_class, ByVal tag As String)
            Me.inner = inner
            Me.tag = tag
        End Sub
    End Class

    <test>
    Private Shared Sub registered_struct_null_serializes_as_null()
        assertion.equal(json_serializer.to_str(New registered_empty_struct_class()), "{}")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, registered_empty_struct_class)), "null")
        assertion.equal(json_serializer.to_str(New registered_struct_class("a", 1, False)),
                        "{""a"":""a"",""b"":1,""c"":False}")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, registered_struct_class)), "null")
        assertion.equal(json_serializer.to_str(New registered_outer_struct_class(Nothing, "t")),
                        "{""inner"":null,""tag"":""t""}")
        assertion.equal(json_serializer.to_str(DirectCast(Nothing, registered_outer_struct_class)), "null")
    End Sub

    Private NotInheritable Class failing_json_type
        Shared Sub New()
            json_serializer.register(
                Function(ByVal i As failing_json_type, ByVal o As StringWriter) As Boolean
                    Return False
                End Function)
        End Sub
    End Class

    Private NotInheritable Class registered_failing_field_struct
        Public ReadOnly bad As failing_json_type

        Shared Sub New()
            struct(Of registered_failing_field_struct).register()
        End Sub

        Public Sub New(ByVal bad As failing_json_type)
            Me.bad = bad
        End Sub
    End Class

    Private NotInheritable Class registered_unserializable_field_struct
        Public ReadOnly bad As unserializable_type

        Shared Sub New()
            struct(Of registered_unserializable_field_struct).register()
        End Sub

        Public Sub New(ByVal bad As unserializable_type)
            Me.bad = bad
        End Sub
    End Class

    <test>
    Private Shared Sub to_str_propagates_failure_from_registered_serializer_and_struct()
        Using w As New StringWriter()
            assertion.is_false(json_serializer.to_str(
                New registered_failing_field_struct(New failing_json_type()), w))
            assertion.is_false(json_serializer.to_str(
                New registered_unserializable_field_struct(New unserializable_type()), w))
            assertion.is_false(json_serializer.to_str(New failing_json_type(), w))
            assertion.is_false(json_serializer.to_str(vector.emplace_of(New failing_json_type()), w))
            assertion.is_false(json_serializer.to_str(pair.emplace_of("k", New failing_json_type()), w))
        End Using
    End Sub

    <test>
    Private Shared Sub multidimensional_and_nonzero_lower_bound_arrays()
        Dim arr2d(,) As Int32 = {{1, 2}, {3, 4}}
        assertion.equal(json_serializer.to_str(arr2d), "[[1,2],[3,4]]")
        assertion.equal(type_json_serializer.r.to_str(arr2d), "[[1,2],[3,4]]")

        Dim arr3d(,,) As String = {{{"a", Nothing}, {"b", "c"}}}
        assertion.equal(json_serializer.to_str(arr3d), "[[[""a"",null],[""b"",""c""]]]")
        assertion.equal(type_json_serializer.r.to_str(arr3d), "[[[""a"",null],[""b"",""c""]]]")

        Dim empty_0x2 As System.Array = System.Array.CreateInstance(GetType(Int32), {0, 2})
        assertion.equal(json_serializer.to_str(empty_0x2), "[]")
        assertion.equal(type_json_serializer.r.to_str(empty_0x2), "[]")

        Dim empty_2x0 As System.Array = System.Array.CreateInstance(GetType(Int32), {2, 0})
        assertion.equal(json_serializer.to_str(empty_2x0), "[[],[]]")
        assertion.equal(type_json_serializer.r.to_str(empty_2x0), "[[],[]]")

        Dim nz1d As System.Array = System.Array.CreateInstance(GetType(Int32), {2}, {5})
        nz1d.SetValue(10, 5)
        nz1d.SetValue(20, 6)
        assertion.equal(json_serializer.to_str(nz1d), "[10,20]")
        assertion.equal(type_json_serializer.r.to_str(nz1d), "[10,20]")

        Dim nz1d_empty As System.Array = System.Array.CreateInstance(GetType(Int32), {0}, {5})
        assertion.equal(json_serializer.to_str(nz1d_empty), "[]")
        assertion.equal(type_json_serializer.r.to_str(nz1d_empty), "[]")

        Dim nz2d As System.Array = System.Array.CreateInstance(GetType(Int32), {2, 2}, {-2, 3})
        nz2d.SetValue(1, -2, 3)
        nz2d.SetValue(2, -2, 4)
        nz2d.SetValue(3, -1, 3)
        nz2d.SetValue(4, -1, 4)
        assertion.equal(json_serializer.to_str(nz2d), "[[1,2],[3,4]]")
        assertion.equal(type_json_serializer.r.to_str(nz2d), "[[1,2],[3,4]]")

        Dim obj2d(,) As Object = {{1, Nothing}, {"x", True}}
        assertion.equal(json_serializer.to_str(obj2d), "[[1,null],[""x"",True]]")
        assertion.equal(type_json_serializer.r.to_str(obj2d), "[[1,null],[""x"",True]]")

        Dim bad2d(,) As Object = {{1, 2}, {3, New unserializable_type()}}
        Using w As New StringWriter()
            assertion.is_false(json_serializer.to_str(bad2d, w))
            assertion.is_false(type_json_serializer.r.to_str(bad2d.GetType(), False, bad2d, w))
        End Using
    End Sub

    Private NotInheritable Class bytes_only_type
        Public ReadOnly v As Int32

        Shared Sub New()
            bytes_serializer.fixed.register(Of bytes_only_type)(
                Function(ByVal i As bytes_only_type, ByVal o As MemoryStream) As Boolean
                    Return bytes_serializer.append_to(i.v, o)
                End Function,
                Function(ByVal i As MemoryStream, ByRef o As bytes_only_type) As Boolean
                    Dim x As Int32 = 0
                    If Not bytes_serializer.consume_from(i, x) Then
                        Return False
                    End If
                    o = New bytes_only_type(x)
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <test>
    Private Shared Sub unregistered_type_returns_false_without_recursion()
        Using w As New StringWriter()
            assertion.is_false(json_serializer.to_str(New unserializable_type(), w))
            assertion.equal(w.ToString(), "")
        End Using

        Dim keep_u As New unserializable_type()
        Dim u As unserializable_type = keep_u
        assertion.is_false(json_serializer.from_str("{}", u))
        assertion.reference_equal(u, keep_u)

        Using w As New StringWriter()
            assertion.is_false(json_serializer.to_str(vector.emplace_of(New unserializable_type()), w))
            assertion.is_false(json_serializer.to_str(pair.emplace_of("k", New unserializable_type()), w))
        End Using

        Using w As New StringWriter()
            assertion.is_false(json_serializer.to_str(New bytes_only_type(7), w))
            assertion.equal(w.ToString(), "")
        End Using

        Dim keep_b As New bytes_only_type(9)
        Dim b As bytes_only_type = keep_b
        assertion.is_false(json_serializer.from_str("{}", b))
        assertion.reference_equal(b, keep_b)
    End Sub

    Private NotInheritable Class lazy_inner_struct
        Public ReadOnly v As Int32

        Shared Sub New()
            struct(Of lazy_inner_struct).register()
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class lazy_outer_struct
        Public ReadOnly inner As lazy_inner_struct
        Public ReadOnly tag As String

        Shared Sub New()
            struct(Of lazy_outer_struct).register()
        End Sub

        Public Sub New(ByVal inner As lazy_inner_struct, ByVal tag As String)
            Me.inner = inner
            Me.tag = tag
        End Sub
    End Class

    <test>
    Private Shared Sub lazy_null_nested_struct_serializes()
        assertion.equal(json_serializer.to_str(New lazy_outer_struct(Nothing, "lazy")),
                        "{""inner"":null,""tag"":""lazy""}")
    End Sub

    Private Sub New()
    End Sub
End Class
