
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class struct_compare_test
    Private NotInheritable Class c
        Public ReadOnly a As String
        Public ReadOnly b As vector(Of Int32)
        Public ReadOnly c As Boolean
        Public ReadOnly d As Byte
        Public ReadOnly e As UInt64

        Shared Sub New()
            struct(Of c).register()
        End Sub

        Private Sub New(ByVal a As String,
                        ByVal b As vector(Of Int32),
                        ByVal c As Boolean,
                        ByVal d As Byte,
                        ByVal e As UInt64)
            Me.a = a
            Me.b = b
            Me.c = c
            Me.d = d
            Me.e = e
        End Sub

        Public Sub New()
            Me.New(rnd_utf8_chars(rnd_int(16, 32)),
                   vector.emplace_of(rnd_ints(rnd_int(16, 32))),
                   rnd_bool(),
                   rnd_byte(),
                   rnd_uint64())
        End Sub

        Public Function clone() As c
            Return New c(copy(a), copy(b), copy(c), copy(d), copy(e))
        End Function

        Public Function compare_to(ByVal r As c) As Int32
            assert(Not r Is Nothing)
            Dim c As Int32 = compare(a, r.a)
            If c <> 0 Then
                Return c
            End If
            c = compare(b, r.b)
            If c <> 0 Then
                Return c
            End If
            c = compare(Me.c, r.c)
            If c <> 0 Then
                Return c
            End If
            c = compare(d, r.d)
            If c <> 0 Then
                Return c
            End If
            c = compare(e, r.e)
            If c <> 0 Then
                Return c
            End If
            Return 0
        End Function
    End Class

    <test>
    <repeat(100000)>
    Private Shared Sub run()
        Dim a As New c()
        Dim b As New c()
        assertion.equal(compare(a, b), a.compare_to(b))
        assertion.equal(equal(a, b), a.compare_to(b) = 0)
        assertion.equal(compare(a, a.clone()), 0)
        assertion.is_true(equal(a, a.clone()))
        assertion.equal(compare(b, b.clone()), 0)
        assertion.is_true(equal(b, b.clone()))
    End Sub

    Private NotInheritable Class nullable_fields
        Public ReadOnly s As String
        Public ReadOnly bytes() As Byte
        Public ReadOnly ip As IPAddress

        Shared Sub New()
            struct(Of nullable_fields).register()
        End Sub

        Public Sub New(ByVal s As String, ByVal bytes() As Byte, ByVal ip As IPAddress)
            Me.s = s
            Me.bytes = bytes
            Me.ip = ip
        End Sub

        Public Function field_compare(ByVal r As nullable_fields) As Int32
            Dim cmp As Int32 = compare(s, r.s)
            If cmp <> 0 Then
                Return cmp
            End If
            cmp = compare(bytes, r.bytes)
            If cmp <> 0 Then
                Return cmp
            End If
            Return compare(ip, r.ip)
        End Function
    End Class

    <test>
    Private Shared Sub compares_null_vs_empty_and_ipaddress_fields_consistently()
        Dim items() As nullable_fields = {
            New nullable_fields(Nothing, Nothing, Nothing),
            New nullable_fields(Nothing, Nothing, IPAddress.Loopback),
            New nullable_fields(Nothing, New Byte() {}, Nothing),
            New nullable_fields("", Nothing, Nothing),
            New nullable_fields("", New Byte() {}, IPAddress.Loopback)
        }
        For i As Int32 = 0 To items.Length - 1
            For j As Int32 = 0 To items.Length - 1
                Dim expected As Int32 = items(i).field_compare(items(j))
                assertion.equal(compare(items(i), items(j)), expected)
                assertion.equal(equal(items(i), items(j)), expected = 0)
            Next
        Next
    End Sub

    Private Structure self_registered_struct
        Public id As Int32
        Public data() As Byte

        Shared Sub New()
            struct(Of self_registered_struct).register()
        End Sub
    End Structure

    <test>
    Private Shared Sub self_registered_value_type_struct_compares_and_equals_lazily()
        Dim a As self_registered_struct
        a.id = 1
        a.data = New Byte() {3, 4}
        Dim b As self_registered_struct
        b.id = 1
        b.data = New Byte() {3, 4}
        Dim c As self_registered_struct
        c.id = 1
        c.data = New Byte() {3, 5}
        assertion.equal(compare(a, b), 0)
        assertion.is_true(equal(a, b))
        assertion.less(compare(a, c), 0)
        assertion.is_false(equal(a, c))
    End Sub

    Private Structure nested_lazy_inner_struct
        Public tag As Int32
        Public payload() As Byte

        Shared Sub New()
            struct(Of nested_lazy_inner_struct).register()
        End Sub
    End Structure

    Private NotInheritable Class nested_lazy_outer_class
        Public ReadOnly inner As nested_lazy_inner_struct

        Shared Sub New()
            struct(Of nested_lazy_outer_class).register()
        End Sub

        Public Sub New(ByVal inner As nested_lazy_inner_struct)
            Me.inner = inner
        End Sub
    End Class

    <test>
    Private Shared Sub nested_self_registered_value_type_struct_field_works_lazily()
        Dim i1 As nested_lazy_inner_struct
        i1.tag = 2
        i1.payload = New Byte() {7, 8}
        Dim i2 As nested_lazy_inner_struct
        i2.tag = 2
        i2.payload = New Byte() {7, 8}
        Dim i3 As nested_lazy_inner_struct
        i3.tag = 2
        i3.payload = New Byte() {7, 9}
        Dim o1 As New nested_lazy_outer_class(i1)
        Dim o2 As New nested_lazy_outer_class(i2)
        Dim o3 As New nested_lazy_outer_class(i3)
        assertion.equal(compare(o1, o2), 0)
        assertion.is_true(equal(o1, o2))
        assertion.less(compare(o1, o3), 0)
        assertion.is_false(equal(o1, o3))
    End Sub

    Private Sub New()
    End Sub
End Class
