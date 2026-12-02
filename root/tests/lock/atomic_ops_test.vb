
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

    <test>
    Private Shared Sub set_if_nothing_destroys_rejected_candidates()
        Dim target As Object = Nothing
        Dim destroyed As New atomic_int()
        Dim last_destroyed As Object = Nothing
        Dim destroy_cb As Action(Of Object) = Sub(ByVal o As Object)
                                                  destroyed.increment()
                                                  last_destroyed = o
                                              End Sub

        assertion.is_false(atomic.set_if_nothing(target, DirectCast(Nothing, Object), destroy_cb))
        assertion.equal(+destroyed, 0)
        assertion.is_null(target)

        Dim first As New Object()
        assertion.is_true(atomic.set_if_nothing(target, first, destroy_cb))
        assertion.reference_equal(target, first)
        assertion.equal(+destroyed, 0)

        Dim second As New Object()
        assertion.is_false(atomic.set_if_nothing(target, second, destroy_cb))
        assertion.reference_equal(target, first)
        assertion.equal(+destroyed, 1)
        assertion.reference_equal(last_destroyed, second)

        assertion.is_false(atomic.set_if_nothing(target, DirectCast(Nothing, Object), destroy_cb))
        assertion.equal(+destroyed, 1)

        ' Under contention, exactly one candidate wins and all losing candidates are destroyed.
        Const thread_count As Int32 = 8
        For round As Int32 = 0 To 99
            Dim slot As Object = Nothing
            Dim wins As New atomic_int()
            Dim round_destroyed As New atomic_int()
            Dim threads(thread_count - 1) As Thread
            Dim start_barrier As New Barrier(thread_count)
            For t As Int32 = 0 To thread_count - 1
                threads(t) = New Thread(Sub()
                                            Dim candidate As New Object()
                                            start_barrier.SignalAndWait()
                                            If atomic.set_if_nothing(slot,
                                                                     candidate,
                                                                     Sub(ByVal lost As Object)
                                                                         assertion.reference_equal(lost, candidate)
                                                                         round_destroyed.increment()
                                                                     End Sub) Then
                                                wins.increment()
                                            End If
                                        End Sub)
                threads(t).Start()
            Next
            For Each th As Thread In threads
                th.Join()
            Next
            assertion.is_not_null(slot)
            assertion.equal(+wins, 1)
            assertion.equal(+round_destroyed, thread_count - 1)
        Next
    End Sub

    <test>
    Private Shared Sub create_if_nothing_rejects_nothing_from_ctor()
        Dim destroyed As New atomic_int()
        Dim last_destroyed As Object = Nothing
        Dim destroy_cb As Action(Of Object) = Sub(ByVal o As Object)
                                                  assertion.is_not_null(o)
                                                  destroyed.increment()
                                                  last_destroyed = o
                                              End Sub

        ' Case 1: target is Nothing and ctor() returns Nothing.
        Dim target As Object = Nothing
        assertion.is_false(atomic.create_if_nothing(target,
                                                    Function() As Object
                                                        Return Nothing
                                                    End Function,
                                                    destroy_cb))
        assertion.is_null(target)
        assertion.equal(+destroyed, 0)

        ' Case 2: target is populated during ctor() and ctor() returns Nothing (destroy must not be called).
        Dim winner As New Object()
        assertion.is_false(atomic.create_if_nothing(target,
                                                    Function() As Object
                                                        atomic.eva(target, winner)
                                                        Return Nothing
                                                    End Function,
                                                    destroy_cb))
        assertion.reference_equal(target, winner)
        assertion.equal(+destroyed, 0)

        ' Case 3: target is populated during ctor() and ctor() returns a non-null candidate (destroy is called).
        Dim target2 As Object = Nothing
        Dim winner2 As New Object()
        Dim loser2 As New Object()
        assertion.is_false(atomic.create_if_nothing(target2,
                                                    Function() As Object
                                                        atomic.eva(target2, winner2)
                                                        Return loser2
                                                    End Function,
                                                    destroy_cb))
        assertion.reference_equal(target2, winner2)
        assertion.equal(+destroyed, 1)
        assertion.reference_equal(last_destroyed, loser2)

        ' Case 4: normal creation succeeds without calling destroy.
        Dim target3 As Object = Nothing
        Dim created As New Object()
        assertion.is_true(atomic.create_if_nothing(target3,
                                                   Function() As Object
                                                       Return created
                                                   End Function,
                                                   destroy_cb))
        assertion.reference_equal(target3, created)
        assertion.equal(+destroyed, 1)
    End Sub

    <test>
    Private Shared Sub atomic_uint_null_operators_return_zero()
        Dim nu As atomic_uint = Nothing
        Dim nu32 As atomic_uint32 = Nothing
        Dim nu64 As atomic_uint64 = Nothing
        Dim nul As atomic_ulong = Nothing

        assertion.equal(+nu, CUInt(0))
        assertion.equal(CType(nu, UInt32), CUInt(0))
        assertion.equal(+nu32, CUInt(0))
        assertion.equal(CType(nu32, UInt32), CUInt(0))
        assertion.equal(+nu64, CULng(0))
        assertion.equal(CType(nu64, UInt64), CULng(0))
        assertion.equal(+nul, CULng(0))
        assertion.equal(CType(nul, UInt64), CULng(0))
    End Sub

    Private Sub New()
    End Sub
End Class
