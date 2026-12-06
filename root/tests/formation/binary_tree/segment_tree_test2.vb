
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt

<attributes.test>
Public NotInheritable Class segment_tree_bounds_and_move_test
    <attributes.test>
    Private Shared Sub disjoint_find_returns_nothing_and_move_preserves_bounds()
        Dim t As New segment_tree(Of Int64)(10, 20)
        assertion.is_true(t.emplace(10, 20, 42))
        assertion.is_null(t.find(0, 5))
        assertion.is_null(t.find(25, 30))

        Dim moved As segment_tree(Of Int64) = segment_tree(Of Int64).move(t)
        assertion.is_null(moved.find(0, 5))
        assertion.is_null(moved.find(25, 30))
        Dim hit As vector(Of pair(Of segment_tree(Of Int64).iterator, pair(Of Int64, Int64))) = moved.find(5, 15)
        assertion.is_not_null(hit)
        assertion.is_false(hit.empty())
        assertion.equal((+hit(0).first).value(), 42)
        assertion.equal(hit(0).second.first, 10)

        Dim acc As New accumulate_segment_tree(Of Int64)(10, 20)
        assertion.is_true(acc.emplace(10, 20, 7))
        Dim acc_moved As accumulate_segment_tree(Of Int64) = accumulate_segment_tree(Of Int64).move(acc)
        Dim v As Int64 = 0
        assertion.is_false(acc_moved.accumulate(5, v))
        assertion.is_true(acc_moved.accumulate(15, v))
        assertion.equal(v, 7)
    End Sub

    <attributes.test>
    Private Shared Sub rejected_emplace_or_insert_keeps_empty_tree_empty()
        Dim bad_ranges() As pair(Of Int64, Int64) = {
            pair.emplace_of(15L, 12L),
            pair.emplace_of(5L, 15L),
            pair.emplace_of(15L, 25L),
            pair.emplace_of(0L, 5L),
            pair.emplace_of(25L, 30L)
        }
        For Each r As pair(Of Int64, Int64) In bad_ranges
            Dim t1 As New segment_tree(Of Int64)(10, 20)
            assertion.is_false(t1.emplace(r.first, r.second, 1))
            assertion.is_true(t1.empty())
            assertion.is_true(t1.find(15).is_end())
            assertion.is_null(t1.find(10, 20))

            Dim t2 As New segment_tree(Of Int64)(10, 20)
            assertion.is_false(t2.insert(r.first, r.second, 1))
            assertion.is_true(t2.empty())
            assertion.is_true(t2.find(15).is_end())
            assertion.is_null(t2.find(10, 20))

            Dim v As Int64 = 99
            Dim a1 As New accumulate_segment_tree(Of Int64)(10, 20)
            assertion.is_false(a1.emplace(r.first, r.second, 1))
            assertion.is_true(a1.empty())
            assertion.is_false(a1.accumulate(15, v))
            assertion.equal(v, 99L)

            Dim a2 As New accumulate_segment_tree(Of Int64)(10, 20)
            assertion.is_false(a2.insert(r.first, r.second, 1))
            assertion.is_true(a2.empty())
            assertion.is_false(a2.accumulate(15, v))
            assertion.equal(v, 99L)
        Next
    End Sub

    <attributes.test>
    Private Shared Sub accumulate_resets_output_and_preserves_it_on_miss()
        Dim acc As New accumulate_segment_tree(Of Int64)(0, 20)
        assertion.is_true(acc.emplace(0, 10, 5))
        assertion.is_true(acc.emplace(5, 15, 7))

        Dim v As Int64 = 100
        assertion.is_true(acc.accumulate(7, v))
        assertion.equal(v, 12)

        assertion.is_true(acc.accumulate(2, v))
        assertion.equal(v, 5)

        assertion.is_false(acc.accumulate(18, v))
        assertion.equal(v, 5)

        assertion.is_false(acc.accumulate(25, v))
        assertion.equal(v, 5)
    End Sub

    Private NotInheritable Class non_null_sum
        Implements IComparable(Of non_null_sum)

        Public ReadOnly v As Int64

        Shared Sub New()
            binary_operator.register_add(Function(ByVal x As non_null_sum,
                                                  ByVal y As non_null_sum) As non_null_sum
                                             assertion.is_not_null(x)
                                             assertion.is_not_null(y)
                                             Return New non_null_sum(x.v + y.v)
                                         End Function)
        End Sub

        Public Sub New(ByVal v As Int64)
            Me.v = v
        End Sub

        Public Function CompareTo(ByVal other As non_null_sum) As Int32 Implements IComparable(Of non_null_sum).CompareTo
            Dim c As Int32 = object_compare(Me, other)
            If c <> object_compare_undetermined Then
                Return c
            End If
            Return v.CompareTo(other.v)
        End Function
    End Class

    <attributes.test>
    Private Shared Sub accumulate_reference_type_never_passes_nothing_to_add()
        Dim sentinel As New non_null_sum(99)
        Dim acc As New accumulate_segment_tree(Of non_null_sum)(0, 20)
        assertion.is_true(acc.emplace(0, 10, New non_null_sum(5)))

        Dim out As non_null_sum = sentinel
        assertion.is_true(acc.accumulate(2, out))
        assertion.equal(out.v, 5L)

        assertion.is_false(acc.accumulate(18, out))
        assertion.equal(out.v, 5L)

        out = sentinel
        assertion.is_false(acc.accumulate(18, out))
        assertion.reference_equal(out, sentinel)

        assertion.is_true(acc.emplace(0, 10, New non_null_sum(3)))
        assertion.is_true(acc.emplace(5, 15, New non_null_sum(7)))
        assertion.is_true(acc.accumulate(7, out))
        assertion.equal(out.v, 15L)

        assertion.is_true(acc.emplace(0, 20, New non_null_sum(10)))
        assertion.is_true(acc.accumulate(7, out))
        assertion.equal(out.v, 25L)
        assertion.is_true(acc.accumulate(2, out))
        assertion.equal(out.v, 18L)
        assertion.is_true(acc.accumulate(18, out))
        assertion.equal(out.v, 10L)

        out = sentinel
        assertion.is_false(acc.accumulate(25, out))
        assertion.reference_equal(out, sentinel)
    End Sub

    <attributes.test>
    Private Shared Sub segment_equality_hash_code_and_compare_to_object()
        Dim t1 As New segment_tree(Of Int32)(0, 10)
        assertion.is_true(t1.emplace(0, 5, 0))
        Dim it_zero As segment_tree(Of Int32).iterator = t1.find(2)
        Dim it_empty As segment_tree(Of Int32).iterator = t1.find(8)
        assertion.is_false(it_zero.is_end())
        assertion.is_false(it_empty.is_end())
        Dim seg_zero As segment_tree(Of Int32).segment = +it_zero
        Dim seg_empty As segment_tree(Of Int32).segment = +it_empty
        assertion.is_true(seg_zero.has_value())
        assertion.equal(seg_zero.value(), 0)
        assertion.is_false(seg_empty.has_value())

        Dim seg_zero2 As segment_tree(Of Int32).segment =
            DirectCast(seg_zero.Clone(), segment_tree(Of Int32).segment)
        Dim seg_empty2 As segment_tree(Of Int32).segment =
            DirectCast(seg_empty.Clone(), segment_tree(Of Int32).segment)

        Dim t2 As New segment_tree(Of Int32)(0, 10)
        assertion.is_true(t2.emplace(0, 5, 42))
        Dim seg_42 As segment_tree(Of Int32).segment = +t2.find(2)
        Dim seg_42_clone As segment_tree(Of Int32).segment =
            DirectCast(seg_42.Clone(), segment_tree(Of Int32).segment)

        assertion.is_true(seg_zero.Equals(seg_zero))
        assertion.is_true(seg_zero.Equals(seg_zero2))
        assertion.is_true(DirectCast(seg_zero, IEquatable(Of segment_tree(Of Int32).segment)).Equals(seg_zero2))
        assertion.is_true(seg_zero.Equals(CObj(seg_zero2)))
        assertion.equal(seg_zero.CompareTo(CObj(seg_zero2)), 0)
        assertion.equal(seg_zero.GetHashCode(), seg_zero2.GetHashCode())

        assertion.is_true(seg_empty.Equals(seg_empty2))
        assertion.is_true(seg_empty.Equals(CObj(seg_empty2)))
        assertion.equal(seg_empty.CompareTo(CObj(seg_empty2)), 0)
        assertion.equal(seg_empty.GetHashCode(), 0)
        assertion.equal(seg_empty.GetHashCode(), seg_empty2.GetHashCode())

        assertion.is_false(seg_zero.Equals(seg_empty))
        assertion.is_false(seg_empty.Equals(seg_zero))
        assertion.is_false(seg_zero.Equals(CObj(seg_empty)))
        assertion.not_equal(seg_zero.GetHashCode(), seg_empty.GetHashCode())
        assertion.equal(seg_zero.CompareTo(CObj(seg_empty)), 1)
        assertion.equal(seg_empty.CompareTo(CObj(seg_zero)), -1)

        assertion.is_true(seg_42.Equals(seg_42_clone))
        assertion.equal(seg_42.GetHashCode(), seg_42_clone.GetHashCode())
        assertion.is_false(seg_zero.Equals(seg_42))
        assertion.is_false(seg_zero.Equals(CObj(seg_42)))

        Dim bad_objs() As Object = {Nothing, 0, 42, "wrong", New Object()}
        For Each bad As Object In bad_objs
            assertion.is_false(seg_zero.Equals(bad))
            assertion.is_false(seg_empty.Equals(bad))
            assertion.equal(seg_zero.CompareTo(bad), 1)
            assertion.equal(seg_empty.CompareTo(bad), 1)
        Next
        assertion.is_false(seg_zero.Equals(DirectCast(Nothing, segment_tree(Of Int32).segment)))

        Dim hs As New System.Collections.Generic.HashSet(Of segment_tree(Of Int32).segment)()
        assertion.is_true(hs.Add(seg_empty))
        assertion.is_false(hs.Add(seg_empty2))
        assertion.is_true(hs.Add(seg_zero))
        assertion.is_false(hs.Add(seg_zero2))
        assertion.is_true(hs.Add(seg_42))
        assertion.is_false(hs.Add(seg_42_clone))
        assertion.equal(hs.Count, 3)
    End Sub

    <attributes.test>
    Private Shared Sub emplace_prunes_dead_subtrees_and_preserves_accumulate()
        Dim t As New segment_tree(Of Int64)(0, 15)
        assertion.is_true(t.emplace(0, 0, 1))
        assertion.is_true(t.emplace(1, 1, 2))
        assertion.is_true(t.emplace(2, 3, 3))
        assertion.is_true(t.emplace(4, 7, 4))
        assertion.is_true(t.emplace(8, 11, 5))
        assertion.is_true(t.emplace(12, 15, 6))
        assertion.more(t.size(), uint32_1)

        assertion.is_true(t.emplace(0, 15, 99))
        Dim canon As New segment_tree(Of Int64)(0, 15)
        assertion.is_true(canon.emplace(0, 15, 99))
        assertion.equal(t.size(), uint32_1)
        assertion.is_true(t.Equals(canon))
        assertion.equal(t.CompareTo(canon), 0)
        assertion.equal(t.GetHashCode(), canon.GetHashCode())

        assertion.is_true(t.emplace(4, 7, 11))
        assertion.is_true(canon.emplace(4, 7, 11))
        assertion.equal(t.size(), canon.size())
        assertion.is_true(t.Equals(canon))
        For p As Int64 = 0 To 15
            Dim exp As Int64 = If(p >= 4 AndAlso p <= 7, 11L, 99L)
            assertion.equal((+t.find(p)).value(), exp)
        Next
        Dim segs As vector(Of pair(Of segment_tree(Of Int64).iterator, pair(Of Int64, Int64))) = t.find(0, 15)
        Dim csegs As vector(Of pair(Of segment_tree(Of Int64).iterator, pair(Of Int64, Int64))) = canon.find(0, 15)
        assertion.equal(segs.size(), csegs.size())
        For i As UInt32 = 0 To segs.size() - uint32_1
            assertion.equal(segs(i).second, csegs(i).second)
            assertion.equal((+segs(i).first).value(), (+csegs(i).first).value())
        Next

        Dim m As New segment_tree(Of Int64)(0, 7)
        assertion.is_true(m.emplace(0, 0, 7))
        assertion.is_true(m.emplace(1, 1, 8))
        assertion.is_true(m.emplace(2, 3, 7))
        assertion.is_true(m.emplace(4, 7, 9))
        assertion.more(m.size(), uint32_1)
        assertion.is_true(m.emplace(1, 1, 7))
        assertion.is_true(m.emplace(4, 5, 7))
        assertion.is_true(m.emplace(6, 7, 7))

        Dim mc As New segment_tree(Of Int64)(0, 7)
        assertion.is_true(mc.emplace(0, 7, 7))
        assertion.equal(m.size(), uint32_1)
        assertion.is_true(m.Equals(mc))
        assertion.equal(m.CompareTo(mc), 0)
        assertion.equal(m.GetHashCode(), mc.GetHashCode())

        Dim acc As New accumulate_segment_tree(Of Int64)(0, 15)
        assertion.is_true(acc.emplace(0, 3, 5))
        assertion.is_true(acc.emplace(4, 7, 8))
        assertion.is_true(acc.emplace(0, 15, 10))
        assertion.more(acc.size(), uint32_1)
        Dim v As Int64 = 0
        assertion.is_true(acc.accumulate(2, v))
        assertion.equal(v, 15L)
        assertion.is_true(acc.accumulate(6, v))
        assertion.equal(v, 18L)
        assertion.is_true(acc.accumulate(12, v))
        assertion.equal(v, 10L)
    End Sub

    Private Sub New()
    End Sub
End Class

Friend Class segment_tree_case2
    Inherits [case]

    Protected ReadOnly verify As Boolean
    Private ReadOnly emp As Boolean

    Protected Sub New(ByVal verify As Boolean, ByVal emp As Boolean)
        Me.verify = verify
        Me.emp = emp
    End Sub

    Public Sub New(ByVal verify As Boolean)
        Me.New(verify, True)
    End Sub

    Protected Shared Function rnd_position() As Int64
        Return If(isreleasebuild(), rnd_int16(), rnd_int8())
    End Function

    Private Shared Function rnd_segment(ByRef min As Int64,
                                        ByRef max As Int64) As pair(Of Int64, Int64)
        Dim i As Int64 = rnd_position()
        Dim j As Int64 = rnd_position()
        If i > j Then
            swap(i, j)
        End If
        If i < min Then
            min = i
        End If
        If j > max Then
            max = j
        End If
        Return If(i <= j, pair.emplace_of(i, j), pair.emplace_of(j, i))
    End Function

    Private Shared Function rnd_small_segment() As pair(Of Int64, Int64)
        Dim i As Int64 = rnd_position()
        Return pair.emplace_of(i, i + rnd_uint8())
    End Function

    Protected Function prepare_segments(ByRef min As Int64,
                                        ByRef max As Int64) As vector(Of pair(Of Int64, pair(Of Int64, Int64)))
        min = max_int64
        max = min_int64
        Dim r As New vector(Of pair(Of Int64, pair(Of Int64, Int64)))()
        For i As Int32 = 0 To rnd_int(10 * If(isreleasebuild(), 200, 1),
                                      20 * If(isreleasebuild(), 200, 1)) - 1
            r.emplace_back(pair.emplace_of(If(isreleasebuild(),
                                                If(emp, rnd_int64(), rnd_int()),
                                                rnd_int8()),
                                             rnd_segment(min, max)))
        Next
        Return r
    End Function

    Protected Sub stupid_find(ByVal segments As vector(Of pair(Of Int64, pair(Of Int64, Int64))),
                              ByVal p As Int64,
                              ByRef has_value As Boolean,
                              ByRef value As Int64)
        assert(Not segments Is Nothing)
        has_value = False
        value = 0
        assert(Not segments.empty())
        For j As UInt32 = 0 To segments.size() - uint32_1
            If segments(j).second.first <= p AndAlso
               segments(j).second.second >= p Then
                has_value = True
                If emp Then
                    value = segments(j).first
                Else
                    value += segments(j).first
                End If
            End If
        Next
    End Sub

    Private Function single_find_case(ByVal t As segment_tree(Of Int64),
                                      ByVal segments As vector(Of pair(Of Int64, pair(Of Int64, Int64)))) As Boolean
        assert(Not t Is Nothing)
        For i As Int32 = 0 To 1024 * If(isreleasebuild(), 10, 1) - 1
            Dim p As Int64 = rnd_position()
            Dim has_value As Boolean = False
            Dim value As Int64 = 0
            stupid_find(segments, p, has_value, value)
            Dim it As segment_tree(Of Int64).iterator = t.find(p)
            If has_value Then
                If assertion.is_not_null(it) Then
                    assertion.is_true((+it).has_value())
                    assertion.equal((+it).value(), value)
                End If
            Else
                assertion.is_true(it.is_end() OrElse Not (+it).has_value())
            End If
        Next
        Return True
    End Function

    Private Function range_find_case(ByVal t As segment_tree(Of Int64),
                                     ByVal tree_min As Int64,
                                     ByVal tree_max As Int64,
                                     ByVal segments As vector(Of pair(Of Int64, pair(Of Int64, Int64)))) As Boolean
        assert(Not t Is Nothing)
        For i As Int32 = 0 To 16 * If(isreleasebuild(), 8, 1) - 1
            Dim r As pair(Of Int64, Int64) = rnd_small_segment()
            Dim its As vector(Of pair(Of segment_tree(Of Int64).iterator, pair(Of Int64, Int64))) = t.find(r.first, r.second)
            If r.second < tree_min OrElse r.first > tree_max Then
                assertion.is_null(its)
            ElseIf assertion.is_not_null(its) Then
                Dim v1() As pair(Of Boolean, Int64) = Nothing
                ReDim v1(CInt(r.second - r.first))
                For j As Int32 = 0 To array_size_i(v1) - 1
                    v1(j) = pair.emplace_of(False, int64_0)
                Next
                assert(Not its.empty())
                For j As UInt32 = 0 To its.size() - uint32_1
                    If assertion.is_not_null(its(j)) Then
                        assertion.less_or_equal(its(j).second.first, r.second)
                        assertion.more_or_equal(its(j).second.second, r.first)
                        If Not its(j).first.is_end() AndAlso
                           (+its(j).first).has_value() Then
                            For k As Int64 = max(its(j).second.first, r.first) To min(its(j).second.second, r.second)
                                v1(CInt(k - r.first)).first = True
                                v1(CInt(k - r.first)).second = (+its(j).first).value()
                            Next
                        End If
                    End If
                Next

                Dim v2() As pair(Of Boolean, Int64) = Nothing
                ReDim v2(CInt(r.second - r.first))
                For j As Int32 = 0 To array_size_i(v2) - 1
                    v2(j) = pair.emplace_of(False, int64_0)
                Next
                For j As Int64 = r.first To r.second
                    Dim hv As Boolean = False
                    Dim v As Int64 = 0
                    stupid_find(segments, j, hv, v)
                    v2(CInt(j - r.first)).first = hv
                    v2(CInt(j - r.first)).second = v
                Next

                assertion.array_equal(v1, v2)
            End If
        Next
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Dim min As Int64 = 0
        Dim max As Int64 = 0
        Dim s As vector(Of pair(Of Int64, pair(Of Int64, Int64))) = prepare_segments(min, max)
        Dim t As New segment_tree(Of Int64)(min, max)
        assert(Not s.empty())
        For i As UInt32 = 0 To s.size() - uint32_1
            assertion.is_true(t.emplace(s(i).second.first, s(i).second.second, s(i).first))
        Next
        Return Not verify OrElse
               (single_find_case(t, s) AndAlso
                range_find_case(t, min, max, s))
    End Function
End Class

Public NotInheritable Class segment_tree_test2
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New segment_tree_case2(True), 32 * If(isreleasebuild(), 2, 1))
    End Sub
End Class

Public NotInheritable Class segment_tree_perf2
    Inherits performance_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New segment_tree_case2(False), 32 * If(isreleasebuild(), 2, 1)))
    End Sub
End Class
