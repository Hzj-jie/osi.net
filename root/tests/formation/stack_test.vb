
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class stack_test
    <test>
    Private Shared Sub compare_and_clone()
        Dim a As New stack(Of Int32)()
        Dim b As New stack(Of Int32)()
        assertion.equal(a.CompareTo(a), 0)
        assertion.equal(a.CompareTo(b), 0)
        assertion.more(a.CompareTo(DirectCast(Nothing, stack(Of Int32))), 0)

        a.push(1)
        a.push(2)
        b.push(1)
        b.push(2)
        assertion.equal(a.CompareTo(b), 0)

        Dim c As stack(Of Int32) = a.CloneT()
        assertion.equal(a.CompareTo(c), 0)
        c.push(3)
        assertion.less(a.CompareTo(c), 0)
        assertion.more(c.CompareTo(a), 0)
        assertion.equal(c.size(), CUInt(3))
        assertion.equal(c.back(), 3)
        c.pop()
        assertion.equal(a.CompareTo(c), 0)
    End Sub

    Private Sub New()
    End Sub
End Class
