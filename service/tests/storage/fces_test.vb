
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
Imports store_t = osi.root.formation.unordered_map(Of osi.root.connector.array_ref(Of Byte),
                                                      osi.root.formation.pair(Of System.Int64, System.Int64))

Public Class fces_test
    Inherits istrkeyvt_case

    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub

    Protected Overrides Function create_istrkeyvt(ByVal r As ref(Of istrkeyvt)) As event_comb
        Return fces.ctor(r, virtdisk.memory_virtdisk(), virtdisk.memory_virtdisk())
    End Function
End Class

Public NotInheritable Class fces_perf_test
    Inherits fces_test

    Public Sub New()
        MyBase.New(New default_istrkeyvt_perf_case())
    End Sub
End Class

<test>
Public NotInheritable Class fces_key_isolation_test
    <test>
    Private Shared Sub write_and_list_do_not_alias_key_buffers()
        Dim f As New ref(Of fces)()
        assertion.is_true(async_sync(fces.ctor(f, virtdisk.memory_virtdisk(), virtdisk.memory_virtdisk())))
        assertion.is_not_null(+f)

        Dim key() As Byte = {1, 2, 3, 4}
        Dim value() As Byte = {10, 20, 30}
        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync((+f).write_new(key, value, ok)))
        assertion.is_true(+ok)

        key(0) = 99
        Dim it As New ref(Of store_t.iterator)()
        Dim exists As New ref(Of Boolean)()
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2, 3, 4}, it, exists)))
        assertion.is_true(+exists)
        Dim missing_it As New ref(Of store_t.iterator)()
        assertion.is_true(async_sync((+f).seek(key, missing_it, exists)))
        assertion.is_false(+exists)

        Dim read_val As New ref(Of Byte())()
        assertion.is_true(async_sync((+f).read_existing(+it, read_val)))
        assertion.array_equal(+read_val, value)

        Dim keys As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync((+f).list(keys)))
        assertion.is_not_null(+keys)
        assertion.equal((+keys).size(), uint32_1)
        assertion.array_equal((+keys)(0), New Byte() {1, 2, 3, 4})

        Dim listed() As Byte = (+keys)(0)
        listed(1) = 88
        assertion.is_true(async_sync((+f).seek(New Byte() {1, 2, 3, 4}, it, exists)))
        assertion.is_true(+exists)
        assertion.is_true(async_sync((+f).read_existing(+it, read_val)))
        assertion.array_equal(+read_val, value)

        Dim keys2 As New ref(Of vector(Of Byte()))()
        assertion.is_true(async_sync((+f).list(keys2)))
        assertion.is_not_null(+keys2)
        assertion.equal((+keys2).size(), uint32_1)
        assertion.array_equal((+keys2)(0), New Byte() {1, 2, 3, 4})
    End Sub

    Private Sub New()
    End Sub
End Class
