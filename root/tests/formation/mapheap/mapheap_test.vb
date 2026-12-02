
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.root.connector
Imports osi.root.formation

<test>
Public NotInheritable Class mapheap_clone_and_heap_compare_test
    <test>
    Private Shared Sub mapheap_clone_is_independent()
        Dim a As New mapheap(Of String, Int32)()
        a.emplace("k1", 10)
        a.emplace("k2", 20)
        a.emplace("k3", 30)
        Dim b As mapheap(Of String, Int32) = a.CloneT()
        b.emplace("k4", 40)
        b.erase("k1")
        assertion.equal(a.size(), 3)
        assertion.equal(b.size(), 3)
        assertion.not_equal(a.find("k1"), a.end())
        assertion.equal((+a.find("k1")).first, 10)
        assertion.equal((+a.find("k2")).first, 20)
        assertion.equal((+a.find("k3")).first, 30)
        assertion.equal(a.find("k4"), a.end())
        assertion.equal(b.find("k1"), b.end())
        assertion.equal((+b.find("k2")).first, 20)
        assertion.equal((+b.find("k3")).first, 30)
        assertion.equal((+b.find("k4")).first, 40)
    End Sub

    <test>
    Private Shared Sub heap_compare_works()
        Dim h1 As New heap(Of Int32)()
        Dim h2 As New heap(Of Int32)()
        h1.push(1)
        h1.push(2)
        h2.push(1)
        assertion.more(h1.CompareTo(h2), 0)
        assertion.less(h2.CompareTo(h1), 0)
        h2.push(2)
        assertion.equal(h1.CompareTo(h2), 0)
    End Sub

    <test>
    Private Shared Sub mapheap_case_without_validation_runs_cleanly()
        Dim c As New mapheap_case(False)
        assertion.is_true(c.prepare())
        For i As Int32 = 0 To 255
            assertion.is_true(c.run())
        Next
        assertion.is_true(c.finish())
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class mapheap_test
    Inherits repeat_case_wrapper

    Private Shared ReadOnly round As Int64

    Shared Sub New()
        round = 1000000 << (If(isreleasebuild(), 2, 0))
    End Sub

    Public Sub New()
        MyBase.New(New mapheap_case(True), round)
    End Sub
End Class
