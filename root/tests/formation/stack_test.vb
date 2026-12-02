
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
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

    <test>
    Private Shared Sub copy_and_vector_constructors_isolate_state()
        Dim vec As vector(Of Int32) = vector.emplace_of(10, 20)
        Dim from_vec As New stack(Of Int32)(vec)
        vec.push_back(30)
        assertion.equal(from_vec.size(), CUInt(2))
        assertion.equal(from_vec.back(), 20)
        from_vec.push(40)
        assertion.equal(vec.size(), CUInt(3))
        assertion.equal(vec.back(), 30)

        Dim direct_copy As New stack(Of Int32)(from_vec)
        assertion.equal(direct_copy.CompareTo(from_vec), 0)
        direct_copy.pop()
        assertion.equal(direct_copy.size(), CUInt(2))
        assertion.equal(from_vec.size(), CUInt(3))
        from_vec.push(50)
        assertion.equal(direct_copy.size(), CUInt(2))

        Dim copied As stack(Of Int32) = Nothing
        assertion.is_true(copy(copied, from_vec))
        assertion.not_reference_equal(copied, from_vec)
        assertion.equal(copied.CompareTo(from_vec), 0)
        copied.push(60)
        assertion.equal(copied.size(), CUInt(5))
        assertion.equal(from_vec.size(), CUInt(4))
        assertion.equal(from_vec.back(), 50)
    End Sub

    Private Sub New()
    End Sub
End Class
