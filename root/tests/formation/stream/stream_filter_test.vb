
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class stream_filter_test
    <test>
    Private Shared Sub filter_out_even()
        assertion.array_equal(streams.range(0, 10).
                                      filter(Function(ByVal i As Int32) As Boolean
                                                 Return i Mod 2 = 0
                                             End Function).
                                      to_array(),
                              {0, 2, 4, 6, 8})
    End Sub

    <test>
    Private Shared Sub filter_only_one()
        assertion.array_equal(streams.of(0).
                                      filter(Function(ByVal i As Int32) As Boolean
                                                 Return True
                                             End Function).
                                      to_array(),
                              {0})
    End Sub

    <test>
    Private Shared Sub filter_then_foreach()
        Dim r As Int32 = 0
        streams.of(1, 2, 3, 4, 5, 6).
                filter(Function(ByVal i As Int32) As Boolean
                           Return (i Mod 2) = 0
                       End Function).
                foreach(Sub(ByVal i As Int32)
                            r += i
                        End Sub)
        assertion.equal(r, 12)
    End Sub

    <test>
    Private Shared Sub filter_then_foreach_str()
        Dim r As New vector(Of String)()
        streams.of("aa", "ab", "bc", "ad", "bc").
                filter(Function(ByVal i As String) As Boolean
                           Return i.StartsWith("a")
                       End Function).
                foreach(Sub(ByVal i As String)
                            r.emplace_back(i)
                        End Sub)
        assertion.equal(r, vector.of("aa", "ab", "ad"))
    End Sub

    <test>
    Private Shared Sub predicate_evaluated_once_per_element()
        Dim calls As Int32 = 0
        Dim seen As New unordered_set(Of Int32)()
        assertion.array_equal(streams.of(1, 2, 3, 4, 5, 6).
                                      filter(Function(ByVal i As Int32) As Boolean
                                                 calls += 1
                                                 Return seen.emplace(i).second() AndAlso (i Mod 2) = 0
                                             End Function).
                                      to_array(),
                              {2, 4, 6})
        assertion.equal(calls, 6)

        calls = 0
        Dim e As container_operator(Of Int32).enumerator =
            streams.enumerators.filter(streams.enumerators.from_array({1, 2, 3, 4}),
                                       Function(ByVal i As Int32) As Boolean
                                           calls += 1
                                           Return (i Mod 2) = 0
                                       End Function)
        assertion.is_false(e.end())
        assertion.is_false(e.end())
        assertion.equal(e.current(), 2)
        assertion.equal(e.current(), 2)
        assertion.equal(calls, 2)
        e.next()
        assertion.is_false(e.end())
        assertion.equal(e.current(), 4)
        assertion.equal(calls, 4)
        e.next()
        assertion.is_true(e.end())
        assertion.equal(calls, 4)
    End Sub

    <test>
    Private Shared Sub skip_and_next_before_end_or_current()
        Dim calls As Int32 = 0
        assertion.array_equal(streams.of(1, 2, 3, 4, 5, 6).
                                      filter(Function(ByVal i As Int32) As Boolean
                                                 calls += 1
                                                 Return (i Mod 2) = 0
                                             End Function).
                                      skip(1).
                                      to_array(),
                              {4, 6})
        assertion.equal(calls, 6)

        Dim e As container_operator(Of Int32).enumerator =
            streams.enumerators.filter(streams.enumerators.from_array({1, 2, 3, 4, 5, 6}),
                                       Function(ByVal i As Int32) As Boolean
                                           Return (i Mod 2) = 0
                                       End Function)
        e.next()
        assertion.is_false(e.end())
        assertion.equal(e.current(), 4)
        e.next()
        assertion.is_false(e.end())
        assertion.equal(e.current(), 6)
        e.next()
        assertion.is_true(e.end())
    End Sub

    <test>
    Private Shared Sub filter_limit_does_not_evaluate_predicate_past_limit()
        Dim calls As Int32 = 0
        assertion.array_equal(streams.range(1, 11).
                                      filter(Function(ByVal i As Int32) As Boolean
                                                 calls += 1
                                                 Return (i Mod 2) = 0
                                             End Function).
                                      limit(0).
                                      to_array(),
                              New Int32() {})
        assertion.equal(calls, 0)

        calls = 0
        assertion.array_equal(streams.range(1, 11).
                                      filter(Function(ByVal i As Int32) As Boolean
                                                 calls += 1
                                                 Return (i Mod 2) = 0
                                             End Function).
                                      limit(2).
                                      to_array(),
                              {2, 4})
        assertion.equal(calls, 4)
    End Sub

    <test>
    Private Shared Sub intersect_handles_duplicates_disjoint_and_empty()
        assertion.array_equal(streams.of(1, 2, 3, 2, 4).
                                      intersect(streams.of(2, 2, 4, 4, 5, 5)).
                                      to_array(),
                              {2, 2, 4})
        assertion.array_equal(streams.of(1, 1, 2).
                                      intersect(streams.of(3, 3, 4)).
                                      to_array(),
                              New Int32() {})
        assertion.array_equal(streams.of(1, 1, 2).
                                      intersect(streams.of(New Int32() {})).
                                      to_array(),
                              New Int32() {})
        assertion.array_equal(streams.of(New Int32() {}).
                                      intersect(streams.of(2, 2, 3, 3)).
                                      to_array(),
                              New Int32() {})
    End Sub

    <test>
    Private Shared Sub except_handles_duplicates_disjoint_and_empty()
        assertion.array_equal(streams.of(1, 2, 3, 2, 4).
                                      except(streams.of(2, 2, 4, 4, 5, 5)).
                                      to_array(),
                              {1, 3})
        assertion.array_equal(streams.of(1, 1, 2).
                                      except(streams.of(3, 3, 4)).
                                      to_array(),
                              {1, 1, 2})
        assertion.array_equal(streams.of(1, 1, 2).
                                      except(streams.of(New Int32() {})).
                                      to_array(),
                              {1, 1, 2})
        assertion.array_equal(streams.of(New Int32() {}).
                                      except(streams.of(2, 2, 3, 3)).
                                      to_array(),
                              New Int32() {})
    End Sub

    Private NotInheritable Class boxed_int
        Public ReadOnly value As Int32

        Public Sub New(ByVal value As Int32)
            Me.value = value
        End Sub
    End Class

    <test>
    Private Shared Sub mapper_and_filterer_evaluate_once_per_element()
        Dim map_calls As Int32 = 0
        Dim seen_p1 As New vector(Of boxed_int)()
        Dim out1() As boxed_int = streams.of(1, 2, 3, 4, 5, 6).
                                          map(Function(ByVal i As Int32) As boxed_int
                                                  map_calls += 1
                                                  Return New boxed_int(i)
                                              End Function).
                                          filter(Function(ByVal b As boxed_int) As Boolean
                                                     If (b.value Mod 2) = 0 Then
                                                         seen_p1.emplace_back(b)
                                                         Return True
                                                     End If
                                                     Return False
                                                 End Function).
                                          to_array()
        assertion.equal(map_calls, 6)
        assertion.equal(array_size_i(out1), 3)
        For i As Int32 = 0 To 2
            assertion.reference_equal(out1(i), seen_p1(CUInt(i)))
            assertion.equal(out1(i).value, (i + 1) * 2)
        Next

        map_calls = 0
        Dim seen_f1 As New vector(Of boxed_int)()
        Dim seen_f2 As New vector(Of boxed_int)()
        Dim out2() As boxed_int = streams.of(1, 2, 3, 4, 5, 6, 8).
                                          map(Function(ByVal i As Int32) As boxed_int
                                                  map_calls += 1
                                                  Return New boxed_int(i)
                                              End Function).
                                          filter(Function(ByVal b As boxed_int) As Boolean
                                                     If (b.value Mod 2) = 0 Then
                                                         seen_f1.emplace_back(b)
                                                         Return True
                                                     End If
                                                     Return False
                                                 End Function).
                                          filter(Function(ByVal b As boxed_int) As Boolean
                                                     If b.value >= 4 Then
                                                         seen_f2.emplace_back(b)
                                                         Return True
                                                     End If
                                                     Return False
                                                 End Function).
                                          to_array()
        assertion.equal(map_calls, 7)
        assertion.equal(array_size_i(out2), 3)
        For i As Int32 = 0 To 2
            assertion.reference_equal(out2(i), seen_f2(CUInt(i)))
            assertion.reference_equal(out2(i), seen_f1(CUInt(i + 1)))
        Next

        map_calls = 0
        Dim me1 As container_operator(Of boxed_int).enumerator =
            streams.enumerators.map(streams.enumerators.from_array({10, 20}),
                                    Function(ByVal i As Int32) As boxed_int
                                        map_calls += 1
                                        Return New boxed_int(i)
                                    End Function)
        Dim m1a As boxed_int = me1.current()
        Dim m1b As boxed_int = me1.current()
        assertion.equal(map_calls, 1)
        assertion.reference_equal(m1a, m1b)
        assertion.equal(m1a.value, 10)
        me1.next()
        Dim m2a As boxed_int = me1.current()
        Dim m2b As boxed_int = me1.current()
        assertion.equal(map_calls, 2)
        assertion.reference_equal(m2a, m2b)
        assertion.equal(m2a.value, 20)

        map_calls = 0
        Dim fe As container_operator(Of boxed_int).enumerator =
            streams.enumerators.filter(
                streams.enumerators.map(streams.enumerators.from_array({1, 2, 3, 4}),
                                        Function(ByVal i As Int32) As boxed_int
                                            map_calls += 1
                                            Return New boxed_int(i)
                                        End Function),
                Function(ByVal b As boxed_int) As Boolean
                    Return (b.value Mod 2) = 0
                End Function)
        assertion.is_false(fe.end())
        Dim f1a As boxed_int = fe.current()
        Dim f1b As boxed_int = fe.current()
        assertion.equal(map_calls, 2)
        assertion.reference_equal(f1a, f1b)
        assertion.equal(f1a.value, 2)
        fe.next()
        Dim f2a As boxed_int = fe.current()
        Dim f2b As boxed_int = fe.current()
        assertion.equal(map_calls, 4)
        assertion.reference_equal(f2a, f2b)
        assertion.equal(f2a.value, 4)
        fe.next()
        assertion.is_true(fe.end())
        assertion.equal(map_calls, 4)
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class stream_concat_test
    <test>
    Private Shared Sub next_before_end_or_current_skips_empty_leading_enumerator()
        Dim e As container_operator(Of Int32).enumerator =
            streams.enumerators.concat(streams.enumerators.limit_count(streams.enumerators.from_array({1, 2}),
                                                                       CUInt(0)),
                                       streams.enumerators.from_array({10, 20, 30}))
        e.next()
        assertion.is_false(e.end())
        assertion.equal(e.current(), 20)
        e.next()
        assertion.is_false(e.end())
        assertion.equal(e.current(), 30)
        e.next()
        assertion.is_true(e.end())

        Dim e2 As container_operator(Of Int32).enumerator =
            streams.enumerators.concat(streams.enumerators.from_array(Of Int32)({}),
                                       streams.enumerators.limit_count(streams.enumerators.from_array({1}),
                                                                       CUInt(0)),
                                       streams.enumerators.from_array({100, 200}))
        assertion.equal(e2.current(), 100)
        e2.next()
        assertion.equal(e2.current(), 200)
        e2.next()
        assertion.is_true(e2.end())

        assertion.array_equal(streams.of(1, 2).
                                      limit(0).
                                      concat(streams.of(3).limit(0)).
                                      concat(streams.of(100, 200, 300)).
                                      skip(1).
                                      to_array(),
                              {200, 300})
    End Sub

    Private Sub New()
    End Sub
End Class
