
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.utt

Public Class npos_uint_test
    Inherits [case]

    Private Shared ReadOnly compare_cases() As Int64 =
        {min_int32, max_int32, min_uint32, max_uint32, int32_0, int32_1, uint32_0, uint32_1}

    Private Shared Function compare(ByVal x As npos_uint, ByVal y As Int64) As Boolean
        assert(y <= max_uint32)
        assert(y >= min_int32)
        If y < 0 Then
            Dim z As New npos_uint(CInt(y))
            assertion.is_true(x = z)
            assertion.is_false(x <> z)
            assertion.is_true(x <= z)
            assertion.is_true(x >= z)
            assertion.is_false(x < z)
            assertion.is_false(x > z)

            assertion.is_true(x.npos())
            assertion.is_true(x.infinite())
            Dim d As Int32 = x
            assertion.equal(d, npos)

            assertion.is_true(x > max_uint32)
            assertion.is_true(x >= max_uint32)
            assertion.is_false(x > min_int32)
            assertion.is_true(x >= min_int32)
            assertion.is_false(x < min_int32)
            assertion.is_true(x <= min_int32)
            assertion.is_true(max_uint32 < x)
            assertion.is_true(max_uint32 <= x)
            assertion.is_false(min_int32 < x)
            assertion.is_true(min_int32 <= x)
            assertion.is_false(min_int32 > x)
            assertion.is_true(min_int32 >= x)
        Else
            Dim z As New npos_uint(CUInt(y))
            assertion.is_true(x = z)
            assertion.is_false(x <> z)
            assertion.is_true(x <= z)
            assertion.is_true(x >= z)
            assertion.is_false(x < z)
            assertion.is_false(x > z)

            assertion.is_false(x.npos())
            assertion.is_false(x.infinite())
            Dim u As UInt32 = x
            assertion.equal(u, CUInt(y))
            If y <= max_int32 Then
                Dim d As Int32 = x
                assertion.equal(d, CInt(y))
            End If

            assertion.is_false(x > max_uint32)
            If y = max_uint32 Then
                assertion.is_true(x >= max_uint32)
            Else
                assertion.is_false(x >= max_uint32)
            End If
            assertion.is_false(x > min_int32)
            assertion.is_false(x >= min_int32)
            assertion.is_true(x < min_int32)
            assertion.is_true(x <= min_int32)
            assertion.is_false(max_uint32 < x)
            If y = max_uint32 Then
                assertion.is_true(max_uint32 <= x)
            Else
                assertion.is_false(max_uint32 <= x)
            End If
            assertion.is_false(min_int32 < x)
            assertion.is_false(min_int32 <= x)
            assertion.is_true(min_int32 > x)
            assertion.is_true(min_int32 >= x)
        End If
        Return True
    End Function

    Private Shared Function compare(ByVal x As Int64) As Boolean
        assert(x <= max_uint32)
        assert(x >= min_int32)
        Return compare(If(x < 0, New npos_uint(CInt(x)), New npos_uint(CUInt(x))), x)
    End Function

    Private Shared Function allocate_all() As Boolean
        Dim x As npos_uint = Nothing
        For i As Int32 = min_int32 To max_int32 - 1
            x = New npos_uint(i)
        Next
        x = New npos_uint(max_int32)
        For i As UInt32 = CUInt(max_int32) + uint32_1 To max_uint32 - uint32_1
            x = New npos_uint(i)
        Next
        x = New npos_uint(max_uint32)
        Return True
    End Function

    Private Shared Function compare_case() As Boolean
        For i As UInt32 = 0 To array_size(compare_cases) - uint32_1
            If Not compare(compare_cases(i)) Then
                Return False
            End If
        Next
        For i As UInt32 = 0 To 1024 - 1
            If Not compare(rnd_uint()) OrElse
               Not compare(rnd_int()) Then
                Return False
            End If
        Next
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return allocate_all() AndAlso
               compare_case()
    End Function
End Class

<attributes.test>
Public NotInheritable Class npos_uint_ops_test
    <attributes.test>
    Private Shared Sub compare_to_distinguishes_finite_values()
        Dim a As New npos_uint(CUInt(1))
        Dim b As New npos_uint(CUInt(2))
        Dim a2 As New npos_uint(CUInt(1))
        assertion.equal(a.CompareTo(a2), 0)
        assertion.less(a.CompareTo(b), 0)
        assertion.more(b.CompareTo(a), 0)
        assertion.less(b.CompareTo(npos_uint.inf), 0)
        assertion.more(npos_uint.inf.CompareTo(b), 0)
        assertion.equal(npos_uint.inf.CompareTo(npos_uint.inf), 0)
        assertion.not_equal(a, b)
        assertion.equal(a, a2)
    End Sub

    <attributes.test>
    Private Shared Sub signed_comparisons_handle_negative_and_inf()
        Dim f As New npos_uint(CUInt(5))
        assertion.is_false(f = -1)
        assertion.is_true(f <> -1)
        assertion.is_true(f < -1)
        assertion.is_true(f <= -1)
        assertion.is_false(f > -1)
        assertion.is_false(f >= -1)
        assertion.is_true(f = 5)
        assertion.is_false(f = 0)

        Dim inf As npos_uint = npos_uint.inf
        assertion.is_true(inf = -1)
        assertion.is_false(inf <> -1)
        assertion.is_false(inf = 0)
        assertion.is_true(inf <> 0)
        assertion.is_false(inf = 5)
        assertion.is_false(inf < -1)
        assertion.is_true(inf <= -1)
        assertion.is_false(inf > -1)
        assertion.is_true(inf >= -1)
        assertion.is_true(inf > 0)
        assertion.is_true(inf >= 0)
        assertion.is_false(inf < 0)
        assertion.is_false(inf <= 0)
    End Sub

    <attributes.test>
    Private Shared Sub uint64_variants_support_values_above_max_int32()
        Dim big As Int64 = CLng(max_int32) + 1000L
        Dim big2 As Int64 = CLng(max_int32) + 2000L
        Dim x As New npos_uint64(big)
        Dim y As New npos_uint64(big2)
        assertion.less(x.CompareTo(y), 0)
        assertion.more(y.CompareTo(x), 0)
        assertion.is_true(x = big)
        assertion.is_true(x < big2)
        assertion.is_true(x <= big2)
        assertion.is_true(x <= big)
        assertion.is_false(x > big2)
        assertion.is_false(x >= big2)
        assertion.is_true(y > big)
        assertion.is_true(y >= big)
        assertion.is_true(x < -1L)
        assertion.is_true(x <= -1L)
        assertion.is_false(x = -1L)
        Dim casted As Int64 = x
        assertion.equal(casted, big)

        Dim s As New size_t_64(big)
        Dim sc As Int64 = s
        assertion.equal(sc, big)
        assertion.is_true(s < big2)

        Dim t As New timeout_ms_t(big)
        Dim tc As Int64 = t
        assertion.equal(tc, big)
        assertion.is_true(t < big2)
    End Sub

    Private Shared Sub verify_compare_obj(Of T As IComparable)(ByVal z As T, ByVal inf As T)
        assertion.equal(z.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(z.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.equal(z.CompareTo(DirectCast(z, Object)), 0)
        assertion.less(z.CompareTo(DirectCast(inf, Object)), 0)
        assertion.equal(inf.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(inf.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.equal(inf.CompareTo(DirectCast(inf, Object)), 0)
        assertion.more(inf.CompareTo(DirectCast(z, Object)), 0)
    End Sub

    <attributes.test>
    Private Shared Sub compare_to_object_rejects_null_and_wrong_type()
        verify_compare_obj(npos_uint.zero, npos_uint.inf)
        verify_compare_obj(npos_uint32.zero, npos_uint32.inf)
        verify_compare_obj(npos_uint64.zero, npos_uint64.inf)
        verify_compare_obj(New positive_npos_uint(1), positive_npos_uint.inf)
        verify_compare_obj(New positive_npos_uint32(1), positive_npos_uint32.inf)
        verify_compare_obj(New positive_npos_uint64(1), positive_npos_uint64.inf)
        verify_compare_obj(size_t.zero, size_t.inf)
        verify_compare_obj(size_t_32.zero, size_t_32.inf)
        verify_compare_obj(size_t_64.zero, size_t_64.inf)
        verify_compare_obj(New positive_size_t(1), positive_size_t.inf)
        verify_compare_obj(New positive_size_t_32(1), positive_size_t_32.inf)
        verify_compare_obj(New positive_size_t_64(1), positive_size_t_64.inf)
        verify_compare_obj(retry_times_t.zero, retry_times_t.inf)
        verify_compare_obj(timeout_ms_t.zero, timeout_ms_t.inf)
    End Sub

    <attributes.test>
    Private Shared Sub decimal_ctor_checks_bounds_after_rounding()
        For Each d As Decimal In {-0.4D, 0.4D, 0.5D}
            assertion.is_true((New positive_npos_uint(d)).npos())
            assertion.is_true((New positive_npos_uint32(d)).npos())
            assertion.is_true((New positive_npos_uint64(d)).npos())
            assertion.is_true((New positive_size_t(d)).npos())
            assertion.is_true((New positive_size_t_32(d)).npos())
            assertion.is_true((New positive_size_t_64(d)).npos())
        Next

        assertion.is_true((New retry_times_t(-0.4D)).infinite())
        assertion.is_true((New retry_times_t(CDec(max_uint32) - 0.1D)).infinite())
        assertion.is_true((New retry_times_t(CDec(max_uint32) + 0.1D)).infinite())
        Dim rt_ok As New retry_times_t(CDec(max_uint32) - 0.6D)
        assertion.is_false(rt_ok.infinite())
        assertion.equal(rt_ok.attempts(), max_uint32)

        assertion.is_true((New size_t(CDec(max_uint32) + 0.1D)).npos())
        assertion.is_true((New size_t_32(CDec(max_uint32) + 0.1D)).npos())
        assertion.is_true((New size_t_64(CDec(max_uint64) + 0.1D)).npos())
        assertion.is_true((New positive_size_t(CDec(max_uint32) + 0.1D)).npos())
        assertion.is_true((New positive_size_t_32(CDec(max_uint32) + 0.1D)).npos())
        assertion.is_true((New positive_size_t_64(CDec(max_uint64) + 0.1D)).npos())

        assertion.equal((New size_t(CDec(max_uint32) - 0.1D)).value(), max_uint32)
        assertion.equal((New size_t_32(CDec(max_uint32) - 0.1D)).value(), max_uint32)
        assertion.equal((New size_t_64(CDec(max_uint64) - 0.1D)).value(), max_uint64)
        assertion.equal((New positive_size_t(CDec(max_uint32) - 0.1D)).value(), max_uint32)
        assertion.equal((New positive_size_t_32(CDec(max_uint32) - 0.1D)).value(), max_uint32)
        assertion.equal((New positive_size_t_64(CDec(max_uint64) - 0.1D)).value(), max_uint64)

        assertion.equal((New positive_npos_uint(1.4D)).value(), uint32_1)
        assertion.equal((New positive_npos_uint32(1.4D)).value(), uint32_1)
        assertion.equal((New positive_npos_uint64(1.4D)).value(), uint64_1)
        assertion.equal((New positive_size_t(1.4D)).value(), uint32_1)
        assertion.equal((New positive_size_t_32(1.4D)).value(), uint32_1)
        assertion.equal((New positive_size_t_64(1.4D)).value(), uint64_1)
        assertion.equal((New retry_times_t(1.4D)).attempts(), CUInt(2))
    End Sub

    Private Shared Sub verify_equality_and_compare_obj(Of T As {Structure, IComparable, IEquatable(Of T)}) _
                                                      (ByVal a As T, ByVal a2 As T, ByVal b As T, ByVal inf As T)
        Dim bad_objs() As Object = {
            Nothing, "wrong", 0, 1, 5, -1, CUInt(0), CUInt(1), CUInt(5), 0L, -1L, CULng(5), 5D
        }
        For i As Int32 = 0 To bad_objs.Length - 1
            assertion.equal(a.CompareTo(bad_objs(i)), 1)
            assertion.equal(inf.CompareTo(bad_objs(i)), 1)
            assertion.is_false(CObj(a).Equals(bad_objs(i)))
            assertion.is_false(CObj(inf).Equals(bad_objs(i)))
        Next

        assertion.is_true(a.Equals(a2))
        assertion.is_false(a.Equals(b))
        assertion.is_false(a.Equals(inf))
        assertion.is_false(inf.Equals(a))
        assertion.is_true(inf.Equals(inf))

        assertion.is_true(CObj(a).Equals(CObj(a2)))
        assertion.is_false(CObj(a).Equals(CObj(b)))
        assertion.is_false(CObj(a).Equals(CObj(inf)))
        assertion.is_false(CObj(inf).Equals(CObj(a)))
        assertion.is_true(CObj(inf).Equals(CObj(inf)))

        assertion.equal(a.GetHashCode(), a2.GetHashCode())
        assertion.equal(inf.GetHashCode(), npos)
        assertion.not_equal(a.GetHashCode(), inf.GetHashCode())
    End Sub

    <attributes.test>
    Private Shared Sub equals_hash_code_and_compare_to_object_reject_boxed_primitives()
        verify_equality_and_compare_obj(npos_uint.zero, New npos_uint(0), New npos_uint(5), npos_uint.inf)
        verify_equality_and_compare_obj(npos_uint32.zero, New npos_uint32(0), New npos_uint32(5), npos_uint32.inf)
        verify_equality_and_compare_obj(npos_uint64.zero, New npos_uint64(0), New npos_uint64(5), npos_uint64.inf)
        verify_equality_and_compare_obj(New positive_npos_uint(1), New positive_npos_uint(1),
                                        New positive_npos_uint(5), positive_npos_uint.inf)
        verify_equality_and_compare_obj(New positive_npos_uint32(1), New positive_npos_uint32(1),
                                        New positive_npos_uint32(5), positive_npos_uint32.inf)
        verify_equality_and_compare_obj(New positive_npos_uint64(1), New positive_npos_uint64(1),
                                        New positive_npos_uint64(5), positive_npos_uint64.inf)
        verify_equality_and_compare_obj(size_t.zero, New size_t(0), New size_t(5), size_t.inf)
        verify_equality_and_compare_obj(size_t_32.zero, New size_t_32(0), New size_t_32(5), size_t_32.inf)
        verify_equality_and_compare_obj(size_t_64.zero, New size_t_64(0), New size_t_64(5), size_t_64.inf)
        verify_equality_and_compare_obj(New positive_size_t(1), New positive_size_t(1),
                                        New positive_size_t(5), positive_size_t.inf)
        verify_equality_and_compare_obj(New positive_size_t_32(1), New positive_size_t_32(1),
                                        New positive_size_t_32(5), positive_size_t_32.inf)
        verify_equality_and_compare_obj(New positive_size_t_64(1), New positive_size_t_64(1),
                                        New positive_size_t_64(5), positive_size_t_64.inf)
        verify_equality_and_compare_obj(retry_times_t.zero, New retry_times_t(0),
                                        New retry_times_t(5), retry_times_t.inf)
        verify_equality_and_compare_obj(timeout_ms_t.zero, New timeout_ms_t(0),
                                        New timeout_ms_t(5), timeout_ms_t.inf)
    End Sub

    Private Sub New()
    End Sub
End Class
