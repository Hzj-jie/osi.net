
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class affinity_test
    <test>
    Private Shared Sub affinity_mask_uses_64bit_shifts()
        Dim mask As Int64 = 0
        assertion.is_true(thread_affinity_mask(64UI, {0UI}, mask))
        assertion.equal(mask, 1L)

        assertion.is_true(thread_affinity_mask(64UI, {31UI}, mask))
        assertion.equal(mask, &H80000000L)
        assertion.more(mask, 0L)

        assertion.is_true(thread_affinity_mask(64UI, {32UI}, mask))
        assertion.equal(mask, &H100000000L)

        assertion.is_true(thread_affinity_mask(64UI, {0UI, 31UI, 32UI, 62UI}, mask))
        assertion.equal(mask, 1L Or &H80000000L Or &H100000000L Or (1L << 62))

        assertion.is_true(thread_affinity_mask(64UI, {63UI}, mask))
        assertion.equal(mask, 1L << 63)

        assertion.is_false(thread_affinity_mask(64UI, Array.Empty(Of UInt32)(), mask))
        assertion.is_false(thread_affinity_mask(32UI, {32UI}, mask))
        assertion.is_false(thread_affinity_mask(128UI, {64UI}, mask))
    End Sub

    <test>
    Private Shared Sub loop_thread_affinity_mask_does_not_mutate_input()
        Dim input() As UInt32 = {65UI, 95UI, 96UI}
        Dim expected() As UInt32 = {65UI, 95UI, 96UI}
        Dim mask As Int64 = 0
        assertion.is_true(loop_thread_affinity_mask(64UI, input, mask))
        assertion.equal(mask, (1L << 1) Or &H80000000L Or &H100000000L)
        assertion.array_equal(input, expected)
        assertion.is_false(loop_thread_affinity_mask(64UI, Array.Empty(Of UInt32)(), mask))
        assertion.is_false(loop_thread_affinity_mask(0UI, input, mask))
        assertion.is_false(loop_set_thread_affinity())
    End Sub

    <test>
    Private Shared Sub affinity_mask_preserves_output_on_failure()
        Const sentinel As Int64 = &H55AA1234L
        Dim mask As Int64 = sentinel

        assertion.is_false(thread_affinity_mask(64UI, Array.Empty(Of UInt32)(), mask))
        assertion.equal(mask, sentinel)
        assertion.is_false(thread_affinity_mask(32UI, {32UI}, mask))
        assertion.equal(mask, sentinel)
        assertion.is_false(thread_affinity_mask(32UI, {0UI, 32UI}, mask))
        assertion.equal(mask, sentinel)
        assertion.is_false(thread_affinity_mask(128UI, {0UI, 64UI}, mask))
        assertion.equal(mask, sentinel)

        assertion.is_false(loop_thread_affinity_mask(64UI, Array.Empty(Of UInt32)(), mask))
        assertion.equal(mask, sentinel)
        assertion.is_false(loop_thread_affinity_mask(0UI, {0UI}, mask))
        assertion.equal(mask, sentinel)
        assertion.is_false(loop_thread_affinity_mask(128UI, {0UI, 64UI}, mask))
        assertion.equal(mask, sentinel)
    End Sub

    Private Sub New()
    End Sub
End Class
