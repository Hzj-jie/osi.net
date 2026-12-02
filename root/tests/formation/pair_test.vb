
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class pair_test
    <test>
    Private Shared Sub to_array_and_to_two_dimensional_array_handle_nulls_and_empty()
        assertion.is_null(DirectCast(Nothing, pair(Of String, String)()).to_array())
        assertion.is_null(New pair(Of String, String)(-1) {}.to_array())
        assertion.is_null(DirectCast(Nothing, pair(Of String, String)()).to_two_dimensional_array())
        assertion.is_null(New pair(Of String, String)(-1) {}.to_two_dimensional_array())

        assertion.is_null(DirectCast(Nothing, const_pair(Of String, String)()).to_array())
        assertion.is_null(New const_pair(Of String, String)(-1) {}.to_array())
        assertion.is_null(DirectCast(Nothing, const_pair(Of String, String)()).to_two_dimensional_array())
        assertion.is_null(New const_pair(Of String, String)(-1) {}.to_two_dimensional_array())

        assertion.is_null(DirectCast(Nothing, first_const_pair(Of String, String)()).to_array())
        assertion.is_null(New first_const_pair(Of String, String)(-1) {}.to_array())
        assertion.is_null(DirectCast(Nothing, first_const_pair(Of String, String)()).to_two_dimensional_array())
        assertion.is_null(New first_const_pair(Of String, String)(-1) {}.to_two_dimensional_array())

        Dim ps() As pair(Of String, String) = {pair.emplace_of("a", "b"), Nothing, pair.emplace_of("c", "d")}
        Dim ps2d(,) As String = ps.to_array()
        assertion.equal(ps2d.GetLength(0), 3)
        assertion.equal(ps2d.GetLength(1), 2)
        assertion.equal(ps2d(0, 0), "a")
        assertion.equal(ps2d(0, 1), "b")
        assertion.is_null(ps2d(1, 0))
        assertion.is_null(ps2d(1, 1))
        assertion.equal(ps2d(2, 0), "c")
        assertion.equal(ps2d(2, 1), "d")

        Dim psj()() As String = ps.to_two_dimensional_array()
        assertion.equal(array_size_i(psj), 3)
        assertion.array_equal(psj(0), {"a", "b"})
        assertion.is_not_null(psj(1))
        assertion.equal(array_size_i(psj(1)), 2)
        assertion.is_null(psj(1)(0))
        assertion.is_null(psj(1)(1))
        assertion.array_equal(psj(2), {"c", "d"})

        Dim pi() As pair(Of Int32, Int32) = {pair.emplace_of(1, 2), Nothing, pair.emplace_of(3, 4)}
        Dim pi2d(,) As Int32 = pi.to_array()
        assertion.equal(pi2d(0, 0), 1)
        assertion.equal(pi2d(0, 1), 2)
        assertion.equal(pi2d(1, 0), 0)
        assertion.equal(pi2d(1, 1), 0)
        assertion.equal(pi2d(2, 0), 3)
        assertion.equal(pi2d(2, 1), 4)
        Dim pij()() As Int32 = pi.to_two_dimensional_array()
        assertion.array_equal(pij(0), {1, 2})
        assertion.array_equal(pij(1), {0, 0})
        assertion.array_equal(pij(2), {3, 4})

        Dim cps() As const_pair(Of String, String) = {const_pair.emplace_of("a", "b"), Nothing, const_pair.emplace_of("c", "d")}
        Dim cps2d(,) As String = cps.to_array()
        assertion.equal(cps2d(0, 0), "a")
        assertion.is_null(cps2d(1, 0))
        assertion.is_null(cps2d(1, 1))
        assertion.equal(cps2d(2, 1), "d")
        Dim cpsj()() As String = cps.to_two_dimensional_array()
        assertion.array_equal(cpsj(0), {"a", "b"})
        assertion.is_not_null(cpsj(1))
        assertion.equal(array_size_i(cpsj(1)), 2)
        assertion.is_null(cpsj(1)(0))
        assertion.is_null(cpsj(1)(1))
        assertion.array_equal(cpsj(2), {"c", "d"})

        Dim cpi() As const_pair(Of Int32, Int32) = {const_pair.emplace_of(5, 6), Nothing}
        Dim cpij()() As Int32 = cpi.to_two_dimensional_array()
        assertion.array_equal(cpij(0), {5, 6})
        assertion.array_equal(cpij(1), {0, 0})

        Dim fcps() As first_const_pair(Of String, String) = {first_const_pair.emplace_of("x", "y"), Nothing, first_const_pair.emplace_of("z", "w")}
        Dim fcps2d(,) As String = fcps.to_array()
        assertion.equal(fcps2d(0, 0), "x")
        assertion.is_null(fcps2d(1, 0))
        assertion.is_null(fcps2d(1, 1))
        assertion.equal(fcps2d(2, 1), "w")
        Dim fcpsj()() As String = fcps.to_two_dimensional_array()
        assertion.array_equal(fcpsj(0), {"x", "y"})
        assertion.is_not_null(fcpsj(1))
        assertion.equal(array_size_i(fcpsj(1)), 2)
        assertion.is_null(fcpsj(1)(0))
        assertion.is_null(fcpsj(1)(1))
        assertion.array_equal(fcpsj(2), {"z", "w"})

        Dim fcpi() As first_const_pair(Of Int32, Int32) = {Nothing, first_const_pair.emplace_of(7, 8)}
        Dim fcpij()() As Int32 = fcpi.to_two_dimensional_array()
        assertion.array_equal(fcpij(0), {0, 0})
        assertion.array_equal(fcpij(1), {7, 8})
    End Sub

    <test>
    Private Shared Sub equality_compare_hash_and_serializers()
        Dim p1 As pair(Of Int32, String) = pair.emplace_of(7, "hello")
        Dim p2 As pair(Of Int32, String) = pair.emplace_of(7, "hello")
        Dim p3 As pair(Of Int32, String) = pair.emplace_of(7, "world")
        Dim p4 As pair(Of Int32, String) = pair.emplace_of(8, "alpha")
        assertion.is_true(p1.Equals(p2))
        assertion.is_true(p1 = p2)
        assertion.is_false(p1 <> p2)
        assertion.equal(p1.CompareTo(p2), 0)
        assertion.equal(p1.GetHashCode(), p2.GetHashCode())
        assertion.less(p1.CompareTo(p3), 0)
        assertion.less(p3.CompareTo(p4), 0)
        assertion.more(p1.CompareTo(DirectCast(Nothing, pair(Of Int32, String))), 0)
        assertion.is_false(p1.Equals(Nothing))
        assertion.is_false(p1.Equals("other"))

        Dim ps As pair(Of Int32, String) = Nothing
        assertion.is_true(string_serializer.from_str(string_serializer.to_str(p1), ps))
        assertion.equal(ps, p1)
        assertion.is_false(string_serializer.from_str("nocolon", ps))
        Dim pb As pair(Of Int32, String) = Nothing
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(p1), pb))
        assertion.equal(pb, p1)

        Dim cp1 As const_pair(Of Int32, String) = const_pair.emplace_of(7, "hello")
        Dim cp2 As const_pair(Of Int32, String) = const_pair.emplace_of(7, "hello")
        Dim cp3 As const_pair(Of Int32, String) = const_pair.emplace_of(7, "world")
        assertion.is_true(cp1.Equals(cp2))
        assertion.equal(cp1.CompareTo(cp2), 0)
        assertion.equal(cp1.GetHashCode(), cp2.GetHashCode())
        assertion.less(cp1.CompareTo(cp3), 0)
        assertion.more(cp1.CompareTo(DirectCast(Nothing, const_pair(Of Int32, String))), 0)
        Dim cps As const_pair(Of Int32, String) = Nothing
        assertion.is_true(string_serializer.from_str(string_serializer.to_str(cp1), cps))
        assertion.equal(cps, cp1)
        Dim cpb As const_pair(Of Int32, String) = Nothing
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(cp1), cpb))
        assertion.equal(cpb, cp1)

        Dim fcp1 As first_const_pair(Of Int32, String) = first_const_pair.emplace_of(7, "hello")
        Dim fcp2 As first_const_pair(Of Int32, String) = first_const_pair.emplace_of(7, "hello")
        Dim fcp3 As first_const_pair(Of Int32, String) = first_const_pair.emplace_of(9, "alpha")
        assertion.is_true(fcp1.Equals(fcp2))
        assertion.equal(fcp1.CompareTo(fcp2), 0)
        assertion.equal(fcp1.GetHashCode(), fcp2.GetHashCode())
        assertion.less(fcp1.CompareTo(fcp3), 0)
        assertion.more(fcp1.CompareTo(DirectCast(Nothing, first_const_pair(Of Int32, String))), 0)
        Dim fcps As first_const_pair(Of Int32, String) = Nothing
        assertion.is_true(string_serializer.from_str(string_serializer.to_str(fcp1), fcps))
        assertion.equal(fcps, fcp1)
        Dim fcpb As first_const_pair(Of Int32, String) = Nothing
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(fcp1), fcpb))
        assertion.equal(fcpb, fcp1)
    End Sub

    Private NotInheritable Class equatable_only
        Implements IEquatable(Of equatable_only)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As equatable_only) As Boolean _
                Implements IEquatable(Of equatable_only).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, equatable_only))
        End Function
    End Class

    Private NotInheritable Class plain_ref
    End Class

    <test>
    Private Shared Sub equals_supports_non_comparable_elements()
        Dim m1 As New unordered_map(Of String, Int32)()
        m1.emplace("k", 1)
        Dim m2 As New unordered_map(Of String, Int32)()
        m2.emplace("k", 1)
        Dim m3 As New unordered_map(Of String, Int32)()
        m3.emplace("k", 2)
        Dim r1 As New plain_ref()
        Dim r2 As New plain_ref()
        Dim null_obj As Object = Nothing
        Dim str_obj As Object = "other"

        Dim p1 As pair(Of unordered_map(Of String, Int32), equatable_only) =
            pair.emplace_of(m1, New equatable_only(4))
        Dim p2 As pair(Of unordered_map(Of String, Int32), equatable_only) =
            pair.emplace_of(m2, New equatable_only(4))
        Dim p3 As pair(Of unordered_map(Of String, Int32), equatable_only) =
            pair.emplace_of(m3, New equatable_only(4))
        Dim null_pair As pair(Of unordered_map(Of String, Int32), equatable_only) = Nothing
        assertion.is_true(p1.Equals(p2))
        assertion.is_true(p1.Equals(DirectCast(p2, Object)))
        assertion.is_true(p1 = p2)
        assertion.is_false(p1 <> p2)
        assertion.is_true(p1 = DirectCast(p2, Object))
        assertion.is_false(p1 <> DirectCast(p2, Object))
        assertion.is_true(equal(p1, p2))
        assertion.is_false(p1.Equals(p3))
        assertion.is_false(p1 = p3)
        assertion.is_true(p1 <> p3)
        assertion.is_false(equal(p1, p3))
        assertion.is_false(p1.Equals(null_pair))
        assertion.is_false(p1.Equals(null_obj))
        assertion.is_false(p1.Equals(str_obj))
        assertion.is_false(p1 = null_pair)
        assertion.is_true(p1 <> null_pair)
        assertion.is_true(null_pair = DirectCast(Nothing, pair(Of unordered_map(Of String, Int32), equatable_only)))
        assertion.is_false(p1 = null_obj)
        assertion.is_true(p1 <> null_obj)
        assertion.is_false(p1 = str_obj)
        assertion.is_true(p1 <> str_obj)

        Dim cp1 As const_pair(Of equatable_only, plain_ref) = const_pair.emplace_of(New equatable_only(6), r1)
        Dim cp2 As const_pair(Of equatable_only, plain_ref) = const_pair.emplace_of(New equatable_only(6), r1)
        Dim cp3 As const_pair(Of equatable_only, plain_ref) = const_pair.emplace_of(New equatable_only(6), r2)
        assertion.is_true(cp1.Equals(cp2))
        assertion.is_true(cp1.Equals(DirectCast(cp2, Object)))
        assertion.is_true(cp1 = cp2)
        assertion.is_false(cp1 <> cp2)
        assertion.is_true(equal(cp1, cp2))
        assertion.is_false(cp1.Equals(cp3))
        assertion.is_false(cp1 = cp3)
        assertion.is_true(cp1 <> cp3)
        assertion.is_false(cp1.Equals(null_obj))
        assertion.is_false(cp1.Equals(str_obj))

        Dim fcp1 As first_const_pair(Of unordered_map(Of String, Int32), plain_ref) =
            first_const_pair.emplace_of(m1, r1)
        Dim fcp2 As first_const_pair(Of unordered_map(Of String, Int32), plain_ref) =
            first_const_pair.emplace_of(m2, r1)
        Dim fcp3 As first_const_pair(Of unordered_map(Of String, Int32), plain_ref) =
            first_const_pair.emplace_of(m1, r2)
        assertion.is_true(fcp1.Equals(fcp2))
        assertion.is_true(fcp1.Equals(DirectCast(fcp2, Object)))
        assertion.is_true(fcp1 = fcp2)
        assertion.is_false(fcp1 <> fcp2)
        assertion.is_true(equal(fcp1, fcp2))
        assertion.is_false(fcp1.Equals(fcp3))
        assertion.is_false(fcp1 = fcp3)
        assertion.is_true(fcp1 <> fcp3)
        assertion.is_false(fcp1.Equals(null_obj))
        assertion.is_false(fcp1.Equals(str_obj))
    End Sub

    <test>
    Private Shared Sub byte_array_hash_order_and_unrelated_object()
        Dim p1 As pair(Of Byte(), Int32) = pair.emplace_of(New Byte() {1, 2}, 9)
        Dim p2 As pair(Of Byte(), Int32) = pair.emplace_of(New Byte() {1, 2}, 9)
        Dim p3 As pair(Of Byte(), Int32) = pair.emplace_of(New Byte() {1, 3}, 9)
        assertion.is_true(p1.Equals(p2))
        assertion.equal(p1.GetHashCode(), p2.GetHashCode())
        assertion.is_false(p1.Equals(p3))
        assertion.is_false(p1.Equals(CObj("unrelated")))
        assertion.not_equal(pair.emplace_of(1, 2).GetHashCode(), pair.emplace_of(2, 1).GetHashCode())
        Dim hs_p As New System.Collections.Generic.HashSet(Of pair(Of Byte(), Int32))()
        assertion.is_true(hs_p.Add(p1))
        assertion.is_true(hs_p.Contains(p2))
        Dim us_p As New unordered_set(Of pair(Of Byte(), Int32))()
        assertion.is_true(us_p.emplace(p1).second)
        assertion.not_equal(us_p.find(p2), us_p.end())

        Dim cp1 As const_pair(Of Byte(), Int32) = const_pair.emplace_of(New Byte() {1, 2}, 9)
        Dim cp2 As const_pair(Of Byte(), Int32) = const_pair.emplace_of(New Byte() {1, 2}, 9)
        assertion.is_true(cp1.Equals(cp2))
        assertion.equal(cp1.GetHashCode(), cp2.GetHashCode())
        assertion.is_false(cp1.Equals(CObj("unrelated")))
        assertion.not_equal(const_pair.emplace_of(1, 2).GetHashCode(), const_pair.emplace_of(2, 1).GetHashCode())
        Dim hs_cp As New System.Collections.Generic.HashSet(Of const_pair(Of Byte(), Int32))()
        assertion.is_true(hs_cp.Add(cp1))
        assertion.is_true(hs_cp.Contains(cp2))
        Dim us_cp As New unordered_set(Of const_pair(Of Byte(), Int32))()
        assertion.is_true(us_cp.emplace(cp1).second)
        assertion.not_equal(us_cp.find(cp2), us_cp.end())

        Dim fcp1 As first_const_pair(Of Byte(), Int32) = first_const_pair.emplace_of(New Byte() {1, 2}, 9)
        Dim fcp2 As first_const_pair(Of Byte(), Int32) = first_const_pair.emplace_of(New Byte() {1, 2}, 9)
        assertion.is_true(fcp1.Equals(fcp2))
        assertion.equal(fcp1.GetHashCode(), fcp2.GetHashCode())
        assertion.is_false(fcp1.Equals(CObj("unrelated")))
        assertion.not_equal(first_const_pair.emplace_of(1, 2).GetHashCode(),
                            first_const_pair.emplace_of(2, 1).GetHashCode())
        Dim hs_fcp As New System.Collections.Generic.HashSet(Of first_const_pair(Of Byte(), Int32))()
        assertion.is_true(hs_fcp.Add(fcp1))
        assertion.is_true(hs_fcp.Contains(fcp2))
        Dim us_fcp As New unordered_set(Of first_const_pair(Of Byte(), Int32))()
        assertion.is_true(us_fcp.emplace(fcp1).second)
        assertion.not_equal(us_fcp.find(fcp2), us_fcp.end())
    End Sub

    Private Sub New()
    End Sub
End Class
