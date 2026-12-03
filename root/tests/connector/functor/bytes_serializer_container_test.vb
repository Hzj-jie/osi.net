
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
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

    Private NotInheritable Class failable_item
        Public ReadOnly value As Int32
        Public ReadOnly fail_write As Boolean

        Shared Sub New()
            bytes_serializer.fixed.register(
                Function(ByVal i As failable_item, ByVal o As MemoryStream) As Boolean
                    If i Is Nothing OrElse i.fail_write Then
                        Return False
                    End If
                    Return bytes_serializer.append_to(i.value, o)
                End Function,
                Function(ByVal i As MemoryStream, ByRef o As failable_item) As Boolean
                    Dim v As Int32 = 0
                    If Not bytes_serializer.consume_from(i, v) Then
                        Return False
                    End If
                    o = New failable_item(v, False)
                    Return True
                End Function)
        End Sub

        Public Sub New(ByVal value As Int32, ByVal fail_write As Boolean)
            Me.value = value
            Me.fail_write = fail_write
        End Sub
    End Class

    <test>
    Private Shared Sub from_container_fails_and_preserves_output_on_serializer_failure()
        Dim ok_in As vector(Of failable_item) = vector.emplace_of(New failable_item(11, False),
                                                                  New failable_item(22, False))
        Dim encoded As vector(Of Byte()) = Nothing
        assertion.is_true(bytes_serializer.from_container(Of failable_item)().of(ok_in).to(encoded))
        assertion.equal(encoded.size(), CUInt(2))
        Dim decoded As vector(Of failable_item) = Nothing
        assertion.is_true(bytes_serializer.to_container(Of failable_item)().from(encoded).to(decoded))
        assertion.equal(decoded.size(), CUInt(2))
        assertion.equal(decoded(0).value, 11)
        assertion.equal(decoded(1).value, 22)

        Dim keep As vector(Of Byte()) = vector.emplace_of(Of Byte())(New Byte() {9, 8})
        Dim out_v As vector(Of Byte()) = keep

        Dim fail_after_ok As vector(Of failable_item) = vector.emplace_of(New failable_item(1, False),
                                                                          New failable_item(2, True))
        assertion.is_false(bytes_serializer.from_container(Of failable_item)().of(fail_after_ok).to(out_v))
        assertion.reference_equal(out_v, keep)
        assertion.equal(out_v.size(), CUInt(1))
        assertion.array_equal(out_v(0), New Byte() {9, 8})

        Dim fail_first As vector(Of failable_item) = vector.emplace_of(New failable_item(3, True))
        assertion.is_false(bytes_serializer.from_container(Of failable_item)().of(fail_first).to(out_v))
        assertion.reference_equal(out_v, keep)
        assertion.equal(out_v.size(), CUInt(1))
        assertion.array_equal(out_v(0), New Byte() {9, 8})

        assertion.is_false(bytes_serializer.from_container(Of failable_item)().
                               of(DirectCast(Nothing, vector(Of failable_item))).to(out_v))
        assertion.reference_equal(out_v, keep)
        assertion.equal(out_v.size(), CUInt(1))
        assertion.array_equal(out_v(0), New Byte() {9, 8})
    End Sub

    Private Sub New()
    End Sub
End Class
