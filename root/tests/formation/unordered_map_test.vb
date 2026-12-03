
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utt

Public NotInheritable Class unordered_map_case(Of KEY_T, VALUE_T)
    Inherits random_run_case

    Private ReadOnly u As unordered_map(Of KEY_T, VALUE_T)
    Private ReadOnly m As map(Of KEY_T, VALUE_T)

    Public Sub New()
        u = New unordered_map(Of KEY_T, VALUE_T)()
        m = New map(Of KEY_T, VALUE_T)()
        insert_call(0.25, AddressOf insert)
        insert_call(0.25, AddressOf emplace)
        insert_call(0.23999, AddressOf find)
        insert_call(0.25, AddressOf [erase])
        insert_call(0.01, AddressOf clone)
        insert_call(0.00001, AddressOf clear)
    End Sub

    Private Function random_select_key_from_u() As KEY_T
        assertion.is_false(u.empty())
        Dim it As unordered_map(Of KEY_T, VALUE_T).iterator = u.begin()
        Dim c As UInt32 = rnd_uint(uint32_0, u.size())
        While c > uint32_0
            it += 1
            c -= uint32_1
        End While
        assertion.not_equal(it, u.end())
        Return (+it).first
    End Function

    Private Sub insert_or_emplace(ByVal insert As Boolean)
        Dim n As KEY_T = rnd(Of KEY_T)()
        Dim v As VALUE_T = rnd(Of VALUE_T)()
        If If(insert, u.insert(n, v).second, u.emplace(n, v).second) Then
            assertion.equal(m.find(n), m.end())
            assertion.is_true(m.emplace(n, v).second)
        Else
            assertion.not_equal(m.find(n), m.end())
            assertion.is_false(m.emplace(n, v).second)
        End If
        assertion.equal(u.size(), m.size())
        assertion.equal(u.empty(), m.empty())
    End Sub

    Private Sub insert()
        insert_or_emplace(True)
    End Sub

    Private Sub emplace()
        insert_or_emplace(False)
    End Sub

    Private Sub [erase]()
        If rnd_bool() AndAlso Not m.empty() Then
            Dim k As KEY_T = random_select_key_from_u()
            assertion.is_true(m.erase(k))
            assertion.is_true(u.erase(k))
        Else
            Dim k As KEY_T = rnd(Of KEY_T)()
            assertion.equal(m.erase(k), u.erase(k))
        End If
    End Sub

    Private Sub find()
        If rnd_bool() Then
            If m.empty() Then
                assertion.is_true(u.empty())
                assertion.equal(u.find(rnd(Of KEY_T)()), u.end())
            Else
                Dim k As KEY_T = random_select_key_from_u()
                assertion.not_equal(m.find(k), m.end())
                assertion.not_equal(u.find(k), u.end())
            End If
        Else
            Dim k As KEY_T = rnd(Of KEY_T)()
            If m.find(k) = m.end() Then
                assertion.equal(u.find(k), u.end())
            Else
                assertion.not_equal(u.find(k), u.end())
            End If
        End If
    End Sub

    Private Sub clear()
        m.clear()
        u.clear()
        assertion.is_true(u.empty())
    End Sub

    Private Sub clone()
        Dim u2 As unordered_map(Of KEY_T, VALUE_T) = Nothing
        copy(u2, u)

        assertion.equal(u2.size(), m.size())
        Dim it As unordered_map(Of KEY_T, VALUE_T).iterator = u2.begin()
        While it <> u2.end()
            assertion.not_equal(m.find((+it).first), m.end())
            assertion.equal(m((+it).first), (+it).second)
            it += 1
        End While
    End Sub
End Class

Public Class unordered_map_test(Of KEY_T, VALUE_T)
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New unordered_map_case(Of KEY_T, VALUE_T), 1024 * 16)
    End Sub
End Class

Public Class unordered_map_uint_test
    Inherits unordered_map_test(Of UInt32, UInt32)
End Class

Public Class unordered_map_string_test
    Inherits unordered_map_test(Of String, String)
End Class

<attributes.test>
Public NotInheritable Class unordered_map_clone_test
    <attributes.test>
    Private Shared Sub clone_and_exclude_deep_copy_hasharray_nodes()
        Dim m1 As New unordered_map(Of String, Int32)()
        m1("a") = 1
        Dim m2 As unordered_map(Of String, Int32) = m1.CloneT()
        Dim m3 As unordered_map(Of String, Int32) = Nothing
        assertion.is_true(copy(m3, m1))
        Dim ex_null As unordered_map(Of String, Int32) = m1.exclude(Nothing)
        Dim ex_empty As unordered_map(Of String, Int32) = m1.exclude(New unordered_map(Of String, Int32)())
        m1("a") = 2
        assertion.equal(m2("a"), 1)
        assertion.equal(m3("a"), 1)
        assertion.equal(ex_null("a"), 1)
        assertion.equal(ex_empty("a"), 1)

        Dim mv1 As New unordered_map(Of String, vector(Of Int32))()
        mv1("k").emplace_back(10)
        Dim mv2 As unordered_map(Of String, vector(Of Int32)) = mv1.CloneT()
        mv1("k").emplace_back(20)
        mv1("k")(0) = 99
        assertion.equal(mv2("k"), vector.of(10))

        Dim mn1 As New unordered_map(Of String, unordered_map(Of String, Double))()
        mn1("a")("b") = 1.5
        Dim mn2 As unordered_map(Of String, unordered_map(Of String, Double)) = mn1.CloneT()
        mn1("a")("b") = 9.5
        mn1("a")("c") = 2.5
        assertion.equal(mn2("a")("b"), 1.5)
        assertion.equal(mn2("a").find("c"), mn2("a").end())

        Dim us1 As New unordered_set(Of vector(Of Int32))()
        assertion.is_true(us1.emplace(vector.of(1, 2)).second)
        Dim us2 As unordered_set(Of vector(Of Int32)) = us1.CloneT()
        Call (+us1.begin()).emplace_back(3)
        assertion.equal(+us2.begin(), vector.of(1, 2))

        Dim ha1 As New hasharray(Of vector(Of Int32))()
        assertion.is_true(ha1.emplace(vector.of(4, 5)).second)
        Dim ha2 As hasharray(Of vector(Of Int32)) = ha1.CloneT()
        Call (+ha1.begin()).emplace_back(6)
        assertion.equal(+ha2.begin(), vector.of(4, 5))
    End Sub

    <attributes.test>
    Private Shared Sub ext_insert_and_emplace_handle_null_merge_and_self()
        Dim null_m As unordered_map(Of Int32, String) = Nothing
        Dim m As New unordered_map(Of Int32, String)()
        assertion.is_false(null_m.insert(m))
        assertion.is_false(m.insert(null_m))
        assertion.is_false(null_m.insert(null_m))
        assertion.is_false(null_m.emplace(m))
        assertion.is_false(m.emplace(null_m))
        assertion.is_false(null_m.emplace(null_m))

        assertion.is_true(m.insert(m))
        assertion.is_true(m.emplace(m))
        assertion.is_true(m.empty())

        m(1) = "a"
        Dim src As New unordered_map(Of Int32, String)()
        src(1) = "override"
        src(2) = "b"
        assertion.is_true(m.insert(src))
        assertion.equal(m.size(), 2UI)
        assertion.equal(m(1), "a")
        assertion.equal(m(2), "b")

        Dim m2 As New unordered_map(Of Int32, String)()
        m2(1) = "a"
        Dim src2 As New unordered_map(Of Int32, String)()
        src2(1) = "override"
        src2(3) = "c"
        assertion.is_true(m2.emplace(src2))
        assertion.equal(m2.size(), 2UI)
        assertion.equal(m2(1), "a")
        assertion.equal(m2(3), "c")

        assertion.is_true(m.insert(m))
        assertion.is_true(m.emplace(m))
        assertion.equal(m.size(), 2UI)
        assertion.equal(m(1), "a")
        assertion.equal(m(2), "b")
    End Sub

    <attributes.test>
    Private Shared Sub byte_array_keys_hash_by_content()
        Dim us As New unordered_set(Of Byte())()
        assertion.is_true(us.emplace(New Byte() {1, 2, 3}).second)
        assertion.not_equal(us.find(New Byte() {1, 2, 3}), us.end())
        assertion.equal(us.find(New Byte() {1, 2, 4}), us.end())

        Dim um As New unordered_map(Of Byte(), String)()
        um(New Byte() {1, 2, 3}) = "hit"
        assertion.not_equal(um.find(New Byte() {1, 2, 3}), um.end())
        assertion.equal(um(New Byte() {1, 2, 3}), "hit")
        assertion.equal(um.find(New Byte() {3, 2, 1}), um.end())

        Dim ha As New hasharray(Of Byte())()
        assertion.is_true(ha.emplace(New Byte() {4, 5}).second)
        assertion.not_equal(ha.find(New Byte() {4, 5}), ha.end())
        assertion.equal(ha.find(New Byte() {5, 4}), ha.end())

        Dim v1 As vector(Of Byte()) = vector.emplace_of(New Byte() {1, 2}, New Byte() {3})
        Dim v2 As vector(Of Byte()) = vector.emplace_of(New Byte() {1, 2}, New Byte() {3})
        Dim v3 As vector(Of Byte()) = vector.emplace_of(New Byte() {1, 2}, New Byte() {4})
        assertion.is_true(v1.Equals(v2))
        assertion.equal(v1.GetHashCode(), v2.GetHashCode())

        Dim hm As New hashmapless(Of vector(Of Byte()), String)(15)
        Dim r1 As pair(Of String, Boolean) = hm.insert(v1, Function() "first")
        assertion.is_true(r1.second)
        assertion.equal(r1.first, "first")
        Dim r2 As pair(Of String, Boolean) = hm.insert(v2, Function() "second")
        assertion.is_false(r2.second)
        assertion.equal(r2.first, "first")
        Dim r3 As pair(Of String, Boolean) = hm.insert(v3, Function() "other")
        assertion.is_true(r3.second)
        assertion.equal(r3.first, "other")

        Dim l1 As list(Of Byte()) = list.emplace_of(New Byte() {1, 2}, New Byte() {3})
        Dim l2 As list(Of Byte()) = list.emplace_of(New Byte() {1, 2}, New Byte() {3})
        assertion.is_true(l1.Equals(l2))
        assertion.equal(l1.GetHashCode(), l2.GetHashCode())
    End Sub

    Private NotInheritable Class ci_hasher
        Inherits _to_uint32(Of String)

        Public Overrides Function at(ByRef k As String) As UInt32
            If k Is Nothing Then
                Return uint32_0
            End If
            Return fast_to_uint32(Of String).[on](k.ToLowerInvariant())
        End Function

        Public Overrides Function reverse(ByVal i As UInt32) As String
            assert(False)
            Return Nothing
        End Function
    End Class

    Private NotInheritable Class ci_equaler
        Inherits _equaler(Of String)

        Public Overrides Function at(ByRef i As String, ByRef j As String) As Boolean
            Return StringComparer.OrdinalIgnoreCase.Equals(i, j)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub four_arg_unordered_map_equals_and_hash_code_compare_values()
        Dim m1 As New unordered_map(Of Int32, Int32, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        m1.emplace(1, 10)
        m1.emplace(2, 20)

        Dim m2 As New unordered_map(Of Int32, Int32, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        m2.emplace(2, 20)
        m2.emplace(1, 10)

        Dim diff_val As New unordered_map(Of Int32, Int32, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        diff_val.emplace(1, 10)
        diff_val.emplace(2, 99)

        Dim shorter As New unordered_map(Of Int32, Int32, fast_to_uint32(Of Int32), default_equaler(Of Int32))()
        shorter.emplace(1, 10)

        assertion.is_true(m1.Equals(m1))
        assertion.is_true(m1.Equals(m2))
        assertion.is_true(m2.Equals(m1))
        assertion.is_true(CObj(m1).Equals(CObj(m2)))
        assertion.equal(m1.GetHashCode(), m2.GetHashCode())

        assertion.is_false(m1.Equals(diff_val))
        assertion.is_false(diff_val.Equals(m1))
        assertion.is_false(CObj(m1).Equals(CObj(diff_val)))
        assertion.is_false(m1.Equals(shorter))
        assertion.is_false(m1.Equals(DirectCast(Nothing,
                                                unordered_map(Of Int32,
                                                                 Int32,
                                                                 fast_to_uint32(Of Int32),
                                                                 default_equaler(Of Int32)))))
        assertion.is_false(CObj(m1).Equals(Nothing))
        assertion.is_false(CObj(m1).Equals("wrong"))

        Dim two_arg1 As New unordered_map(Of Int32, Int32)()
        two_arg1.emplace(1, 10)
        two_arg1.emplace(2, 20)
        Dim two_arg2 As New unordered_map(Of Int32, Int32)()
        two_arg2.emplace(2, 20)
        two_arg2.emplace(1, 10)
        assertion.is_false(m1.Equals(CObj(two_arg1)))
        assertion.is_false(two_arg1.Equals(CObj(m1)))
        assertion.is_false(m1.Equals(DirectCast(two_arg1,
                                                unordered_map(Of Int32,
                                                                 Int32,
                                                                 fast_to_uint32(Of Int32),
                                                                 default_equaler(Of Int32)))))
        assertion.is_true(DirectCast(two_arg1,
                                     unordered_map(Of Int32,
                                                      Int32,
                                                      fast_to_uint32(Of Int32),
                                                      default_equaler(Of Int32))).Equals(two_arg2))

        Dim ci1 As New unordered_map(Of String, Int32, ci_hasher, ci_equaler)()
        ci1.emplace("AbC", 7)
        Dim ci2 As New unordered_map(Of String, Int32, ci_hasher, ci_equaler)()
        ci2.emplace("abc", 7)
        Dim ci_diff As New unordered_map(Of String, Int32, ci_hasher, ci_equaler)()
        ci_diff.emplace("abc", 8)
        assertion.is_true(ci1.Equals(ci2))
        assertion.equal(ci1.GetHashCode(), ci2.GetHashCode())
        assertion.is_false(ci1.Equals(ci_diff))
    End Sub

    Private Sub New()
    End Sub
End Class
