
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

<attributes.test>
Public NotInheritable Class list_unit_test
    <attributes.test>
    Private Shared Sub erase_returns_next_iterator()
        Dim l As list(Of Int32) = list.of(1, 2, 3)
        Dim it As list(Of Int32).iterator = l.erase(l.begin())
        assertion.not_equal(it, l.end())
        assertion.equal(+it, 2)
        it = l.erase(it)
        assertion.not_equal(it, l.end())
        assertion.equal(+it, 3)
        it = l.erase(it)
        assertion.equal(it, l.end())
        assertion.is_true(l.empty())
    End Sub

    <attributes.test>
    Private Shared Sub compare_to_handles_null_and_non_list()
        Dim l As list(Of Int32) = list.of(1, 2)
        assertion.equal(l.CompareTo(l), 0)
        assertion.more(l.CompareTo(DirectCast(Nothing, list(Of Int32))), 0)
        assertion.more(l.CompareTo(DirectCast(Nothing, Object)), 0)
        assertion.more(l.CompareTo(DirectCast("not-a-list", Object)), 0)
    End Sub

    <attributes.test>
    Private Shared Sub to_string_has_no_trailing_separator()
        assertion.equal(New list(Of Int32)().ToString(","), "")
        assertion.equal(list.of(1).ToString(","), "1")
        assertion.equal(list.of(1, 2, 3).ToString(","), "1,2,3")
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class list_test
    Inherits repeat_case_wrapper

    Private Shared Function round() As Int64
        Return (1000000 << (If(isreleasebuild(), 2, 0)))
    End Function

    Public Sub New()
        MyBase.New(New list_case(True), round())
    End Sub
End Class
