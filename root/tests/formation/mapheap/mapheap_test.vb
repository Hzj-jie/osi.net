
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
        Dim b As mapheap(Of String, Int32) = a.CloneT()
        b.emplace("k3", 30)
        b.erase("k1")
        assertion.equal(a.size(), 2)
        assertion.equal(b.size(), 2)
        assertion.not_equal(a.find("k1"), a.end())
        assertion.equal(a.find("k3"), a.end())
        assertion.equal(b.find("k1"), b.end())
        assertion.not_equal(b.find("k3"), b.end())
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
