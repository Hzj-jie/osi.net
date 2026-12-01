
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
