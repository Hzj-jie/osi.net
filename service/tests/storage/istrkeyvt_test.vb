
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

Public Class istrkeyvt_test
    Inherits istrkeyvt_case

    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        Return adapt(New memory())
    End Function
End Class

Public Class istrkeyvt_perf_test
    Inherits istrkeyvt_test

    Public Sub New()
        MyBase.New(New default_istrkeyvt_perf_case())
    End Sub
End Class

<test>
Public NotInheritable Class memory_test
    <test>
    Private Shared Sub bounded_storage_and_full_transitions()
        Dim m As New memory(10)
        Dim cap As Int64 = 0
        Dim vs As Int64 = 0
        Dim is_full As Boolean = False
        Dim r As Boolean = False
        Dim data() As Byte = Nothing

        assertion.is_true(m.capacity(cap))
        assertion.equal(cap, 10L)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.append({1}, {1, 2, 3, 4, 5, 6}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.append({1}, {7, 8, 9, 10, 11}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(m.read({1}, data))
        assertion.array_equal(data, New Byte() {1, 2, 3, 4, 5, 6})

        assertion.is_true(m.append({1}, {7, 8, 9, 10}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 10L)
        assertion.is_true(m.full(is_full))
        assertion.is_true(is_full)

        assertion.is_true(m.modify({2}, {1}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 10L)

        assertion.is_true(m.modify({1}, {1, 2, 3}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 3L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.modify({1}, {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 3L)
        assertion.is_true(m.read({1}, data))
        assertion.array_equal(data, New Byte() {1, 2, 3})

        assertion.is_true(m.delete({1}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        Dim unbounded As New memory()
        assertion.is_true(unbounded.append({1}, {1, 2, 3, 4}, r))
        assertion.is_true(r)
        assertion.is_true(unbounded.modify({2}, {1, 2}, r))
        assertion.is_true(r)
        assertion.is_true(unbounded.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(unbounded.full(is_full))
        assertion.is_false(is_full)
    End Sub

    <test>
    Private Shared Sub key_value_and_list_do_not_alias_buffers()
        Dim m As New memory()
        Dim k1() As Byte = {1, 2, 3}
        Dim v1() As Byte = {10, 20, 30}
        Dim r As Boolean = False
        assertion.is_true(m.append(k1, v1, r))
        assertion.is_true(r)
        k1(0) = 99
        v1(0) = 88

        Dim data() As Byte = Nothing
        assertion.is_true(m.read({1, 2, 3}, data))
        assertion.array_equal(data, New Byte() {10, 20, 30})

        Dim k2() As Byte = {4, 5, 6}
        Dim v2() As Byte = {40, 50, 60}
        assertion.is_true(m.modify(k2, v2, r))
        assertion.is_true(r)
        k2(0) = 77
        v2(0) = 66

        assertion.is_true(m.read({4, 5, 6}, data))
        assertion.array_equal(data, New Byte() {40, 50, 60})

        Dim keys As vector(Of Byte()) = Nothing
        assertion.is_true(m.list(keys))
        assertion.equal(keys.size(), CUInt(2))
        keys(0)(0) = 123
        keys(1)(0) = 124

        assertion.is_true(m.seek({1, 2, 3}, r))
        assertion.is_true(r)
        assertion.is_true(m.seek({4, 5, 6}, r))
        assertion.is_true(r)
    End Sub

    Private Sub New()
    End Sub
End Class
