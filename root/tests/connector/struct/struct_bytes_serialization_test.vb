
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class struct_bytes_serialization_test
    Private NotInheritable Class c
        Public ReadOnly a As String
        Public ReadOnly b As vector(Of Int32)
        Public ReadOnly c As Boolean
        Public ReadOnly d() As Byte
        Public ReadOnly e As UInt64

        Shared Sub New()
            struct(Of c).register()
        End Sub

        Public Sub New()
            a = rnd_utf8_chars(rnd_int(16, 32))
            b = vector.emplace_of(rnd_ints(rnd_int(16, 32)))
            c = rnd_bool()
            d = rnd_bytes(rnd_uint(16, 32))
            e = rnd_uint64()
        End Sub
    End Class

    <test>
    <repeat(100000)>
    Private Shared Sub run()
        Dim a As New c()
        Dim b() As Byte = Nothing
        b = bytes_serializer.to_bytes(a)
        assertion.is_not_null(b)
        assertion.array_not_empty(b)
        Dim c As c = Nothing
        assertion.is_true(bytes_serializer.from_bytes(b, c))
        assertion.equal(a.a, c.a)
        assertion.equal(a.b, c.b)
        assertion.equal(a.c, c.c)
        assertion.array_equal(a.d, c.d)
        assertion.equal(a.e, c.e)
        assertion.not_reference_equal(a.a, c.a)
        assertion.not_reference_equal(a.b, c.b)
        assertion.not_reference_equal(a.d, c.d)
    End Sub

    Private NotInheritable Class forwarded_fields_struct
        Public ReadOnly sb As StringBuilder
        Public ReadOnly r As ref(Of Int16)

        Shared Sub New()
            struct(Of forwarded_fields_struct).register()
        End Sub

        Public Sub New(ByVal sb As StringBuilder, ByVal r As ref(Of Int16))
            Me.sb = sb
            Me.r = r
        End Sub
    End Class

    <test>
    Private Shared Sub forwarded_fields_round_trip()
        Dim src As New forwarded_fields_struct(New StringBuilder("hello-struct"), ref.of(CShort(-1234)))
        Dim b() As Byte = bytes_serializer.to_bytes(src)
        assertion.is_not_null(b)
        assertion.array_not_empty(b)
        Dim dst As forwarded_fields_struct = Nothing
        assertion.is_true(bytes_serializer.from_bytes(b, dst))
        If assertion.is_not_null(dst) Then
            If assertion.is_not_null(dst.sb) Then
                assertion.equal(dst.sb.ToString(), "hello-struct")
            End If
            If assertion.is_not_null(dst.r) Then
                assertion.equal(+dst.r, CShort(-1234))
            End If
        End If
    End Sub

    Private NotInheritable Class inner_lazy_seed_struct
        Public ReadOnly v As Int32

        Shared Sub New()
            struct(Of inner_lazy_seed_struct).register()
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class outer_lazy_seed_struct
        Public ReadOnly inner As inner_lazy_seed_struct
        Public ReadOnly tag As String

        Shared Sub New()
            struct(Of outer_lazy_seed_struct).register()
        End Sub

        Public Sub New(ByVal inner As inner_lazy_seed_struct, ByVal tag As String)
            Me.inner = inner
            Me.tag = tag
        End Sub
    End Class

    Private NotInheritable Class inner_lazy_struct
        Public ReadOnly v As Int32

        Shared Sub New()
            struct(Of inner_lazy_struct).register()
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class outer_lazy_struct
        Public ReadOnly inner As inner_lazy_struct
        Public ReadOnly tag As String

        Shared Sub New()
            struct(Of outer_lazy_struct).register()
        End Sub

        Public Sub New(ByVal inner As inner_lazy_struct, ByVal tag As String)
            Me.inner = inner
            Me.tag = tag
        End Sub
    End Class

    <test>
    Private Shared Sub lazy_nested_struct_deserializes()
        Dim encoded() As Byte = bytes_serializer.to_bytes(
            New outer_lazy_seed_struct(New inner_lazy_seed_struct(42), "lazy"))
        Dim dst As outer_lazy_struct = Nothing
        assertion.is_true(bytes_serializer.from_bytes(Of outer_lazy_struct)(encoded, dst))
        If assertion.is_not_null(dst) Then
            If assertion.is_not_null(dst.inner) Then
                assertion.equal(dst.inner.v, 42)
            End If
            assertion.equal(dst.tag, "lazy")
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
