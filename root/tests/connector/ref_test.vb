
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.lock

Public NotInheritable Class ref_test
    Inherits gc_memory_measured_case_wrapper

    Public Sub New()
        MyBase.New(New ref_case())
    End Sub

    Protected Overrides Function max_lower_bound() As Int64
        Return ref_case.large_memory_object_size_lowerbound * ref_case.large_memory_object_count_lowerbound
    End Function

    Protected Overrides Function min_upper_bound() As Int64
        Return first_sample() + CLng(max_lower_bound() * 1.5 * 1.5)
    End Function

    Protected Overrides Function last_sample_upper_bound() As Int64
        Return min_upper_bound()
    End Function

    Private NotInheritable Class ref_case
        Inherits [case]

        Public Const large_memory_object_count_lowerbound As Int64 = 10000
        Public Const large_memory_object_size_lowerbound As Int64 = 200

        Private Class test_class
            Private Shared finalized As Int64 = 0

            Public Shared Sub clear_finalized()
                atomic.eva(finalized, 0)
            End Sub

            Public Shared Function finalized_count() As Int64
                Return atomic.read(finalized)
            End Function

            Protected Overrides Sub Finalize()
                Interlocked.Increment(finalized)
                MyBase.Finalize()
            End Sub
        End Class

        Private Shared Function hosting_and_release() As Boolean
            garbage_collector.repeat_collect()
            test_class.clear_finalized()

            Dim count As Int32 = rnd_int(100, 1000)
            Dim ps() As ref(Of test_class) = Nothing
            ReDim ps(count - 1)
            For i As Int32 = 0 To count - 1
                ps(i) = New ref(Of test_class)(New test_class())
            Next
            assertion.equal(test_class.finalized_count(), 0)
            garbage_collector.repeat_collect()
            assertion.equal(test_class.finalized_count(), 0)

            Dim released As Int32 = rnd_int(0, count)
            For i As Int32 = 0 To released - 1
                ps(i) = Nothing
            Next
#If NET8_0_OR_GREATER Then
            assertion.is_true(garbage_collector.waitfor_collect_until(
                Function() test_class.finalized_count() >= released - 1))
            assertion.more_or_equal(test_class.finalized_count(), CLng(released - 1))
#Else
            assertion.is_true(garbage_collector.waitfor_collect_until(
                Function() test_class.finalized_count() = released))
            assertion.equal(test_class.finalized_count(), released)
#End If

            For i As Int32 = 0 To count - 1
                ps(i) = Nothing
            Next
#If NET8_0_OR_GREATER Then
            ' In modern .NET (RyuJIT), a temporary expression register / stack spill slot from the allocation
            ' loop may keep the last instantiated test_class rooted until hosting_and_release() returns.
            assertion.is_true(garbage_collector.waitfor_collect_until(
                Function() test_class.finalized_count() >= count - 1))
            assertion.more_or_equal(test_class.finalized_count(), CLng(count - 1))
#Else
            assertion.is_true(garbage_collector.waitfor_collect_until(
                Function() test_class.finalized_count() = count))
            assertion.equal(test_class.finalized_count(), count)
#End If

            Return True
        End Function

#If NET8_0_OR_GREATER Then
        <MethodImpl(MethodImplOptions.NoInlining)>
        Private Shared Function allocate_test_objects(ByVal count As Int32) As ref(Of test_class)()
            Dim ps(count - 1) As ref(Of test_class)
            For i As Int32 = 0 To count - 1
                ps(i) = New ref(Of test_class)(New test_class())
            Next
            Return ps
        End Function

        Private Shared Function hosting_and_release_with_allocate_test_objects() As Boolean
            garbage_collector.repeat_collect()
            test_class.clear_finalized()

            Dim count As Int32 = rnd_int(100, 1000)
            Dim ps() As ref(Of test_class) = allocate_test_objects(count)
            assertion.equal(test_class.finalized_count(), 0)
            garbage_collector.repeat_collect()
            assertion.equal(test_class.finalized_count(), 0)

            Dim released As Int32 = rnd_int(0, count)
            For i As Int32 = 0 To released - 1
                ps(i) = Nothing
            Next
            assertion.is_true(garbage_collector.waitfor_collect_until(
                Function() test_class.finalized_count() = released))
            assertion.equal(test_class.finalized_count(), released)

            For i As Int32 = 0 To count - 1
                ps(i) = Nothing
            Next
            assertion.is_true(garbage_collector.waitfor_collect_until(
                Function() test_class.finalized_count() = count))
            assertion.equal(test_class.finalized_count(), count)

            Return True
        End Function
#End If

        Private Shared Function large_memory() As Boolean
            Using garbage_collector.force_aggressive_collecting()
                'a single character uses two bytes
                Const string_size_lowerbound As Int64 = (large_memory_object_size_lowerbound >> 1)
                Dim count As Int32 = rnd_int(large_memory_object_count_lowerbound, large_memory_object_count_lowerbound * 3)
                Dim ps() As ref(Of String) = Nothing
                ReDim ps(count - 1)
                For i As Int32 = 0 To count - 1
                    ps(i) = New ref(Of String)()
                    ps(i).set(New String(character.h, rnd_int(string_size_lowerbound, string_size_lowerbound * 3)))
                Next
                garbage_collector.repeat_collect()
                ps = Nothing
                garbage_collector.repeat_collect()
                Return True
            End Using
        End Function

        Private NotInheritable Class test_class2
            Implements IComparable(Of test_class2)

            Private ReadOnly s As String = Nothing

            Public Sub New(ByVal s As String)
                Me.s = s
            End Sub

            Public Shared Operator +(ByVal this As test_class2) As String
                Return If(this Is Nothing, Nothing, this.s)
            End Operator

            Public Function CompareTo(ByVal that As test_class2) As Int32 _
                                     Implements IComparable(Of test_class2).CompareTo
                Return compare(s, +that)
            End Function
        End Class

        Private Shared Function compares(ByVal i As ref(Of test_class2),
                                         ByVal s As String,
                                         ByVal exp As Int32) As Boolean
            assert(Not i Is Nothing)
            assertion.equal(i.CompareTo(New test_class2(s)), exp)
            assertion.equal(i.CompareTo(New ref(Of test_class2)(New test_class2(s))), exp)
            assertion.equal(i.CompareTo(DirectCast(New ref(Of test_class2)(New test_class2(s)), Object)), exp)
            Return True
        End Function

        Private Shared Function compares() As Boolean
            Const s1 As String = "ABC"
            Const s2 As String = "abc"
            Dim p As New ref(Of test_class2)(New test_class2(s1))
            Return compares(p, s1, strcmp(s1, s1)) AndAlso
                   compares(p, s2, strcmp(s1, s2))
        End Function

        Private Shared Function operators() As Boolean
            Dim p1 As ref(Of test_class) = Nothing
            Dim p2 As ref(Of test_class) = Nothing
            Dim t1 As test_class = Nothing
            Dim t2 As test_class = Nothing
            t1 = New test_class()
            t2 = New test_class()
            p1 = New ref(Of test_class)(t1)
            assertion.is_true(p1 = p1)
            assertion.is_false(p1 <> p1)
            assertion.is_true(p1 = t1)
            assertion.is_false(p1 <> t1)
            assertion.is_false(p1 = t2)
            assertion.is_true(p1 <> t2)
            p2 = New ref(Of test_class)(t2)
            assertion.is_false(p1 = p2)
            assertion.is_true(p1 <> p2)
            assertion.is_true(p2 = DirectCast(t2, Object))
            assertion.is_false(p2 <> DirectCast(t2, Object))
            assertion.is_false(p2 = DirectCast(p1, Object))
            assertion.is_true(p2 <> DirectCast(p1, Object))
            Return True
        End Function

        Private Shared Function [overrides]() As Boolean
            Dim p1 As New ref(Of test_class)(New test_class())
            assertion.is_true(p1.Equals(p1))
            assertion.is_true(p1.Equals(+p1))
            assertion.is_true(p1.Equals(New ref(Of test_class)(p1)))
            assertion.is_true(p1.Equals(+(New ref(Of test_class)(p1))))
            assertion.is_false(p1.Equals(New test_class()))
            assertion.is_false(p1.Equals(New ref(Of test_class)(New test_class())))

            Const s As String = "ABCDEF"
            Dim p2 As New ref(Of String)(s)
            assertion.equal(p2.GetHashCode(), s.GetHashCode())
            assertion.equal(p2.ToString(), s.ToString())
            assertion.equal((New ref(Of String)()).ToString(), "")

            assertion.equal((New array_ref(Of Int32)({1, 2, 3})).ToString(), "1, 2, 3")
            assertion.equal((New array_ref(Of Int32)(New Int32() {})).ToString(), "")
            assertion.equal((New array_ref(Of Int32)()).ToString(), "")

            Dim ws As String = "weak-val"
            assertion.equal((New weak_ref(Of String)(ws)).ToString(), "weak-val")
            GC.KeepAlive(ws)
            assertion.equal((New weak_ref(Of String)()).ToString(), "")

            Dim b1() As Byte = {1, 2}
            Dim b2() As Byte = {1, 2}
            Dim b3() As Byte = {1, 3}
            Dim rb1 As ref(Of Byte()) = ref.of(b1)
            Dim rb2 As ref(Of Byte()) = ref.of(b2)
            Dim rb3 As ref(Of Byte()) = ref.of(b3)
            assertion.is_true(rb1.Equals(rb2))
            assertion.equal(rb1.GetHashCode(), rb2.GetHashCode())
            assertion.is_false(rb1.Equals(rb3))

            Dim wb1 As weak_ref(Of Byte()) = weak_ref.of(b1)
            Dim wb2 As weak_ref(Of Byte()) = weak_ref.of(b2)
            Dim wb3 As weak_ref(Of Byte()) = weak_ref.of(b3)
            assertion.is_true(wb1.Equals(wb2))
            assertion.equal(wb1.GetHashCode(), wb2.GetHashCode())
            assertion.is_false(wb1.Equals(wb3))
            GC.KeepAlive(b1)
            GC.KeepAlive(b2)
            GC.KeepAlive(b3)

            Return True
        End Function

        Private Shared Function clone() As Boolean
            Dim p As New ref(Of test_class2)(New test_class2("abc"))
            Dim q As ref(Of test_class2) = Nothing
            copy(q, p)
            assertion.equal(object_compare(p.get(), q.get()), 0)
            assertion.equal(object_compare(p, q), object_compare_undetermined)
            Return True
        End Function

        Private Shared Function empty() As Boolean
            Dim p As New ref(Of UInt32)()
            assertion.is_false(p.empty())
            p.set(100)
            assertion.is_false(p.empty())
            p.set(Nothing)
            assertion.is_false(p.empty())

            Dim p2 As New ref(Of String)()
            assertion.is_true(p2.empty())
            p2.set("abc")
            assertion.is_false(p2.empty())
            p2.set("")
            assertion.is_false(p2.empty())
            p2.set(Nothing)
            assertion.is_true(p2.empty())

            Return True
        End Function

        Private Shared Function operator_less_or_great() As Boolean
            Dim p As New ref(Of String)()
            Dim str As String = guid_str()
            assertion.is_true(p < str)
            assertion.equal(+p, str)

            Dim p2 As New ref(Of Int32)()
            Dim i As Int32 = rnd_int()
            assertion.is_true(p2 < i)
            assertion.equal(+p2, i)

            assertion.is_false(DirectCast(Nothing, ref(Of Int32)) < 100)
            Return True
        End Function

        Private Shared Function null_and_unrelated_comparisons() As Boolean
            Dim zero As New ref(Of Int32)(0)
            Dim null_int_ref As ref(Of Int32) = Nothing
            Dim null_obj As Object = Nothing
            Dim unrelated_str As Object = "unrelated"
            Dim unrelated_int As Object = 123

            assertion.is_false(zero = null_int_ref)
            assertion.is_false(null_int_ref = zero)
            assertion.is_true(zero <> null_int_ref)
            assertion.is_true(null_int_ref <> zero)
            assertion.is_false(zero = null_obj)
            assertion.is_false(null_obj = zero)
            assertion.is_true(zero <> null_obj)
            assertion.is_true(null_obj <> zero)
            assertion.is_false(zero = unrelated_str)
            assertion.is_false(unrelated_str = zero)
            assertion.is_true(zero <> unrelated_str)
            assertion.is_true(unrelated_str <> zero)
            assertion.is_true(zero = CObj(0))
            assertion.is_true(CObj(0) = zero)
            assertion.is_false(zero <> CObj(0))
            assertion.is_false(zero.Equals(null_int_ref))
            assertion.is_false(zero.Equals(null_obj))
            assertion.is_false(zero.Equals(unrelated_str))
            assertion.is_true(zero.Equals(CObj(0)))
            assertion.is_true(zero.Equals(CObj(New ref(Of Int32)(0))))
            assertion.more(zero.CompareTo(null_int_ref), 0)
            assertion.more(zero.CompareTo(null_obj), 0)
            assertion.not_equal(zero.CompareTo(unrelated_str), 0)
            assertion.equal(zero.CompareTo(CObj(0)), 0)
            assertion.equal(zero.CompareTo(CObj(New ref(Of Int32)(0))), 0)

            Dim empty_cls As New ref(Of test_class)()
            Dim null_cls_ref As ref(Of test_class) = Nothing
            Dim tc As New test_class()
            Dim non_empty_cls As New ref(Of test_class)(tc)

            assertion.is_false(empty_cls = null_cls_ref)
            assertion.is_false(null_cls_ref = empty_cls)
            assertion.is_true(empty_cls <> null_cls_ref)
            assertion.is_true(null_cls_ref <> empty_cls)
            assertion.is_false(empty_cls = null_obj)
            assertion.is_false(null_obj = empty_cls)
            assertion.is_false(empty_cls = unrelated_int)
            assertion.is_false(unrelated_int = empty_cls)
            assertion.is_true(empty_cls <> unrelated_int)
            assertion.is_false(empty_cls.Equals(null_cls_ref))
            assertion.is_false(empty_cls.Equals(null_obj))
            assertion.is_false(empty_cls.Equals(unrelated_int))
            assertion.more(empty_cls.CompareTo(null_cls_ref), 0)
            assertion.more(empty_cls.CompareTo(null_obj), 0)
            assertion.not_equal(empty_cls.CompareTo(unrelated_int), 0)
            assertion.is_true(non_empty_cls.Equals(CObj(tc)))
            assertion.equal(non_empty_cls.CompareTo(CObj(tc)), 0)

            Dim arr_empty As New array_ref(Of Int32)()
            assertion.is_false(arr_empty = DirectCast(Nothing, array_ref(Of Int32)))
            assertion.is_false(arr_empty = unrelated_str)
            assertion.is_false(arr_empty.Equals(unrelated_str))
            assertion.more(arr_empty.CompareTo(DirectCast(Nothing, array_ref(Of Int32))), 0)
            assertion.not_equal(arr_empty.CompareTo(unrelated_str), 0)

            Dim raw_arr() As Int32 = {1, 2, 3}
            Dim same_arr() As Int32 = {1, 2, 3}
            Dim diff_arr() As Int32 = {1, 2, 4}
            Dim arr_ref As New array_ref(Of Int32)(raw_arr)
            assertion.is_true(arr_ref = same_arr)
            assertion.is_false(arr_ref <> same_arr)
            assertion.is_true(same_arr = arr_ref)
            assertion.is_false(same_arr <> arr_ref)
            assertion.is_false(arr_ref = diff_arr)
            assertion.is_true(arr_ref <> diff_arr)
            assertion.is_false(diff_arr = arr_ref)
            assertion.is_true(diff_arr <> arr_ref)
            assertion.is_false(raw_arr = DirectCast(Nothing, array_ref(Of Int32)))
            assertion.is_true(raw_arr <> DirectCast(Nothing, array_ref(Of Int32)))
            assertion.is_true(DirectCast(Nothing, Int32()) = DirectCast(Nothing, array_ref(Of Int32)))
            assertion.is_false(DirectCast(Nothing, Int32()) <> DirectCast(Nothing, array_ref(Of Int32)))

            Dim weak_empty As New weak_ref(Of test_class)()
            assertion.is_false(weak_empty = DirectCast(Nothing, weak_ref(Of test_class)))
            assertion.is_false(weak_empty = unrelated_int)
            assertion.is_false(weak_empty.Equals(unrelated_int))
            assertion.more(weak_empty.CompareTo(DirectCast(Nothing, weak_ref(Of test_class))), 0)
            assertion.not_equal(weak_empty.CompareTo(unrelated_int), 0)

            Return True
        End Function

        Public Overrides Function reserved_processors() As Int16
            Return CShort(Environment.ProcessorCount())
        End Function

        Public Overrides Function run() As Boolean
#If NET8_0_OR_GREATER Then
            If Not hosting_and_release_with_allocate_test_objects() Then
                Return False
            End If
#End If
            Dim r As Boolean = hosting_and_release() AndAlso
                               large_memory() AndAlso
                               compares() AndAlso
                               operators() AndAlso
                               [overrides]() AndAlso
                               clone() AndAlso
                               empty() AndAlso
                               null_and_unrelated_comparisons() AndAlso
                               operator_less_or_great()
            garbage_collector.repeat_collect()
            Return r
        End Function
    End Class
End Class
