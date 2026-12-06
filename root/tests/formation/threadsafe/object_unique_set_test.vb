
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt

Public Class object_unique_set_test
    Inherits multithreading_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New object_unique_set_case(), 10000), Environment.ProcessorCount())
    End Sub

    Private Class object_unique_set_case
        Inherits [case]

        Private ReadOnly m As object_unique_set(Of Object)
        Private o() As Object

        Public Sub New()
            m = New object_unique_set(Of Object)()
        End Sub

        Public Overrides Function prepare() As Boolean
            If MyBase.prepare() Then
                m.clear()
                ReDim o(rnd_uint(1000, 3000))
                For i As Int32 = 0 To array_size(o) - 1
                    o(i) = New Object()
                Next
                Return True
            Else
                Return False
            End If
        End Function

        Public Overrides Function run() As Boolean
            Dim x As Int32 = rnd_int(0, 3)
            If x = 0 Then
                m.insert(o(rnd_uint(0, array_size(o))))
            ElseIf x = 1 Then
                m.erase(o(rnd_uint(0, array_size(o))))
            Else
                Dim i As Object = Nothing
                If m.get(rnd_uint(0, m.size()), i) Then
                    Dim j As Int32 = 0
                    For j = 0 To array_size(o) - 1
                        If object_compare(i, o(j)) = 0 Then
                            Exit For
                        End If
                    Next
                    assertion.less(CUInt(j), array_size(o))
                End If
            End If
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            m.clear()
            o = Nothing
            Return MyBase.finish()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class object_unique_ref_set_test
    <attributes.test>
    Private Shared Sub rejects_nothing_and_tracks_unique_references()
        Dim s As New object_unique_ref_set(Of Object)()
        assertion.is_false(s.insert(Nothing))
        assertion.equal(s.size(), uint32_0)
        assertion.is_false(s.erase(Nothing))
        assertion.equal(s.size(), uint32_0)

        Dim a As New Object()
        Dim b As New Object()
        assertion.is_true(s.insert(a))
        assertion.equal(s.size(), uint32_1)
        assertion.reference_equal(+s(uint32_0), a)
        assertion.is_false(s.insert(a))
        assertion.equal(s.size(), uint32_1)
        assertion.is_true(s.insert(b))
        assertion.equal(s.size(), uint32_2)
        assertion.reference_equal(+s(uint32_0), a)
        assertion.reference_equal(+s(uint32_1), b)

        assertion.is_true(s.erase(a))
        assertion.equal(s.size(), uint32_1)
        assertion.is_false(s.erase(a))
        assertion.equal(s.size(), uint32_1)
        assertion.is_true(s.erase(b))
        assertion.equal(s.size(), uint32_0)
    End Sub

    <attributes.test>
    Private Shared Sub at_property_is_read_only()
        assertion.is_false(GetType(object_unique_set(Of Object)).GetProperty("at").CanWrite)
        Dim s As New object_unique_set(Of Object)()
        Dim a As New Object()
        Dim b As New Object()
        assertion.is_true(s.insert(a))
        assertion.is_true(s.insert(b))
        assertion.reference_equal(s(uint32_0), a)
        assertion.reference_equal(s(uint32_1), b)
    End Sub

    Private Sub New()
    End Sub
End Class
