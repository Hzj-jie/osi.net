
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_resolver_test
    <test>
    Private Shared Sub register_and_resolve()
        Dim r As New type_resolver(Of Int32)()
        r.assert_first_register(GetType(Int32), 1)
        r.assert_first_register(GetType(Boolean), 2)
        r.assert_first_register(GetType(String), 3)
        r.register(GetType(Int32), 4)

        Dim o As Int32 = 0
        assertion.is_true(r.registered(GetType(Int32)))
        assertion.is_true(r.from_type(GetType(Int32), o))
        assertion.equal(o, 4)
        assertion.is_true(r.registered(GetType(Boolean)))
        assertion.is_true(r.from_type(GetType(Boolean), o))
        assertion.equal(o, 2)
        assertion.is_true(r.registered(GetType(String)))
        assertion.is_true(r.from_type(GetType(String), o))
        assertion.equal(o, 3)

        assertion.is_false(r.registered(GetType(Int16)))
        assertion.is_false(r.from_type(GetType(Int16), o))
        assertion.is_false(r.registered(GetType(Object)))
        assertion.is_false(r.from_type(GetType(Object), o))
    End Sub

    <test>
    Private Shared Sub resolve_from_base()
        Dim r As New type_resolver(Of Int32)()
        r.assert_first_register(GetType(base), 1)

        Dim o As Int32 = 0
        assertion.is_true(r.from_type_or_base(GetType(derived), o))
        assertion.equal(o, 1)
    End Sub

    <test>
    Private Shared Sub resolve_from_object()
        Dim r As New type_resolver(Of Int32)()

        assertion.is_false(r.from_type_or_base(GetType(Object), 0))

        r.assert_first_register(GetType(Object), 1)
        Dim o As Int32 = 0
        assertion.is_true(r.from_type_or_base(GetType(Int32), o))
        assertion.equal(o, 1)
    End Sub

    <test>
    Private Shared Sub resolve_from_interfaces()
        Dim r As New type_resolver(Of Int32)()
        r.assert_first_register(GetType(int), 1)
        r.assert_first_register(GetType(base), 2)

        Dim o As Int32 = 0
        assertion.is_true(r.from_type_or_interfaces(GetType(base), o))
        assertion.equal(o, 2)

        assertion.is_true(r.from_type_or_interfaces(GetType(derived), o))
        assertion.equal(o, 1)

        r.assert_unregister(GetType(int))
        assertion.is_false(r.from_type_or_interfaces(GetType(derived), o))
        r.assert_first_register(GetType(int2), 3)
        assertion.is_true(r.from_type_or_interfaces(GetType(derived), o))
        assertion.equal(o, 3)
    End Sub

    <test>
    Private Shared Sub resolve_without_interfaces()
        Dim r As New type_resolver(Of Int32)()
        r.assert_first_register(GetType(Int32), 1)

        assertion.is_false(r.from_interfaces(GetType(Int32), 0))
        Dim o As Int32 = 0
        assertion.is_true(r.from_type_or_interfaces(GetType(Int32), o))
        assertion.equal(o, 1)
    End Sub

    <test>
    Private Shared Sub null_type_returns_false()
        Dim r As New type_resolver(Of Int32)()
        r.assert_first_register(GetType(Int32), 1)
        r.assert_first_register(GetType(int), 2)

        Dim o As Int32 = 99
        assertion.is_false(r.registered(Nothing))
        assertion.is_false(r.from_type(Nothing, o))
        assertion.equal(o, 99)
        assertion.is_false(r.from_type_or_base(Nothing, o))
        assertion.equal(o, 99)
        assertion.is_false(r.from_type_or_interfaces(Nothing, o))
        assertion.equal(o, 99)
        assertion.is_false(r.from_interfaces(Nothing, o))
        assertion.equal(o, 99)
    End Sub

    <test>
    Private Shared Sub miss_preserves_output_argument()
        Dim ri As New type_resolver(Of Int32)()
        ri.assert_first_register(GetType(Boolean), 1)
        Dim oi As Int32 = 77
        assertion.is_false(ri.from_type(GetType(derived), oi))
        assertion.equal(oi, 77)
        assertion.is_false(ri.from_types({GetType(derived), GetType(base)}, oi))
        assertion.equal(oi, 77)
        assertion.is_false(ri.from_type_or_base(GetType(derived), oi))
        assertion.equal(oi, 77)
        assertion.is_false(ri.from_type_or_interfaces(GetType(derived), oi))
        assertion.equal(oi, 77)
        assertion.is_false(ri.from_interfaces(GetType(derived), oi))
        assertion.equal(oi, 77)

        Dim rs As New type_resolver(Of String)()
        rs.assert_first_register(GetType(Boolean), "yes")
        Dim os As String = "keep"
        assertion.is_false(rs.from_type(GetType(derived), os))
        assertion.equal(os, "keep")
        assertion.is_false(rs.from_types({GetType(derived), GetType(base)}, os))
        assertion.equal(os, "keep")
        assertion.is_false(rs.from_type_or_base(GetType(derived), os))
        assertion.equal(os, "keep")
        assertion.is_false(rs.from_type_or_interfaces(GetType(derived), os))
        assertion.equal(os, "keep")
        assertion.is_false(rs.from_interfaces(GetType(derived), os))
        assertion.equal(os, "keep")
    End Sub

    Private Sub New()
    End Sub

    Private Interface int
    End Interface

    Private Interface int2
    End Interface

    Private Class base
        Implements int
    End Class

    Private Class derived
        Inherits base
        Implements int2
    End Class
End Class
