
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

    Private Sub New()
    End Sub
End Class
