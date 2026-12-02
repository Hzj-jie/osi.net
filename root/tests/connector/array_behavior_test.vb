
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class array_behavior_test
    Inherits [case]

    Private Shared Function array_clone_case1() As Boolean
        Dim a() As Int32 = Nothing
        ReDim a(4)
        For i As Int32 = 0 To 4
            a(i) = i
        Next
        Dim b() As Int32 = Nothing
        copy(b, a)
        For i As Int32 = 0 To 4
            assertion.equal(b(i), i)
            b(i) = i + 1
        Next
        For i As Int32 = 0 To 4
            assertion.equal(a(i), i)
            assertion.equal(b(i), i + 1)
        Next

        b = DirectCast(a.Clone(), Int32())
        For i As Int32 = 0 To 4
            assertion.equal(b(i), i)
            b(i) = i + 1
        Next
        For i As Int32 = 0 To 4
            assertion.equal(a(i), i)
            assertion.equal(b(i), i + 1)
        Next
        Return True
    End Function

    Private Shared Function array_clone_case2() As Boolean
        Dim base() As Object = Nothing
        ReDim base(4)
        For i As Int32 = 0 To 4
            base(i) = New Object()
        Next
        Dim a() As Object = Nothing
        ReDim a(4)
        For i As Int32 = 0 To 4
            a(i) = base(i)
        Next
        Dim b() As Object = Nothing
        copy(b, a)
        For i As Int32 = 0 To 4
            assertion.reference_equal(a(i), base(i))
            assertion.reference_equal(a(i), b(i))
            b(i) = New Object()
            assertion.reference_equal(a(i), base(i))
            assertion.not_reference_equal(a(i), b(i))
            assertion.not_reference_equal(b(i), base(i))
        Next

        b = DirectCast(a.Clone(), Object())
        For i As Int32 = 0 To 4
            assertion.reference_equal(a(i), base(i))
            assertion.reference_equal(a(i), b(i))
            b(i) = New Object()
            assertion.reference_equal(a(i), base(i))
            assertion.not_reference_equal(a(i), b(i))
            assertion.not_reference_equal(b(i), base(i))
        Next
        Return True
    End Function

    Private Shared Function array_to_string_large_limit_case() As Boolean
        Dim a() As Int32 = {1, 2, 3}
        assertion.equal(a.to_string(max_uint32), "1, 2, 3")
        assertion.equal(a.to_string(CUInt(max_int32) + uint32_1), "1, 2, 3")
        assertion.equal(a.to_string(CUInt(2)), "1, 2 ...")
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return array_clone_case1() AndAlso
               array_clone_case2() AndAlso
               array_to_string_large_limit_case()
    End Function
End Class
