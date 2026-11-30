
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class stream_sort_test
    <test>
    Private Shared Sub ascending()
        assertion.array_equal(streams.of(2, 31, 3, 12, 3, 5, 2).
                                      sort().
                                      to_array(),
                              {2, 2, 3, 3, 5, 12, 31})
    End Sub

    <test>
    Private Shared Sub descending()
        assertion.array_equal(streams.of(2, 31, 3, 12, 3, 5, 2).
                                      sort(Function(ByVal i As Int32, ByVal j As Int32) As Int32
                                               Return j - i
                                           End Function).
                                      to_array(),
                              {31, 12, 5, 3, 3, 2, 2})
    End Sub

    <test>
    Private Shared Sub sort_preserves_distinct_equal_elements()
        Dim by_first() As pair(Of Int32, String) =
            streams.of(pair.of(2, "b1"), pair.of(1, "a1"), pair.of(2, "b2"), pair.of(1, "a2")).
                    sort(Function(ByVal i As pair(Of Int32, String), ByVal j As pair(Of Int32, String)) As Int32
                             Return i.first.CompareTo(j.first)
                         End Function).
                    to_array()
        assertion.array_equal(by_first, {pair.of(1, "a1"), pair.of(1, "a2"), pair.of(2, "b1"), pair.of(2, "b2")})

        Dim fcp() As first_const_pair(Of Int32, String) =
            streams.of(first_const_pair.of(2, "b1"), first_const_pair.of(1, "a1"), first_const_pair.of(2, "b2")).
                    sort().
                    to_array()
        assertion.equal(fcp.Length(), 3)
        assertion.equal(fcp(0).second, "a1")
        assertion.equal(fcp(1).second, "b1")
        assertion.equal(fcp(2).second, "b2")
    End Sub

    Private Sub New()
    End Sub
End Class
