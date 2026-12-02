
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

    Private Sub New()
    End Sub
End Class
