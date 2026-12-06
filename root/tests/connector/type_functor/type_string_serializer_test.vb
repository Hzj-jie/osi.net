
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_string_serializer_test
    <test>
    Private Shared Sub base_test()
        assertion.equal(type_string_serializer.r.to_str_or_null(GetType(UInt32), CUInt(100)), "100")
        assertion.equal(type_string_serializer.r.from_str_or_null(GetType(UInt32), "100"), CUInt(100))
        assertion.equal(type_string_serializer.r.to_str_or_null(GetType(Int32), 100), "100")
        assertion.equal(type_string_serializer.r.from_str_or_null(GetType(Int32), "100"), 100)
        assertion.equal(type_string_serializer.r.to_str_or_null(GetType(Int32), -100), "-100")
        assertion.equal(type_string_serializer.r.from_str_or_null(GetType(Int32), "-100"), -100)

        assertion.equal(type_string_serializer.r.to_str_or_null(GetType(Boolean), True), "True")
        assertion.equal(type_string_serializer.r.to_str_or_null(GetType(Boolean), False), "False")
        assertion.equal(type_string_serializer.r.from_str_or_null(GetType(Boolean), "True"), True)
        assertion.equal(type_string_serializer.r.from_str_or_null(GetType(Boolean), "False"), False)
    End Sub

    <test>
    Private Shared Sub unimplemented_test()
        Dim implemented As Boolean = True
        assertion.is_false(type_string_serializer.r.from_str(GetType(test_interface), implemented, "abc", Nothing))
        assertion.is_false(implemented)
    End Sub

    <test>
    Private Shared Sub null_type_returns_false()
        Dim s As string_serializer(Of Object) = Nothing
        assertion.is_false(type_string_serializer.r.serializer(Nothing, s))
        assertion.is_null(s)
        assertion.is_false(type_json_serializer.r.serializer(Nothing, s))
        assertion.is_null(s)

        Dim implemented As Boolean = True
        Using w As New StringWriter()
            assertion.is_false(type_json_serializer.r.to_str(Nothing, implemented, "abc", w))
        End Using
        assertion.is_false(implemented)
    End Sub

    <test>
    Private Shared Sub unregistered_type_or_default_and_or_null_do_not_assert()
        Dim u As New unregistered_class()
        assertion.equal(type_string_serializer.r.to_str_or_default(GetType(test_interface), u, "fallback"), "fallback")
        assertion.is_null(type_string_serializer.r.to_str_or_null(GetType(test_interface), u))
        assertion.equal(type_string_serializer.r.to_str_or_default(GetType(unregistered_class), u, "fallback"),
                        "fallback")
        assertion.equal(type_string_serializer.r.to_str_or_default(u, "fallback"), "fallback")
        assertion.is_null(type_string_serializer.r.to_str_or_null(u))
        assertion.equal(type_string_serializer.r.to_str_or_default(DirectCast(Nothing, Object), "fallback"), "fallback")
        assertion.is_null(type_string_serializer.r.to_str_or_null(DirectCast(Nothing, Object)))
        assertion.equal(type_string_serializer.r.to_str_or_default(DirectCast(Nothing, Type), u, "fallback"), "fallback")

        assertion.equal(type_string_serializer.r.from_str_or_default(GetType(test_interface), "abc", "fallback"),
                        "fallback")
        assertion.is_null(type_string_serializer.r.from_str_or_null(GetType(test_interface), "abc"))
        assertion.equal(type_string_serializer.r.from_str_or_default(GetType(unregistered_class), "abc", "fallback"),
                        "fallback")
        assertion.is_null(type_string_serializer.r.from_str_or_null(DirectCast(Nothing, Type), "abc"))

        assertion.equal(type_string_serializer.r.to_str_or_default(100, "fallback"), "100")
        assertion.equal(type_string_serializer.r.to_str_or_null(100), "100")
        assertion.equal(type_string_serializer.r.from_str_or_default(GetType(Int32), "not-an-int", -1), -1)
    End Sub

    Private Interface test_interface
    End Interface

    Private NotInheritable Class unregistered_class
        Implements test_interface
    End Class

    Private NotInheritable Class lazy_string_type
        Public ReadOnly v As String

        Shared Sub New()
            string_serializer.register(
                Function(ByVal i As lazy_string_type, ByVal o As StringWriter) As Boolean
                    o.Write(If(i Is Nothing, "", i.v))
                    Return True
                End Function,
                Function(ByVal i As StringReader, ByRef o As lazy_string_type) As Boolean
                    o = New lazy_string_type(i.ReadToEnd())
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As String)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class lazy_json_type
        Public ReadOnly v As Int32

        Shared Sub New()
            json_serializer.register(Of lazy_json_type)(
                Function(ByVal i As lazy_json_type, ByVal o As StringWriter) As Boolean
                    o.Write(i.v)
                    Return True
                End Function)
            json_serializer.register(Of lazy_json_type)(
                Function(ByVal i As StringReader, ByRef o As lazy_json_type) As Boolean
                    Dim parsed As Int32 = 0
                    If Not Int32.TryParse(i.ReadToEnd(), parsed) Then
                        Return False
                    End If
                    o = New lazy_json_type(parsed)
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <test>
    Private Shared Sub lazy_registration_and_invalid_types()
        Dim s As string_serializer(Of Object) = Nothing
        If assertion.is_true(type_string_serializer.r.serializer(GetType(lazy_string_type), s)) AndAlso
           assertion.is_not_null(s) Then
            Dim encoded As String = Nothing
            assertion.is_true(s.to_str(New lazy_string_type("abc"), encoded))
            assertion.equal(encoded, "abc")
            Dim decoded As Object = Nothing
            assertion.is_true(s.from_str(encoded, decoded))
            If assertion.is_true(TypeOf decoded Is lazy_string_type) Then
                assertion.equal(DirectCast(decoded, lazy_string_type).v, "abc")
            End If
        End If

        Dim js As string_serializer(Of Object) = Nothing
        If assertion.is_true(type_json_serializer.r.serializer(GetType(lazy_json_type), js)) AndAlso
           assertion.is_not_null(js) Then
            Dim encoded As String = Nothing
            assertion.is_true(js.to_str(New lazy_json_type(99), encoded))
            assertion.equal(encoded, "99")
            Dim decoded As Object = Nothing
            assertion.is_true(js.from_str(encoded, decoded))
            If assertion.is_true(TypeOf decoded Is lazy_json_type) Then
                assertion.equal(DirectCast(decoded, lazy_json_type).v, 99)
            End If
        End If

        For Each t As Type In {Nothing,
                               GetType(vector(Of )),
                               GetType(Int32).MakeByRefType(),
                               GetType(Int32).MakePointerType(),
                               GetType(test_interface)}
            Dim bad As string_serializer(Of Object) = Nothing
            assertion.is_false(type_string_serializer.r.serializer(t, bad))
            assertion.is_null(bad)
            assertion.is_false(type_json_serializer.r.serializer(t, bad))
            assertion.is_null(bad)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
