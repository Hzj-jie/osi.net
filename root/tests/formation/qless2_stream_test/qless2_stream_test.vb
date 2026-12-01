
Imports System.Threading
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.connector

Public Class qless2_stream_test
    Inherits multithreading_case_wrapper

    Public Sub New()
        MyBase.New(New qless2_stream_case(True))
    End Sub
End Class

<attributes.test>
Public NotInheritable Class qless2_stream_bounds_test
    <attributes.test>
    Private Shared Sub pop_with_offset_and_block_pop_and_overflow()
        Dim s As New qless2_bytes_stream()
        assertion.is_true(s.push({1, 2, 3}))
        assertion.is_true(s.push({4, 5, 6}))
        Dim dst(5) As Byte
        assertion.equal(s.pop(dst, 4, 2), CLng(2))
        assertion.array_equal(dst, {0, 0, 0, 0, 1, 2})
        assertion.equal(s.pop(dst, 2, 2), CLng(1))
        assertion.equal(s.pop(dst, 3, 1), CLng(1))
        assertion.equal(s.pop(dst, 0, 2), CLng(2))
        assertion.array_equal(dst, {5, 6, 3, 4, 1, 2})
        assertion.is_true(s.empty())

        assertion.is_true(s.push({10, 20, 30}))
        assertion.is_true(s.push({40, 50}))
        assertion.is_true(s.push({60, 70}))
        assertion.array_equal(s.block_pop(7), {10, 20, 30, 40, 50, 60, 70})
        assertion.is_true(s.empty())

        assertion.equal(s.pop(dst, max_int64, 1), CLng(0))
        assertion.equal(s.pop(dst, 1, max_int64), CLng(0))
        assertion.equal(s.pop(dst, -1, 1), CLng(0))
    End Sub

    Private NotInheritable Class _10
        Inherits _int64

        Protected Overrides Function at() As Int64
            Return 10
        End Function
    End Class

    Private NotInheritable Class _16
        Inherits _int64

        Protected Overrides Function at() As Int64
            Return 16
        End Function
    End Class

    <attributes.test>
    Private Shared Sub max_size_boundary_and_concurrent_push()
        Dim bounded As New qless2_bytes_stream(Of _10)()
        assertion.is_false(bounded.push(New Byte(9) {}))
        assertion.is_true(bounded.push(New Byte(8) {}))
        assertion.equal(bounded.size(), CULng(9))
        assertion.is_false(bounded.push(New Byte(0) {}))
        assertion.equal(bounded.size(), CULng(9))

        For round As Int32 = 0 To 19
            Dim s As New qless2_bytes_stream(Of _16)()
            Dim accepted As New atomic_int()
            Dim threads(7) As Thread
            Using gate As New ManualResetEvent(False)
                For i As Int32 = 0 To threads.Length() - 1
                    threads(i) = New Thread(Sub()
                                                gate.WaitOne()
                                                For j As Int32 = 0 To 9
                                                    If s.push(New Byte(2) {}) Then
                                                        accepted.add(3)
                                                    End If
                                                Next
                                            End Sub)
                    threads(i).Start()
                Next
                gate.Set()
                For i As Int32 = 0 To threads.Length() - 1
                    threads(i).Join()
                Next
            End Using
            assertion.less(CULng(+accepted), CULng(16))
            assertion.equal(s.size(), CULng(+accepted))
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
