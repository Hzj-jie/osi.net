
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

    Private Sub New()
    End Sub
End Class
