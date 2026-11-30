
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class atomic_ops_test
    <test>
    Private Shared Sub increment_respects_bounds_without_overshoot()
        Dim v As Int32 = 0
        Const max_v As UInt32 = 2
        Dim failed As New atomic_int()
        Dim threads(3) As Thread
        For t As Int32 = 0 To threads.Length() - 1
            threads(t) = New Thread(Sub()
                                        For i As Int32 = 0 To 50000
                                            atomic.increment(v, max_v)
                                            Dim cur As Int32 = atomic.read(v)
                                            If cur > max_v OrElse cur < 0 Then
                                                failed.increment()
                                            End If
                                            atomic.decrement(v, 0)
                                            cur = atomic.read(v)
                                            If cur > max_v OrElse cur < 0 Then
                                                failed.increment()
                                            End If
                                        Next
                                    End Sub)
            threads(t).Start()
        Next
        For Each th As Thread In threads
            th.Join()
        Next
        assertion.equal(+failed, 0)
        Dim at_max As Int32 = max_int32
        assertion.is_false(atomic.increment(at_max, max_uint32))
        assertion.equal(at_max, max_int32)
        Dim at_min As Int32 = min_int32
        assertion.is_false(atomic.decrement(at_min, min_int32))
        assertion.equal(at_min, min_int32)
    End Sub

    <test>
    Private Shared Sub clear_if_not_nothing_preserves_output_on_miss()
        Dim target As String = Nothing
        Dim sentinel As String = "keep"
        assertion.is_false(atomic.clear_if_not_nothing(target, sentinel))
        assertion.equal(sentinel, "keep")

        target = "value"
        Dim cleared As String = Nothing
        assertion.is_true(atomic.clear_if_not_nothing(target, cleared))
        assertion.equal(cleared, "value")
        assertion.is_null(atomic.read(target))
    End Sub

    <test>
    Private Shared Sub atomic_64bit_types_and_bool_reset()
        Dim u64 As New atomic_uint64(CULng(max_uint32))
        assertion.equal(+u64, CULng(max_uint32))
        assertion.equal(u64.increment(), CULng(max_uint32) + CULng(1))
        assertion.equal(u64.add(CULng(10)), CULng(max_uint32) + CULng(11))
        assertion.equal(u64.decrement(), CULng(max_uint32) + CULng(10))
        assertion.equal(u64.compare_exchange(CULng(5), CULng(max_uint32) + CULng(10)), CULng(max_uint32) + CULng(10))
        assertion.equal(u64.exchange(CULng(99)), CULng(5))
        assertion.equal(+u64, CULng(99))

        Dim ul As New atomic_ulong(CULng(max_uint32) + CULng(100))
        assertion.equal(+ul, CULng(max_uint32) + CULng(100))
        assertion.equal(ul.increment(), CULng(max_uint32) + CULng(101))
        assertion.equal(ul.decrement(), CULng(max_uint32) + CULng(100))

        Dim al As New atomic_long(CLng(max_int32) + CLng(10))
        assertion.equal(+al, CLng(max_int32) + CLng(10))
        assertion.equal(al.increment(), CLng(max_int32) + CLng(11))
        assertion.equal(al.decrement(), CLng(max_int32) + CLng(10))

        Dim b As New atomic_bool(False)
        assertion.is_true(b.init_state())
        assertion.is_false(b.reset())
        assertion.is_true(b.inc())
        assertion.is_true(b.true_())
        assertion.is_false(b.init_state())
        assertion.is_true(b.reset())
        assertion.is_true(b.init_state())
        assertion.is_true(b.false_())
        assertion.is_false(b.reset())
    End Sub

    <test>
    Private Shared Sub increment_signed_max_supports_negative_and_extremes()
        Dim v As Int32 = -10
        assertion.is_true(atomic.increment(v, -8))
        assertion.equal(v, -9)
        assertion.is_true(atomic.increment(v, -8))
        assertion.equal(v, -8)
        assertion.is_false(atomic.increment(v, -8))
        assertion.equal(v, -8)

        Dim at_min As Int32 = min_int32
        assertion.is_false(atomic.increment(at_min, min_int32))
        assertion.equal(at_min, min_int32)
        assertion.is_true(atomic.increment(at_min, min_int32 + 1))
        assertion.equal(at_min, min_int32 + 1)
        assertion.is_false(atomic.increment(at_min, min_int32 + 1))
        assertion.equal(at_min, min_int32 + 1)

        Dim below_max As Int32 = max_int32 - 1
        assertion.is_true(atomic.increment(below_max, max_int32))
        assertion.equal(below_max, max_int32)
        assertion.is_false(atomic.increment(below_max, max_int32))
        assertion.equal(below_max, max_int32)
    End Sub

    Private Sub New()
    End Sub
End Class
