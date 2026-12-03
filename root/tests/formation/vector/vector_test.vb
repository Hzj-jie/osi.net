
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class vector_push_back_bounds_test
    <test>
    Private Shared Sub out_of_range_and_overflow_bounds()
        Dim v As New vector(Of Int32)()
        Dim src() As Int32 = {1, 2, 3}
        assertion.is_false(v.push_back(src, 4))
        assertion.is_false(v.emplace_back(src, 4))
        assertion.is_false(v.push_back(src, 1, max_uint32 - uint32_1))
        assertion.is_false(v.emplace_back(src, 2, max_uint32 - uint32_1))
        assertion.is_true(v.empty())

        assertion.is_true(v.push_back(src, 3))
        assertion.is_true(v.push_back(DirectCast(Nothing, Int32())))
        assertion.is_true(v.empty())

        assertion.is_true(v.push_back(src, 1, 2))
        assertion.equal(v.size(), uint32_2)
        assertion.equal(v(0), 2)
        assertion.equal(v(1), 3)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class vector_resize_zero_test
    <test>
    Private Shared Sub resize_and_assign_zero_do_not_underflow()
        Dim calls As Int32 = 0
        Dim factory As Func(Of Int32) = Function() As Int32
                                            calls += 1
                                            Return 99
                                        End Function

        Dim empty_v As New vector(Of Int32)()
        empty_v.resize(uint32_0, 7)
        assertion.is_true(empty_v.empty())
        empty_v.resize(uint32_0, factory)
        assertion.is_true(empty_v.empty())
        empty_v.assign(uint32_0, 7)
        assertion.is_true(empty_v.empty())
        assertion.equal(calls, 0)

        Dim filled As vector(Of Int32) = vector.emplace_of(1, 2, 3)
        filled.resize(uint32_0, 7)
        assertion.is_true(filled.empty())
        filled.emplace_back(4)
        filled.resize(uint32_0, factory)
        assertion.is_true(filled.empty())
        filled.emplace_back(5)
        filled.assign(uint32_0, 7)
        assertion.is_true(filled.empty())
        assertion.equal(calls, 0)

        filled.resize(CUInt(2), factory)
        assertion.equal(filled.size(), uint32_2)
        assertion.equal(calls, 2)
        assertion.equal(filled(0), 99)
        assertion.equal(filled(1), 99)
    End Sub

    <test>
    Private Shared Sub erase_int32_extension_checks_bounds_and_null()
        Dim null_v As vector(Of String) = Nothing
        assertion.is_false(vector_extension.[erase](null_v, 0))
        assertion.is_false(vector_extension.[erase](null_v, -1))

        Dim empty_v As New vector(Of String)()
        assertion.is_false(vector_extension.[erase](empty_v, 0))
        assertion.is_false(vector_extension.[erase](empty_v, -1))
        assertion.is_true(empty_v.empty())

        Dim v As vector(Of String) = vector.emplace_of("a", "b", "c")
        assertion.is_false(vector_extension.[erase](v, -1))
        assertion.is_false(vector_extension.[erase](v, CInt(v.size())))
        assertion.is_false(vector_extension.[erase](v, CInt(v.size()) + 1))
        assertion.equal(v.size(), CUInt(3))

        assertion.is_true(vector_extension.[erase](v, 1))
        assertion.equal(v.size(), uint32_2)
        assertion.equal(v(0), "a")
        assertion.equal(v(1), "c")
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class vector_str_test
    <test>
    Private Shared Sub handles_nothing_elements()
        Dim single_null As vector(Of String) = vector.emplace_of(DirectCast(Nothing, String))
        assertion.equal(single_null.str(), "")
        assertion.equal(single_null.str(","), "")

        Dim leading_null As vector(Of String) = vector.emplace_of(DirectCast(Nothing, String), "a")
        assertion.equal(leading_null.str(), " a")
        assertion.equal(leading_null.str(","), ",a")

        Dim middle_null As vector(Of String) = vector.emplace_of("a", DirectCast(Nothing, String), "b")
        assertion.equal(middle_null.str(), "a  b")
        assertion.equal(middle_null.str(","), "a,,b")

        Dim trailing_null As vector(Of String) = vector.emplace_of("a", DirectCast(Nothing, String))
        assertion.equal(trailing_null.str(), "a ")
        assertion.equal(trailing_null.str(","), "a,")

        Dim two_nulls As vector(Of String) = vector.emplace_of(DirectCast(Nothing, String), DirectCast(Nothing, String))
        assertion.equal(two_nulls.str(), " ")
        assertion.equal(two_nulls.str(","), ",")

        Dim normal As vector(Of String) = vector.emplace_of("a", "b")
        assertion.equal(normal.str(), "a b")
        assertion.equal(normal.str(","), "a,b")
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class static_iterator_compare_test
    Private Shared Sub verify_iterator(Of IT As IComparable)(ByVal b As IT, ByVal e As IT)
        assertion.equal(e.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(e.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.equal(e.CompareTo(DirectCast(e, Object)), 0)
        assertion.equal(b.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(b.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.equal(b.CompareTo(DirectCast(b, Object)), 0)
        assertion.not_equal(b.CompareTo(DirectCast(e, Object)), 0)
    End Sub

    <test>
    Private Shared Sub compare_to_object_rejects_null_and_wrong_type()
        Dim v As vector(Of Int32) = vector.emplace_of(1)
        verify_iterator(v.begin(), v.end())

        Dim l As New list(Of Int32)()
        l.emplace_back(1)
        verify_iterator(l.begin(), l.end())

        Dim m As New map(Of Int32, Int32)()
        m.emplace(1, 10)
        verify_iterator(m.begin(), m.end())

        Dim h As New hasharray(Of Int32)()
        h.emplace(1)
        verify_iterator(h.begin(), h.end())

        Dim mh As New mapheap(Of Int32, Int32)()
        mh.emplace(1, 10)
        verify_iterator(mh.begin(), mh.end())

        Dim tr As New stringtrie(Of Int32)()
        tr.emplace("a", 1)
        verify_iterator(tr.begin(), tr.end())
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class random_access_iterator_bounds_test
    <test>
    Private Shared Sub vector_iterator_extreme_offsets()
        Dim v As vector(Of Int32) = vector.emplace_of(10, 20, 30)
        Dim it As vector(Of Int32).iterator = v.begin() + 1
        assertion.equal(+it, 20)
        assertion.is_true((it + min_int32).is_end())
        assertion.is_true((it - min_int32).is_end())
        assertion.is_true((it + max_int32).is_end())
        assertion.is_true((it - max_int32).is_end())
        assertion.equal(it + 0, it)
        assertion.equal(it - 0, it)
        assertion.equal(+((it + 1) - 1), 20)
        assertion.equal(+((it - 1) + 1), 20)
        assertion.is_true((v.end() + min_int32).is_end())
        assertion.is_true((v.end() - min_int32).is_end())
        assertion.is_true((v.end() + max_int32).is_end())
    End Sub

    <test>
    Private Shared Sub list_iterator_extreme_offsets()
        Dim l As New list(Of Int32)()
        l.emplace_back(10)
        l.emplace_back(20)
        l.emplace_back(30)
        Dim it As list(Of Int32).iterator = l.begin() + 1
        assertion.equal(+it, 20)
        assertion.is_true((it + min_int32).is_end())
        assertion.is_true((it - min_int32).is_end())
        assertion.is_true((it + max_int32).is_end())
        assertion.is_true((it - max_int32).is_end())
        assertion.equal(it + 0, it)
        assertion.equal(it - 0, it)
        assertion.equal(+((it + 1) - 1), 20)
        assertion.equal(+((it - 1) + 1), 20)
        assertion.is_true((l.end() + min_int32).is_end())
        assertion.is_true((l.end() - min_int32).is_end())
        assertion.is_true((l.end() + max_int32).is_end())
    End Sub

    <test>
    Private Shared Sub bt_iterator_extreme_offsets()
        Dim m As New map(Of Int32, Int32)()
        m.emplace(1, 10)
        m.emplace(2, 20)
        m.emplace(3, 30)
        Dim it As map(Of Int32, Int32).iterator = m.begin() + 1
        assertion.equal((+it).second, 20)
        assertion.is_true((it + min_int32).is_end())
        assertion.is_true((it - min_int32).is_end())
        assertion.is_true((it + max_int32).is_end())
        assertion.is_true((it - max_int32).is_end())
        assertion.equal(it + 0, it)
        assertion.equal(it - 0, it)
        assertion.equal((+((it + 1) - 1)).second, 20)
        assertion.equal((+((it - 1) + 1)).second, 20)
        assertion.is_true((m.end() + min_int32).is_end())
        assertion.is_true((m.end() - min_int32).is_end())
        assertion.is_true((m.end() + max_int32).is_end())
    End Sub

    <test>
    Private Shared Sub trie_iterator_extreme_offsets()
        Dim tr As New stringtrie(Of Int32)()
        tr.emplace("a", 10)
        tr.emplace("b", 20)
        tr.emplace("c", 30)
        Dim it As stringtrie(Of Int32).iterator = tr.begin() + 1
        assertion.is_false(it.is_end())
        assertion.is_true((it + min_int32).is_end())
        assertion.is_true((it - min_int32).is_end())
        assertion.is_true((it + max_int32).is_end())
        assertion.is_true((it - max_int32).is_end())
        assertion.equal(it + 0, it)
        assertion.equal(it - 0, it)
        assertion.equal((it + 1) - 1, it)
        assertion.equal((it - 1) + 1, it)
        assertion.is_true((tr.end() + min_int32).is_end())
        assertion.is_true((tr.end() - min_int32).is_end())
        assertion.is_true((tr.end() + max_int32).is_end())
    End Sub

    <test>
    Private Shared Sub hasharray_iterator_extreme_offsets()
        Dim h As New hasharray(Of Int32)()
        h.emplace(10)
        h.emplace(20)
        h.emplace(30)
        Dim it As hasharray(Of Int32).iterator = h.begin() + 1
        assertion.is_false(it.is_end())
        assertion.is_true((it + min_int32).is_end())
        assertion.is_true((it - min_int32).is_end())
        assertion.is_true((it + max_int32).is_end())
        assertion.is_true((it - max_int32).is_end())
        assertion.equal(it + 0, it)
        assertion.equal(it - 0, it)
        assertion.equal((it + 1) - 1, it)
        assertion.equal((it - 1) + 1, it)
        assertion.is_true((h.end() + min_int32).is_end())
        assertion.is_true((h.end() - min_int32).is_end())
        assertion.is_true((h.end() + max_int32).is_end())
    End Sub

    Private Sub New()
    End Sub
End Class

Partial Public NotInheritable Class vector_test
    Inherits repeat_case_wrapper
    Private ReadOnly size_base As Int32 = 0

    Public Sub New(ByVal validation As Boolean, ByVal size_base As Int32)
        MyBase.New(New vector_case(validation))
        Me.size_base = size_base
    End Sub

    Public Sub New()
        Me.New(True, 1024)
    End Sub

    Protected Overrides Function test_size() As UInt64
        Return CULng(If(isreleasebuild(), 4, 1) * size_base)
    End Function

    Partial Private Class vector_case
        Inherits random_run_case

        Private ReadOnly v As vector(Of String) = Nothing
        Private ReadOnly validation As Boolean = True

        Public Sub New(ByVal validation As Boolean)
            MyBase.New()
            Me.v = New vector(Of String)()
            Me.validation = validation

            insert_call(0.12, AddressOf size)
            insert_call(0.04, AddressOf clear)
            insert_call(0.1, AddressOf data)
            insert_call(0.1, AddressOf push_back)
            insert_call(0.05, AddressOf insert)
            insert_call(0.05, AddressOf pop_back)
            insert_call(0.02, AddressOf find)
            insert_call(0.07, AddressOf fill)
            insert_call(0.07, AddressOf empty)
            insert_call(0.06, AddressOf front)
            insert_call(0.1, AddressOf back)
            insert_call(0.1, AddressOf [erase])
            insert_call(0.1, AddressOf shrink_to_fit)
            insert_call(0.02, AddressOf clone)
        End Sub

        Public Overrides Function finish() As Boolean
            v.clear()
            Return MyBase.finish()
        End Function
    End Class
End Class

<test>
Public NotInheritable Class vector_equals_test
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

        Dim vm1 As vector(Of unordered_map(Of String, Int32)) = vector.emplace_of(m1)
        Dim vm2 As vector(Of unordered_map(Of String, Int32)) = vector.emplace_of(m2)
        Dim vm3 As vector(Of unordered_map(Of String, Int32)) = vector.emplace_of(m3)
        Dim vm4 As vector(Of unordered_map(Of String, Int32)) = vector.emplace_of(m1, m2)
        assertion.is_true(vm1.Equals(vm2))
        assertion.is_true(vm1.Equals(DirectCast(vm2, Object)))
        assertion.is_true(equal(vm1, vm2))
        assertion.is_false(vm1.Equals(vm3))
        assertion.is_false(equal(vm1, vm3))
        assertion.is_false(vm1.Equals(vm4))
        assertion.is_false(vm1.Equals(DirectCast(Nothing, vector(Of unordered_map(Of String, Int32)))))
        assertion.is_false(vm1.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(vm1.Equals(DirectCast("not a vector", Object)))

        Dim ve1 As vector(Of equatable_only) = vector.emplace_of(New equatable_only(7), New equatable_only(8))
        Dim ve2 As vector(Of equatable_only) = vector.emplace_of(New equatable_only(7), New equatable_only(8))
        Dim ve3 As vector(Of equatable_only) = vector.emplace_of(New equatable_only(7), New equatable_only(9))
        assertion.is_true(ve1.Equals(ve2))
        assertion.is_true(ve1.Equals(DirectCast(ve2, Object)))
        assertion.is_true(equal(ve1, ve2))
        assertion.is_false(ve1.Equals(ve3))
        assertion.is_false(equal(ve1, ve3))

        Dim p1 As New plain_ref()
        Dim p2 As New plain_ref()
        Dim vp1 As vector(Of plain_ref) = vector.emplace_of(p1)
        Dim vp2 As vector(Of plain_ref) = vector.emplace_of(p1)
        Dim vp3 As vector(Of plain_ref) = vector.emplace_of(p2)
        assertion.is_true(vp1.Equals(vp2))
        assertion.is_true(equal(vp1, vp2))
        assertion.is_false(vp1.Equals(vp3))
        assertion.is_false(equal(vp1, vp3))

        Dim empty1 As New vector(Of equatable_only)()
        Dim empty2 As New vector(Of equatable_only)()
        assertion.is_true(empty1.Equals(empty2))
        Dim moved As vector(Of equatable_only) = vector.move(ve1)
        assertion.is_true(moved.Equals(ve2))
        assertion.is_true(ve1.Equals(empty1))
        assertion.is_false(ve1.Equals(moved))
    End Sub

    <test>
    Private Shared Sub find_and_erase_support_non_comparable_elements()
        assertion.equal(DirectCast(Nothing, vector(Of equatable_only)).find(New equatable_only(7)), npos)
        assertion.equal((New vector(Of equatable_only)()).find(New equatable_only(7)), npos)

        Dim ve As vector(Of equatable_only) =
            vector.emplace_of(New equatable_only(7), DirectCast(Nothing, equatable_only), New equatable_only(8))
        assertion.equal(ve.find(New equatable_only(8)), 2)
        assertion.equal(ve.find(DirectCast(Nothing, equatable_only)), 1)
        assertion.equal(ve.find(New equatable_only(9)), npos)
        assertion.is_false(ve.erase(New equatable_only(9)))
        assertion.is_true(ve.erase(DirectCast(Nothing, equatable_only)))
        assertion.equal(ve.size(), uint32_2)
        assertion.is_true(ve.erase(New equatable_only(8)))
        assertion.equal(ve.size(), uint32_1)
        assertion.equal(ve(0).v, 7)

        Dim p1 As New plain_ref()
        Dim p2 As New plain_ref()
        Dim p3 As New plain_ref()
        Dim vp As vector(Of plain_ref) = vector.emplace_of(p1, DirectCast(Nothing, plain_ref), p2)
        assertion.equal(vp.find(p2), 2)
        assertion.equal(vp.find(DirectCast(Nothing, plain_ref)), 1)
        assertion.equal(vp.find(p3), npos)
        assertion.is_false(vp.erase(p3))
        assertion.is_true(vp.erase(p1))
        assertion.is_true(vp.erase(DirectCast(Nothing, plain_ref)))
        assertion.equal(vp.size(), uint32_1)
        assertion.is_true(Object.ReferenceEquals(vp(0), p2))

        Dim m1 As New unordered_map(Of String, Int32)()
        m1.emplace("k", 1)
        Dim m2 As New unordered_map(Of String, Int32)()
        m2.emplace("k", 1)
        Dim m3 As New unordered_map(Of String, Int32)()
        m3.emplace("k", 2)
        Dim vm As vector(Of unordered_map(Of String, Int32)) =
            vector.emplace_of(m1, DirectCast(Nothing, unordered_map(Of String, Int32)))
        assertion.equal(vm.find(m2), 0)
        assertion.equal(vm.find(DirectCast(Nothing, unordered_map(Of String, Int32))), 1)
        assertion.equal(vm.find(m3), npos)
        assertion.is_false(vm.erase(m3))
        assertion.is_true(vm.erase(m2))
        assertion.equal(vm.size(), uint32_1)
        assertion.is_null(vm(0))
        assertion.is_true(vm.erase(DirectCast(Nothing, unordered_map(Of String, Int32))))
        assertion.is_true(vm.empty())
    End Sub

    Private Sub New()
    End Sub
End Class
