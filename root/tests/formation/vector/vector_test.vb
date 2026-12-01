
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class vector_push_back_bounds_test
    <test>
    Private Shared Sub out_of_range_and_overflow_bounds()
        Dim v As New vector(Of Int32)()
        Dim src() As Int32 = {1, 2, 3}
        assertion.is_false(v.push_back(src, 4))
        assertion.is_false(v.emplace_back(src, 4))
        assertion.is_false(v.push_back(src, 1, max_uint32 - uint32_1))
        assertion.is_false(v.emplace_back(src, 2, max_uint32 - uint32_1))
        assertion.is_true(v.empty())

        assertion.is_true(v.push_back(src, 3))
        assertion.is_true(v.push_back(DirectCast(Nothing, Int32())))
        assertion.is_true(v.empty())

        assertion.is_true(v.push_back(src, 1, 2))
        assertion.equal(v.size(), uint32_2)
        assertion.equal(v(0), 2)
        assertion.equal(v(1), 3)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class vector_str_test
    <test>
    Private Shared Sub handles_nothing_elements()
        Dim single_null As vector(Of String) = vector.emplace_of(DirectCast(Nothing, String))
        assertion.equal(single_null.str(), "")
        assertion.equal(single_null.str(","), "")

        Dim leading_null As vector(Of String) = vector.emplace_of(DirectCast(Nothing, String), "a")
        assertion.equal(leading_null.str(), " a")
        assertion.equal(leading_null.str(","), ",a")

        Dim middle_null As vector(Of String) = vector.emplace_of("a", DirectCast(Nothing, String), "b")
        assertion.equal(middle_null.str(), "a  b")
        assertion.equal(middle_null.str(","), "a,,b")

        Dim trailing_null As vector(Of String) = vector.emplace_of("a", DirectCast(Nothing, String))
        assertion.equal(trailing_null.str(), "a ")
        assertion.equal(trailing_null.str(","), "a,")

        Dim two_nulls As vector(Of String) = vector.emplace_of(DirectCast(Nothing, String), DirectCast(Nothing, String))
        assertion.equal(two_nulls.str(), " ")
        assertion.equal(two_nulls.str(","), ",")

        Dim normal As vector(Of String) = vector.emplace_of("a", "b")
        assertion.equal(normal.str(), "a b")
        assertion.equal(normal.str(","), "a,b")
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class static_iterator_compare_test
    Private Shared Sub verify_iterator(Of IT As IComparable)(ByVal b As IT, ByVal e As IT)
        assertion.equal(e.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(e.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.equal(e.CompareTo(DirectCast(e, Object)), 0)
        assertion.equal(b.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(b.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.equal(b.CompareTo(DirectCast(b, Object)), 0)
        assertion.not_equal(b.CompareTo(DirectCast(e, Object)), 0)
    End Sub

    <test>
    Private Shared Sub compare_to_object_rejects_null_and_wrong_type()
        Dim v As vector(Of Int32) = vector.emplace_of(1)
        verify_iterator(v.begin(), v.end())

        Dim l As New list(Of Int32)()
        l.emplace_back(1)
        verify_iterator(l.begin(), l.end())

        Dim m As New map(Of Int32, Int32)()
        m.emplace(1, 10)
        verify_iterator(m.begin(), m.end())

        Dim h As New hasharray(Of Int32)()
        h.emplace(1)
        verify_iterator(h.begin(), h.end())

        Dim mh As New mapheap(Of Int32, Int32)()
        mh.emplace(1, 10)
        verify_iterator(mh.begin(), mh.end())

        Dim tr As New stringtrie(Of Int32)()
        tr.emplace("a", 1)
        verify_iterator(tr.begin(), tr.end())
    End Sub

    Private Sub New()
    End Sub
End Class

Partial Public NotInheritable Class vector_test
    Inherits repeat_case_wrapper
    Private ReadOnly size_base As Int32 = 0

    Public Sub New(ByVal validation As Boolean, ByVal size_base As Int32)
        MyBase.New(New vector_case(validation))
        Me.size_base = size_base
    End Sub

    Public Sub New()
        Me.New(True, 1024)
    End Sub

    Protected Overrides Function test_size() As UInt64
        Return CULng(If(isreleasebuild(), 4, 1) * size_base)
    End Function

    Partial Private Class vector_case
        Inherits random_run_case

        Private ReadOnly v As vector(Of String) = Nothing
        Private ReadOnly validation As Boolean = True

        Public Sub New(ByVal validation As Boolean)
            MyBase.New()
            Me.v = New vector(Of String)()
            Me.validation = validation

            insert_call(0.12, AddressOf size)
            insert_call(0.04, AddressOf clear)
            insert_call(0.1, AddressOf data)
            insert_call(0.1, AddressOf push_back)
            insert_call(0.05, AddressOf insert)
            insert_call(0.05, AddressOf pop_back)
            insert_call(0.02, AddressOf find)
            insert_call(0.07, AddressOf fill)
            insert_call(0.07, AddressOf empty)
            insert_call(0.06, AddressOf front)
            insert_call(0.1, AddressOf back)
            insert_call(0.1, AddressOf [erase])
            insert_call(0.1, AddressOf shrink_to_fit)
            insert_call(0.02, AddressOf clone)
        End Sub

        Public Overrides Function finish() As Boolean
            v.clear()
            Return MyBase.finish()
        End Function
    End Class
End Class
