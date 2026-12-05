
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

    Private Sub New()
    End Sub
End Class
