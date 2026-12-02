
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public NotInheritable Class tuple_test
    Inherits [case]

    Private Shared Function create_case() As Boolean
        For i As Int32 = 0 To 100
            Dim _1 As Int32 = 0
            Dim _2 As Int64 = 0
            Dim _3 As Boolean = False
            Dim _4 As String = Nothing
            Dim _5 As Int16 = 0
            Dim _6 As UInt32 = 0
            Dim _7 As UInt64 = 0
            Dim _8 As UInt16 = 0
            _1 = rnd_int()
            _2 = rnd_int64()
            _3 = rnd_bool()
            _4 = rnd_chars(rnd_int(10, 200))
            _5 = rnd_int16()
            _6 = rnd_uint()
            _7 = rnd_uint64()
            _8 = rnd_uint16()
            Dim t As tuple(Of Int32, Int64, Boolean, String, Int16, UInt32, UInt64, UInt16) = tuple.of(_1, _2, _3, _4, _5, _6, _7, _8)
            assertion.equal(t._1(), _1)
            assertion.equal(t._2(), _2)
            assertion.equal(t._3(), _3)
            assertion.equal(t._4(), _4)
            assertion.equal(t._5(), _5)
            assertion.equal(t._6(), _6)
            assertion.equal(t._7(), _7)
            assertion.equal(t._8(), _8)
        Next
        Return True
    End Function

    Private Shared Function random_compare_case() As Boolean
        For i As Int32 = 0 To 100
            Dim _1 As Int32 = 0
            Dim _2 As Int64 = 0
            Dim _3 As Boolean = False
            Dim _4 As String = Nothing
            Dim _5 As Int16 = 0
            Dim _6 As UInt32 = 0
            Dim _7 As UInt64 = 0
            Dim _8 As UInt16 = 0
            _1 = rnd_int()
            _2 = rnd_int64()
            _3 = rnd_bool()
            _4 = rnd_chars(rnd_int(10, 200))
            _5 = rnd_int16()
            _6 = rnd_uint()
            _7 = rnd_uint64()
            _8 = rnd_uint16()
            Dim t As tuple(Of Int32, Int64, Boolean, String, Int16, UInt32, UInt64, UInt16) = tuple.of(_1, _2, _3, _4, _5, _6, _7, _8)
            assertion.equal(t, t)
            assertion.is_true(t = t)
            assertion.is_false(t <> t)
            Dim t2 As tuple(Of Int32, Int64, Boolean, String, Int16, UInt32, UInt64, UInt16) = tuple.of(_1, _2, _3, _4, _5, _6, _7, _8)
            assertion.equal(t, t2)
            assertion.is_true(t = t2)
            assertion.is_false(t <> t2)
        Next
        Return True
    End Function

    Private Shared Function predefined_compare_case() As Boolean
        Dim t As tuple(Of Int32, Int32, Int32) = tuple.of(1, 1, 1)
        Dim t2 As tuple(Of Int32, Int32, Int32) = tuple.of(2, 1, 1)
        assertion.equal(compare(t, t2), compare(1, 2))
        t2 = tuple.of(1, 3, 1)
        assertion.equal(compare(t, t2), compare(1, 3))
        t2 = tuple.of(1, 1, 4)
        assertion.equal(compare(t, t2), compare(1, 4))
        t2 = tuple.of(0, 1, 4)
        assertion.equal(compare(t, t2), compare(1, 0))
        t2 = tuple.of(0, 2, 4)
        assertion.equal(compare(t, t2), compare(1, 0))
        Return True
    End Function

    Private Shared Sub assert_object_compare(Of T As IComparable)(ByVal v As T,
                                                                  ByVal same As Object,
                                                                  ByVal other As Object)
        Dim null_obj As Object = Nothing
        Dim str_obj As Object = "abc"
        assertion.is_false(v.Equals(null_obj))
        assertion.is_false(v.Equals(str_obj))
        assertion.is_false(v.Equals(other))
        assertion.is_true(v.Equals(same))
        assertion.more(v.CompareTo(null_obj), 0)
        assertion.not_equal(v.CompareTo(str_obj), 0)
        assertion.not_equal(v.CompareTo(other), 0)
        assertion.equal(v.CompareTo(same), 0)
    End Sub

    Private Shared Function object_compare_case() As Boolean
        Dim null_obj As Object = Nothing
        Dim str_obj As Object = "abc"

        Dim t2 As tuple(Of Int32, Int32) = tuple.of(0, 0)
        Dim same2 As Object = tuple.of(0, 0)
        Dim diff_arity As Object = tuple.of(0, 0, 0)
        Dim diff_type As Object = tuple.of(0L, 0L)
        assert_object_compare(t2, same2, diff_arity)
        assertion.is_false(t2.Equals(diff_type))
        assertion.not_equal(t2.CompareTo(diff_type), 0)
        assertion.is_false(t2 = null_obj)
        assertion.is_false(t2 = str_obj)
        assertion.is_false(t2 = diff_arity)
        assertion.is_false(t2 = diff_type)
        assertion.is_true(t2 = same2)
        assertion.is_true(t2 <> null_obj)
        assertion.is_true(t2 <> str_obj)
        assertion.is_true(t2 <> diff_arity)
        assertion.is_true(t2 <> diff_type)
        assertion.is_false(t2 <> same2)

        Dim t2_ref As tuple(Of String, String) = tuple.of(DirectCast(Nothing, String), DirectCast(Nothing, String))
        Dim same2_ref As Object = tuple.of(DirectCast(Nothing, String), DirectCast(Nothing, String))
        assert_object_compare(t2_ref, same2_ref, t2)
        assertion.is_false(t2_ref = null_obj)
        assertion.is_true(t2_ref <> null_obj)
        assertion.is_false(t2_ref = str_obj)
        assertion.is_true(t2_ref <> str_obj)
        assertion.is_true(t2_ref = same2_ref)
        assertion.is_false(t2_ref <> same2_ref)

        Dim t3 As tuple(Of Int32, Int32, Int32) = tuple.of(0, 0, 0)
        assert_object_compare(t3, tuple.of(0, 0, 0), t2)
        assertion.is_false(t3 = null_obj)
        assertion.is_true(t3 <> null_obj)
        assertion.is_false(t3 = str_obj)
        assertion.is_true(t3 <> str_obj)
        assertion.is_false(t3 = CType(t2, Object))
        assertion.is_true(t3 <> CType(t2, Object))

        assert_object_compare(tuple.of(0, 0, 0, 0), tuple.of(0, 0, 0, 0), t3)
        assert_object_compare(tuple.of(0, 0, 0, 0, 0), tuple.of(0, 0, 0, 0, 0), t3)
        assert_object_compare(tuple.of(0, 0, 0, 0, 0, 0), tuple.of(0, 0, 0, 0, 0, 0), t3)
        assert_object_compare(tuple.of(0, 0, 0, 0, 0, 0, 0), tuple.of(0, 0, 0, 0, 0, 0, 0), t3)
        assert_object_compare(tuple.of(0, 0, 0, 0, 0, 0, 0, 0), tuple.of(0, 0, 0, 0, 0, 0, 0, 0), t3)
        Return True
    End Function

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

    Private Shared Function non_comparable_equals_case() As Boolean
        Dim m1 As New unordered_map(Of String, Int32)()
        m1.emplace("k", 10)
        Dim m2 As New unordered_map(Of String, Int32)()
        m2.emplace("k", 10)
        Dim m3 As New unordered_map(Of String, Int32)()
        m3.emplace("k", 20)
        Dim p1 As New plain_ref()
        Dim p2 As New plain_ref()
        Dim null_obj As Object = Nothing
        Dim str_obj As Object = "other"

        Dim t2a As tuple(Of unordered_map(Of String, Int32), equatable_only) =
            tuple.emplace_of(m1, New equatable_only(5))
        Dim t2b As tuple(Of unordered_map(Of String, Int32), equatable_only) =
            tuple.emplace_of(m2, New equatable_only(5))
        Dim t2c As tuple(Of unordered_map(Of String, Int32), equatable_only) =
            tuple.emplace_of(m3, New equatable_only(5))
        assertion.is_true(t2a.EqualsT(t2b))
        assertion.is_true(t2a.Equals(DirectCast(t2b, Object)))
        assertion.is_true(t2a = t2b)
        assertion.is_false(t2a <> t2b)
        assertion.is_true(t2a = DirectCast(t2b, Object))
        assertion.is_false(t2a <> DirectCast(t2b, Object))
        assertion.is_true(equal(t2a, t2b))
        assertion.is_false(t2a.EqualsT(t2c))
        assertion.is_false(t2a = t2c)
        assertion.is_true(t2a <> t2c)
        assertion.is_false(equal(t2a, t2c))
        assertion.is_false(t2a.Equals(null_obj))
        assertion.is_false(t2a.Equals(str_obj))
        assertion.is_false(t2a = null_obj)
        assertion.is_true(t2a <> null_obj)
        assertion.is_false(t2a = str_obj)
        assertion.is_true(t2a <> str_obj)

        Dim t3a As tuple(Of unordered_map(Of String, Int32), equatable_only, plain_ref) =
            tuple.emplace_of(m1, New equatable_only(5), p1)
        Dim t3b As tuple(Of unordered_map(Of String, Int32), equatable_only, plain_ref) =
            tuple.emplace_of(m2, New equatable_only(5), p1)
        Dim t3c As tuple(Of unordered_map(Of String, Int32), equatable_only, plain_ref) =
            tuple.emplace_of(m2, New equatable_only(5), p2)
        assertion.is_true(t3a.EqualsT(t3b))
        assertion.is_true(t3a.Equals(DirectCast(t3b, Object)))
        assertion.is_true(t3a = t3b)
        assertion.is_false(t3a <> t3b)
        assertion.is_true(equal(t3a, t3b))
        assertion.is_false(t3a.EqualsT(t3c))
        assertion.is_false(t3a = t3c)
        assertion.is_true(t3a <> t3c)
        assertion.is_false(t3a.Equals(DirectCast(t2a, Object)))

        Dim t8a As tuple(Of Int32, String, Boolean, Int64, UInt32, unordered_map(Of String, Int32), equatable_only, plain_ref) =
            tuple.emplace_of(1, "x", True, 2L, 3UI, m1, New equatable_only(9), p1)
        Dim t8b As tuple(Of Int32, String, Boolean, Int64, UInt32, unordered_map(Of String, Int32), equatable_only, plain_ref) =
            tuple.emplace_of(1, "x", True, 2L, 3UI, m2, New equatable_only(9), p1)
        Dim t8c As tuple(Of Int32, String, Boolean, Int64, UInt32, unordered_map(Of String, Int32), equatable_only, plain_ref) =
            tuple.emplace_of(1, "x", True, 2L, 3UI, m2, New equatable_only(9), p2)
        assertion.is_true(t8a.EqualsT(t8b))
        assertion.is_true(t8a.Equals(DirectCast(t8b, Object)))
        assertion.is_true(t8a = t8b)
        assertion.is_false(t8a <> t8b)
        assertion.is_true(equal(t8a, t8b))
        assertion.is_false(t8a.EqualsT(t8c))
        assertion.is_false(t8a = t8c)
        assertion.is_true(t8a <> t8c)
        assertion.is_false(t8a.Equals(null_obj))
        assertion.is_false(t8a.Equals(str_obj))
        Return True
    End Function

    Private Shared Function byte_array_hash_order_and_unrelated_object_case() As Boolean
        Dim t2a As tuple(Of Byte(), Int32) = tuple.emplace_of(New Byte() {1, 2}, 7)
        Dim t2b As tuple(Of Byte(), Int32) = tuple.emplace_of(New Byte() {1, 2}, 7)
        Dim t2c As tuple(Of Byte(), Int32) = tuple.emplace_of(New Byte() {1, 3}, 7)
        assertion.is_true(t2a.EqualsT(t2b))
        assertion.is_true(t2a.Equals(CObj(t2b)))
        assertion.equal(t2a.GetHashCode(), t2b.GetHashCode())
        assertion.is_false(t2a.EqualsT(t2c))
        assertion.is_false(t2a.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(t2a.Equals(CObj("unrelated")))
        assertion.not_equal(tuple.of(1, 2).GetHashCode(), tuple.of(2, 1).GetHashCode())

        Dim hs As New System.Collections.Generic.HashSet(Of tuple(Of Byte(), Int32))()
        assertion.is_true(hs.Add(t2a))
        assertion.is_true(hs.Contains(t2b))
        assertion.is_false(hs.Contains(t2c))

        Dim us As New unordered_set(Of tuple(Of Byte(), Int32))()
        assertion.is_true(us.emplace(t2a).second)
        assertion.not_equal(us.find(t2b), us.end())
        assertion.equal(us.find(t2c), us.end())

        Dim t8a As tuple(Of Byte(), Int32, Int32, Int32, Int32, Int32, Int32, Byte()) =
            tuple.emplace_of(New Byte() {1}, 2, 3, 4, 5, 6, 7, New Byte() {8, 9})
        Dim t8b As tuple(Of Byte(), Int32, Int32, Int32, Int32, Int32, Int32, Byte()) =
            tuple.emplace_of(New Byte() {1}, 2, 3, 4, 5, 6, 7, New Byte() {8, 9})
        assertion.is_true(t8a.EqualsT(t8b))
        assertion.equal(t8a.GetHashCode(), t8b.GetHashCode())
        assertion.is_false(t8a.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(t8a.Equals(CObj("unrelated")))
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return create_case() AndAlso
               random_compare_case() AndAlso
               predefined_compare_case() AndAlso
               object_compare_case() AndAlso
               non_comparable_equals_case() AndAlso
               byte_array_hash_order_and_unrelated_object_case()
    End Function
End Class
