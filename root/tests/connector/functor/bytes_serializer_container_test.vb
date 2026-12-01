
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class bytes_serializer_container_test
    <test>
    Private Shared Sub from_vector()
        Dim v As vector(Of String) = vector.emplace_of("abc", "bcd", "def")
        Dim r As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer.from_container(Of String)().of(v).to(r))
        assertion.equal(v.size(), r.size())
        Dim v2 As vector(Of String) = Nothing
        For i As Int32 = 0 To 1
            assertion.is_true(bytes_serializer.to_container(Of String)().from(r).to(v2))
            assertion.equal(v.size(), v2.size())
            assertion.equal(v, v2)
        Next
    End Sub

    <test>
    Private Shared Sub from_vector_vector()
        Dim v As vector(Of vector(Of String)) = vector.emplace_of(vector.emplace_of("abc", "bcd"), vector.emplace_of("cde", "def", "efg"))
        Dim r As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer.from_container(Of vector(Of String))().of(v).to(r))
        assertion.equal(v.size(), r.size())
        Dim v2 As vector(Of vector(Of String)) = Nothing
        For i As Int32 = 0 To 1
            assertion.is_true(bytes_serializer.to_container(Of vector(Of String))().from(r).to(v2))
            assertion.equal(v.size(), v2.size())
            assertion.equal(v, v2)
        Next
    End Sub

    <test>
    Private Shared Sub from_map()
        Dim m As map(Of String, Int32) = map.emplace_of(pair.emplace_of("abc", 1), pair.emplace_of("bcd", 2), pair.emplace_of("cde", 3))
        Dim r As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer.from_container(Of first_const_pair(Of String, Int32))().of(m).to(r))
        assertion.equal(m.size(), r.size())
        Dim m2 As map(Of String, Int32) = Nothing
        For i As Int32 = 0 To 1
            assertion.is_true(bytes_serializer.to_container(Of first_const_pair(Of String, Int32))().from(r).to(m2))
            assertion.equal(m.size(), m2.size())
            assertion.equal(m, m2)
        Next
    End Sub

    <test>
    Private Shared Sub from_map_map()
        Dim m As map(Of String, map(Of String, Int32)) = map.emplace_of(pair.emplace_of("a", map.emplace_of(pair.emplace_of("ab", 1), pair.emplace_of("bc", 2))),
                           pair.emplace_of("b", map.emplace_of(pair.emplace_of("cd", 3), pair.emplace_of("de", 4))),
                           pair.emplace_of("c", map.emplace_of(pair.emplace_of("ef", 5), pair.emplace_of("fg", 5))))
        Dim r As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer.
                        from_container(Of first_const_pair(Of String, map(Of String, Int32)))().of(m).to(r))
        assertion.equal(m.size(), r.size())
        Dim m2 As map(Of String, map(Of String, Int32)) = Nothing
        For i As Int32 = 0 To 1
            assertion.is_true(bytes_serializer.
                        to_container(Of first_const_pair(Of String, map(Of String, Int32)))().from(r).to(m2))
            assertion.equal(m.size(), m2.size())
            assertion.equal(m, m2)
        Next
    End Sub

    <test>
    Private Shared Sub from_map_vector()
        Dim m As map(Of String, vector(Of Int32)) = map.emplace_of(
                pair.emplace_of("abc", vector.of(1, 2, 3)),
                pair.emplace_of("bcd", vector.of(2, 3, 4, 5)),
                pair.emplace_of("cde", vector.of(3, 3)))
        Dim r As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer.from_container(Of first_const_pair(Of String,
                          vector(Of Int32)))().of(m).to(r))
        assertion.equal(m.size(), r.size())
        Dim m2 As map(Of String, vector(Of Int32)) = Nothing
        For i As Int32 = 0 To 1
            assertion.is_true(bytes_serializer.
                            to_container(Of first_const_pair(Of String, vector(Of Int32)))().from(r).to(m2))
            assertion.equal(m.size(), m2.size())
            assertion.equal(m, m2)
        Next
    End Sub

    <test>
    Private Shared Sub to_container_fails_and_preserves_output_on_corrupt_or_duplicate_elements()
        Dim bad As vector(Of Byte()) = vector.emplace_of(bytes_serializer.to_bytes(1), New Byte() {1, 2})
        Dim keep_v As vector(Of Int32) = vector.of(99)
        Dim v As vector(Of Int32) = keep_v
        assertion.is_false(bytes_serializer.to_container(Of Int32)().from(bad).to(v))
        assertion.reference_equal(v, keep_v)
        assertion.equal(v, vector.of(99))

        Dim dups As vector(Of Byte()) = vector.emplace_of(bytes_serializer.to_bytes(5), bytes_serializer.to_bytes(5))
        Dim keep_s As [set](Of Int32) = [set].of(77)
        Dim s As [set](Of Int32) = keep_s
        assertion.is_false(bytes_serializer.to_container(Of Int32)().from(dups).to(s))
        assertion.reference_equal(s, keep_s)
        assertion.equal(s, [set].of(77))
    End Sub

    Private Sub New()
    End Sub
End Class
