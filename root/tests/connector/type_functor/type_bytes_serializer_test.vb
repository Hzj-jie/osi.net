
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Text
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class type_bytes_serializer_test
    <test>
    Private Shared Sub int_case()
        Dim s As bytes_serializer(Of Object) = Nothing
        assertion.is_true(type_bytes_serializer.serializer(GetType(Int32), s))
        assertion.is_not_null(s)
        Dim b() As Byte = Nothing
        assertion.array_size(s.to_bytes(100), sizeof_int32)
        assertion.equal(s.from_bytes(s.to_bytes(1000)), 1000)
    End Sub

    <test>
    Private Shared Sub string_case()
        Dim s As bytes_serializer(Of Object) = Nothing
        assertion.is_true(type_bytes_serializer.serializer(GetType(String), s))
        assertion.is_not_null(s)
        Dim b() As Byte = Nothing
        assertion.array_size(s.to_bytes("hello"), 5)
        assertion.equal(s.from_bytes(s.to_bytes("hawaii")), "hawaii")
    End Sub

    Private NotInheritable Class forwarded_string_type
        Public ReadOnly v As String

        Shared Sub New()
            bytes_serializer(Of forwarded_string_type).forward_registration.from(Of String)()
        End Sub

        Public Sub New(ByVal v As String)
            Me.v = v
        End Sub

        Public Shared Narrowing Operator CType(ByVal i As forwarded_string_type) As String
            Return If(i Is Nothing, Nothing, i.v)
        End Operator

        Public Shared Narrowing Operator CType(ByVal i As String) As forwarded_string_type
            Return New forwarded_string_type(i)
        End Operator
    End Class

    <test>
    Private Shared Sub forwarded_types_register_in_type_bytes_serializer()
        Dim sb_ser As bytes_serializer(Of Object) = Nothing
        If assertion.is_true(type_bytes_serializer.serializer(GetType(StringBuilder), sb_ser)) AndAlso
           assertion.is_not_null(sb_ser) Then
            Dim decoded As Object = Nothing
            assertion.is_true(sb_ser.from_bytes(sb_ser.to_bytes(New StringBuilder("sb-val")), decoded))
            If assertion.is_true(TypeOf decoded Is StringBuilder) Then
                assertion.equal(DirectCast(decoded, StringBuilder).ToString(), "sb-val")
            End If
            Using ms As New MemoryStream()
                assertion.is_true(sb_ser.append_to(New StringBuilder("sb-stream"), ms))
                ms.Position() = 0
                Dim consumed As Object = Nothing
                assertion.is_true(sb_ser.consume_from(ms, consumed))
                If assertion.is_true(TypeOf consumed Is StringBuilder) Then
                    assertion.equal(DirectCast(consumed, StringBuilder).ToString(), "sb-stream")
                End If
            End Using
        End If

        Dim fwd_ser As bytes_serializer(Of Object) = Nothing
        If assertion.is_true(type_bytes_serializer.serializer(GetType(forwarded_string_type), fwd_ser)) AndAlso
           assertion.is_not_null(fwd_ser) Then
            Dim decoded As Object = Nothing
            assertion.is_true(fwd_ser.from_bytes(fwd_ser.to_bytes(New forwarded_string_type("fwd-val")), decoded))
            If assertion.is_true(TypeOf decoded Is forwarded_string_type) Then
                assertion.equal(DirectCast(decoded, forwarded_string_type).v, "fwd-val")
            End If
            Using ms As New MemoryStream()
                assertion.is_true(fwd_ser.append_to(New forwarded_string_type("fwd-stream"), ms))
                ms.Position() = 0
                Dim consumed As Object = Nothing
                assertion.is_true(fwd_ser.consume_from(ms, consumed))
                If assertion.is_true(TypeOf consumed Is forwarded_string_type) Then
                    assertion.equal(DirectCast(consumed, forwarded_string_type).v, "fwd-stream")
                End If
            End Using
        End If
    End Sub

    Private Interface test_interface
    End Interface

    Private NotInheritable Class lazy_bytes_type
        Public ReadOnly v As Int32

        Shared Sub New()
            struct(Of lazy_bytes_type).register()
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <test>
    Private Shared Sub lazy_registration_and_invalid_types()
        Dim s As bytes_serializer(Of Object) = Nothing
        If assertion.is_true(type_bytes_serializer.serializer(GetType(lazy_bytes_type), s)) AndAlso
           assertion.is_not_null(s) Then
            Dim decoded As Object = Nothing
            assertion.is_true(s.from_bytes(s.to_bytes(New lazy_bytes_type(314)), decoded))
            If assertion.is_true(TypeOf decoded Is lazy_bytes_type) Then
                assertion.equal(DirectCast(decoded, lazy_bytes_type).v, 314)
            End If
        End If

        For Each t As Type In {Nothing,
                               GetType(vector(Of )),
                               GetType(Int32).MakeByRefType(),
                               GetType(Int32).MakePointerType(),
                               GetType(test_interface)}
            Dim bad As bytes_serializer(Of Object) = Nothing
            assertion.is_false(type_bytes_serializer.serializer(t, bad))
            assertion.is_null(bad)
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
