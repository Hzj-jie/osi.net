
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

<test>
Public NotInheritable Class capinfo_test
    <test>
    Private Shared Sub invalid_path_and_null_operator_return_zero()
        assertion.equal(+(CType(Nothing, capinfo)), uint64_0)

        Dim c_null As New capinfo(Nothing, uint64_0)
        assertion.equal(c_null.capacity(), uint64_0)
        assertion.equal(+c_null, uint64_0)

        Dim c_empty As New capinfo("", uint64_0)
        assertion.equal(c_empty.capacity(), uint64_0)
        assertion.equal(+c_empty, uint64_0)
    End Sub

    <test>
    Private Shared Sub reserved_capacity_bounds_and_valid_path()
        Dim temp_path As String = Path.GetTempPath()
        Dim c_zero As New capinfo(temp_path, uint64_0)
        assertion.more(c_zero.capacity(), uint64_0)
        assertion.equal(+c_zero, c_zero.capacity())

        Dim c_max As New capinfo(temp_path, CULng(max_int64))
        Dim cap As UInt64 = c_max.capacity()
        assertion.is_true(cap = uint64_0 OrElse cap = CULng(max_int64) + uint64_1)

        assertion.is_true(assertion.death(Sub()
                                              Dim c As New capinfo(temp_path, max_uint64)
                                              GC.KeepAlive(c)
                                          End Sub))
        assertion.is_true(assertion.death(Sub()
                                              Dim c As New capinfo(temp_path, CULng(max_int64) + uint64_1)
                                              GC.KeepAlive(c)
                                          End Sub))
        assertion.is_true(assertion.death(Sub()
                                              Dim c As New capinfo(Nothing, max_uint64)
                                              GC.KeepAlive(c)
                                          End Sub))
    End Sub

    Private Sub New()
    End Sub
End Class
