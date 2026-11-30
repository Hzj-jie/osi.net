
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class unique_weak_map_test
    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Sub insert_ephemeral(ByVal m As unique_weak_map(Of String, Object), ByVal key As String)
        assertion.is_true(m.set(key, New Object()))
    End Sub

    Private Shared Sub force_gc()
        GC.Collect()
        GC.WaitForPendingFinalizers()
        GC.Collect()
    End Sub

    <test>
    Private Shared Sub set_replaces_collected_entry_and_erase_reports_dead_entry_false()
        Dim m As New unique_weak_map(Of String, Object)()
        insert_ephemeral(m, "k1")
        insert_ephemeral(m, "k2")
        force_gc()

        Dim fresh As New Object()
        assertion.is_true(m.set("k1", fresh))
        Dim got As Object = Nothing
        assertion.is_true(m.get("k1", got))
        assertion.reference_equal(got, fresh)

        Dim erased As Object = Nothing
        assertion.is_false(m.erase("k2", erased))
        assertion.is_null(erased)
        assertion.equal(m.size(), CUInt(1))

        Dim dup As New Object()
        assertion.is_false(m.set("k1", dup))
        assertion.is_true(m.erase("k1", erased))
        assertion.reference_equal(erased, fresh)
        assertion.is_true(m.empty())
        GC.KeepAlive(fresh)
    End Sub

    Private Sub New()
    End Sub
End Class
