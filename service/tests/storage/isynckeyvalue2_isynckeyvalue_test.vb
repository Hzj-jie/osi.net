
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage
Imports store_t = osi.root.formation.unordered_map(Of osi.root.connector.array_ref(Of Byte), Byte())

Public Class isynckeyvalue2_isynckeyvalue_test
    Inherits istrkeyvt_case

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        Return memory2.ctor()
    End Function
End Class

<test>
Public NotInheritable Class memory2_test
    <test>
    Private Shared Sub bounded_storage_and_valuesize_accounting()
        Dim m As New memory2(10)
        Dim cap As Int64 = 0
        Dim vs As Int64 = 0
        Dim is_full As Boolean = False
        Dim is_empty As Boolean = False
        Dim r As Boolean = False
        Dim it As store_t.iterator = Nothing
        Dim data() As Byte = Nothing

        assertion.is_true(m.capacity(cap))
        assertion.equal(cap, 10L)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)
        assertion.is_true(m.empty(is_empty))
        assertion.is_true(is_empty)

        assertion.is_true(m.write_new({1}, {1, 2, 3, 4, 5, 6}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        assertion.is_true(m.seek({1}, it, r))
        assertion.is_true(r)
        assertion.is_true(m.append_existing(it, {7, 8, 9, 10, 11}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)
        assertion.is_true(m.read_existing(it, data))
        assertion.array_equal(data, New Byte() {1, 2, 3, 4, 5, 6})

        assertion.is_true(m.append_existing(it, {7, 8, 9, 10}, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 10L)
        assertion.is_true(m.full(is_full))
        assertion.is_true(is_full)
        assertion.is_true(m.read_existing(it, data))
        assertion.array_equal(data, New Byte() {1, 2, 3, 4, 5, 6, 7, 8, 9, 10})

        assertion.is_true(m.write_new({2}, {1}, r))
        assertion.is_false(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 10L)

        assertion.is_true(m.delete_existing(it, r))
        assertion.is_true(r)
        assertion.is_true(m.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(m.full(is_full))
        assertion.is_false(is_full)

        Dim kv As isynckeyvalue = New isynckeyvalue2_isynckeyvalue(Of store_t.iterator)(m)
        assertion.is_true(kv.modify({1}, {1, 2, 3, 4, 5, 6}, r))
        assertion.is_true(r)
        assertion.is_true(kv.valuesize(vs))
        assertion.equal(vs, 6L)
        assertion.is_true(kv.modify({1}, {1, 2, 3, 4, 5, 6, 7, 8, 9, 10}, r))
        assertion.is_true(r)
        assertion.is_true(kv.valuesize(vs))
        assertion.equal(vs, 10L)
        assertion.is_true(kv.full(is_full))
        assertion.is_true(is_full)
        assertion.is_true(kv.modify({1}, {1, 2, 3}, r))
        assertion.is_true(r)
        assertion.is_true(kv.valuesize(vs))
        assertion.equal(vs, 3L)
        assertion.is_true(kv.full(is_full))
        assertion.is_false(is_full)
        assertion.is_true(kv.retire())
        assertion.is_true(kv.valuesize(vs))
        assertion.equal(vs, 0L)
        assertion.is_true(kv.full(is_full))
        assertion.is_false(is_full)

        Dim unbounded As New memory2()
        assertion.is_true(unbounded.write_new({1}, {1, 2, 3, 4}, r))
        assertion.is_true(r)
        assertion.is_true(unbounded.valuesize(vs))
        assertion.equal(vs, 4L)
        assertion.is_true(unbounded.full(is_full))
        assertion.is_false(is_full)
    End Sub

    <test>
    Private Shared Sub key_value_and_list_do_not_alias_buffers()
        Dim m As New memory2()
        Dim k() As Byte = {1, 2, 3}
        Dim v() As Byte = {10, 20, 30}
        Dim r As Boolean = False
        assertion.is_true(m.write_new(k, v, r))
        assertion.is_true(r)
        k(0) = 99
        v(0) = 88

        Dim it As store_t.iterator = Nothing
        assertion.is_true(m.seek({1, 2, 3}, it, r))
        assertion.is_true(r)
        Dim data() As Byte = Nothing
        assertion.is_true(m.read_existing(it, data))
        assertion.array_equal(data, New Byte() {10, 20, 30})

        Dim keys As vector(Of Byte()) = Nothing
        assertion.is_true(m.list(keys))
        assertion.equal(keys.size(), uint32_1)
        keys(0)(0) = 77

        assertion.is_true(m.seek({1, 2, 3}, it, r))
        assertion.is_true(r)
        assertion.is_true(m.list(keys))
        assertion.equal(keys.size(), uint32_1)
        assertion.array_equal(keys(0), New Byte() {1, 2, 3})
    End Sub

    <test>
    Private Shared Sub modify_preserves_existing_value_when_new_value_exceeds_capacity()
        Dim kv As isynckeyvalue = New isynckeyvalue2_isynckeyvalue(Of store_t.iterator)(New memory2(10))
        Dim r As Boolean = False
        assertion.is_true(kv.modify({1}, {10, 20, 30}, r))
        assertion.is_true(r)

        Dim oversized() As Byte = {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11}
        assertion.is_true(kv.modify({1}, oversized, r))
        assertion.is_false(r)

        Dim data() As Byte = Nothing
        assertion.is_true(kv.read({1}, data))
        assertion.array_equal(data, New Byte() {10, 20, 30})
        Dim vs As Int64 = 0
        assertion.is_true(kv.valuesize(vs))
        assertion.equal(vs, 3L)
    End Sub

    Private Sub New()
    End Sub
End Class
