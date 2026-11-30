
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

    Public Overrides Function run() As Boolean
        Return create_case() AndAlso
               random_compare_case() AndAlso
               predefined_compare_case() AndAlso
               object_compare_case()
    End Function
End Class
