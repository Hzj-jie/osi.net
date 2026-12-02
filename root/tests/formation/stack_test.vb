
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

    Private NotInheritable Class eq_only
        Implements IEquatable(Of eq_only)

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As eq_only) As Boolean Implements IEquatable(Of eq_only).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, eq_only))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return v
        End Function
    End Class

    <test>
    Private Shared Sub equals_and_get_hash_code()
        Dim e1 As New stack(Of Int32)()
        Dim e2 As New stack(Of Int32)()
        assertion.is_true(e1.Equals(e2))
        assertion.is_true(e1.Equals(CObj(e2)))
        assertion.equal(e1.GetHashCode(), e2.GetHashCode())

        Dim a As New stack(Of Int32)()
        Dim b As New stack(Of Int32)()
        Dim c As New stack(Of Int32)()
        a.push(1)
        a.push(2)
        b.push(1)
        b.push(2)
        c.push(2)
        c.push(1)
        assertion.is_true(a.Equals(a))
        assertion.is_true(a.Equals(b))
        assertion.is_true(a.Equals(CObj(b)))
        assertion.is_true(equal(a, b))
        assertion.equal(a.GetHashCode(), b.GetHashCode())
        assertion.is_false(a.Equals(c))
        assertion.is_false(a.Equals(CObj(c)))
        assertion.is_false(a.Equals(DirectCast(Nothing, stack(Of Int32))))
        assertion.is_false(a.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(a.Equals(CObj("not-a-stack")))

        Dim hs As New System.Collections.Generic.HashSet(Of stack(Of Int32))()
        assertion.is_true(hs.Add(a))
        assertion.is_true(hs.Contains(b))
        assertion.is_false(hs.Contains(c))
        Dim us As New unordered_set(Of stack(Of Int32))()
        assertion.is_true(us.insert(a).second)
        assertion.not_equal(us.find(b), us.end())
        assertion.equal(us.find(c), us.end())

        Dim ea As New stack(Of eq_only)()
        Dim eb As New stack(Of eq_only)()
        Dim ec As New stack(Of eq_only)()
        ea.emplace(New eq_only(7))
        eb.emplace(New eq_only(7))
        ec.emplace(New eq_only(8))
        assertion.is_true(ea.Equals(eb))
        assertion.is_true(equal(ea, eb))
        assertion.equal(ea.GetHashCode(), eb.GetHashCode())
        assertion.is_false(ea.Equals(ec))
        assertion.is_false(equal(ea, ec))
    End Sub

    Private Sub New()
    End Sub
End Class
