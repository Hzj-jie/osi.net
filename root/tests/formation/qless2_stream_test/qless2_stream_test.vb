
Imports osi.root.constants
Imports osi.root.formation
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

    Private Sub New()
    End Sub
End Class
