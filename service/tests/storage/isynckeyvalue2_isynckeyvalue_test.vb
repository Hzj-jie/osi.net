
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
    Private Shared Sub null_and_empty_values_store_non_null_empty_array()
        Dim m As New memory2()
        Dim r As Boolean = False
        Dim it As store_t.iterator = Nothing
        Dim sz As Int64 = 0
        Dim data() As Byte = Nothing
        Dim kc As Int64 = 0

        assertion.is_true(m.write_new({1}, Nothing, r))
        assertion.is_true(r)
        assertion.is_true(m.seek({1}, it, r))
        assertion.is_true(r)
        assertion.is_true(m.sizeof_existing(it, sz))
        assertion.equal(sz, 0L)
        assertion.is_true(m.read_existing(it, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.append_existing(it, Nothing, r))
        assertion.is_true(r)
        assertion.is_true(m.read_existing(it, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.write_new({2}, New Byte() {}, r))
        assertion.is_true(r)
        assertion.is_true(m.seek({2}, it, r))
        assertion.is_true(r)
        assertion.is_true(m.sizeof_existing(it, sz))
        assertion.equal(sz, 0L)
        assertion.is_true(m.read_existing(it, data))
        assertion.is_not_null(data)
        assertion.equal(array_size(data), uint32_0)

        assertion.is_true(m.keycount(kc))
        assertion.equal(kc, 2L)
    End Sub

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

    Private NotInheritable Class fault_sync_kv2
        Implements isynckeyvalue2(Of store_t.iterator)

        Private ReadOnly inner As New memory2()
        Public fail_next_write As Boolean
        Public fail_write_mutated_result As Boolean
        Public reject_next_write As Boolean
        Public fail_next_rollback As Boolean
        Public reject_next_rollback As Boolean
        Private in_rollback As Boolean

        Public Function read_existing(ByVal r As store_t.iterator, ByRef value() As Byte) As Boolean _
                                     Implements isynckeyvalue2(Of store_t.iterator).read_existing
            Return inner.read_existing(r, value)
        End Function

        Public Function append_existing(ByVal r As store_t.iterator,
                                        ByVal value() As Byte,
                                        ByRef result As Boolean) As Boolean _
                                       Implements isynckeyvalue2(Of store_t.iterator).append_existing
            Return inner.append_existing(r, value, result)
        End Function

        Public Function delete_existing(ByVal r As store_t.iterator, ByRef result As Boolean) As Boolean _
                                       Implements isynckeyvalue2(Of store_t.iterator).delete_existing
            Return inner.delete_existing(r, result)
        End Function

        Public Function seek(ByVal key() As Byte,
                             ByRef r As store_t.iterator,
                             ByRef result As Boolean) As Boolean _
                            Implements isynckeyvalue2(Of store_t.iterator).seek
            Return inner.seek(key, r, result)
        End Function

        Public Function list(ByRef result As vector(Of Byte())) As Boolean _
                            Implements isynckeyvalue2(Of store_t.iterator).list
            Return inner.list(result)
        End Function

        Public Function write_new(ByVal key() As Byte,
                                  ByVal value() As Byte,
                                  ByRef result As Boolean) As Boolean _
                                 Implements isynckeyvalue2(Of store_t.iterator).write_new
            If in_rollback Then
                in_rollback = False
                If fail_next_rollback Then
                    fail_next_rollback = False
                    Return False
                End If
                If reject_next_rollback Then
                    reject_next_rollback = False
                    result = False
                    Return True
                End If
                Return inner.write_new(key, value, result)
            End If
            If fail_next_write Then
                fail_next_write = False
                result = fail_write_mutated_result
                in_rollback = True
                Return False
            End If
            If reject_next_write Then
                reject_next_write = False
                result = False
                in_rollback = True
                Return True
            End If
            Return inner.write_new(key, value, result)
        End Function

        Public Function sizeof_existing(ByVal r As store_t.iterator, ByRef result As Int64) As Boolean _
                                       Implements isynckeyvalue2(Of store_t.iterator).sizeof_existing
            Return inner.sizeof_existing(r, result)
        End Function

        Public Function full(ByRef result As Boolean) As Boolean Implements isynckeyvalue2(Of store_t.iterator).full
            Return inner.full(result)
        End Function

        Public Function empty(ByRef result As Boolean) As Boolean Implements isynckeyvalue2(Of store_t.iterator).empty
            Return inner.empty(result)
        End Function

        Public Function retire() As Boolean Implements isynckeyvalue2(Of store_t.iterator).retire
            Return inner.retire()
        End Function

        Public Function capacity(ByRef result As Int64) As Boolean _
                                Implements isynckeyvalue2(Of store_t.iterator).capacity
            Return inner.capacity(result)
        End Function

        Public Function valuesize(ByRef result As Int64) As Boolean _
                                 Implements isynckeyvalue2(Of store_t.iterator).valuesize
            Return inner.valuesize(result)
        End Function

        Public Function keycount(ByRef result As Int64) As Boolean _
                                Implements isynckeyvalue2(Of store_t.iterator).keycount
            Return inner.keycount(result)
        End Function

        Public Function heartbeat() As Boolean Implements isynckeyvalue2(Of store_t.iterator).heartbeat
            Return inner.heartbeat()
        End Function

        Public Function [stop]() As Boolean Implements isynckeyvalue2(Of store_t.iterator).stop
            Return inner.stop()
        End Function
    End Class

    <test>
    Private Shared Sub modify_preserves_caller_result_when_write_or_rollback_fails()
        Dim backing As New fault_sync_kv2()
        Dim kv As isynckeyvalue = New isynckeyvalue2_isynckeyvalue(Of store_t.iterator)(backing)
        Dim key() As Byte = {1}
        Dim orig() As Byte = {10, 20}
        Dim r As Boolean = False
        assertion.is_true(kv.modify(key, orig, r))
        assertion.is_true(r)

        backing.fail_next_write = True
        backing.fail_write_mutated_result = False
        r = True
        assertion.is_false(kv.modify(key, {30}, r))
        assertion.is_true(r)
        Dim data() As Byte = Nothing
        assertion.is_true(kv.read(key, data))
        assertion.array_equal(data, orig)

        backing.fail_next_write = True
        backing.fail_write_mutated_result = True
        r = False
        assertion.is_false(kv.modify(key, {31}, r))
        assertion.is_false(r)
        assertion.is_true(kv.read(key, data))
        assertion.array_equal(data, orig)

        backing.reject_next_write = True
        backing.fail_next_rollback = True
        r = True
        assertion.is_false(kv.modify(key, {40}, r))
        assertion.is_true(r)

        assertion.is_true(kv.modify(key, orig, r))
        assertion.is_true(r)
        backing.reject_next_write = True
        backing.reject_next_rollback = True
        r = True
        assertion.is_false(kv.modify(key, {41}, r))
        assertion.is_true(r)

        assertion.is_true(kv.modify(key, orig, r))
        assertion.is_true(r)
        backing.reject_next_write = True
        r = True
        assertion.is_true(kv.modify(key, {42}, r))
        assertion.is_false(r)
        assertion.is_true(kv.read(key, data))
        assertion.array_equal(data, orig)
    End Sub

    Private Sub New()
    End Sub
End Class
