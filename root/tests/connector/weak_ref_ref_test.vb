
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

Public Class weak_ref_ref_test
    Inherits [case]

    Public Overrides Function prepare() As Boolean
        If MyBase.prepare() Then
            cd_object(Of weak_ref_ref_test).reset()
            Return True
        Else
            Return False
        End If
    End Function

    Private Shared Function wont_pin_objects() As Boolean
        Dim p As weak_ref_ref(Of cd_object(Of weak_ref_ref_test)) = weak_ref_ref.of(New cd_object(Of weak_ref_ref_test)())
        For i As Int32 = 0 To 1000
            p.set(New cd_object(Of weak_ref_ref_test)())
            garbage_collector.repeat_collect()
        Next
        assertion.more(cd_object(Of weak_ref_ref_test).destructed(), uint32_0)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return wont_pin_objects()
    End Function
End Class

<test>
Public NotInheritable Class weak_ref_ref_null_test
    <test>
    Private Shared Sub null_reference_is_empty_and_not_alive()
        Dim w As New weak_ref_ref(Of String)(CType(Nothing, String))
        Dim s As String = Nothing
        assertion.is_true(w.empty())
        assertion.is_false(w.alive())
        assertion.is_false(w.get(s))

        Dim live As String = "hello"
        w.set(live)
        assertion.is_false(w.empty())
        assertion.is_true(w.alive())
        assertion.is_true(w.get(s))
        assertion.equal(s, "hello")
        GC.KeepAlive(live)

        w.set(CType(Nothing, String))
        s = Nothing
        assertion.is_true(w.empty())
        assertion.is_false(w.alive())
        assertion.is_false(w.get(s))

        Dim wi As New weak_ref_ref(Of Int32)(0)
        Dim v As Int32 = -1
        assertion.is_false(wi.empty())
        assertion.is_true(wi.alive())
        assertion.is_true(wi.get(v))
        assertion.equal(v, 0)
        wi.set(42)
        assertion.is_true(wi.get(v))
        assertion.equal(v, 42)
    End Sub

    Private Sub New()
    End Sub
End Class
