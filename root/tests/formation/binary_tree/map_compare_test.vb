
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public Class map_compare_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New map_compare_case(), 100 * If(isdebugbuild(), 1, 20))
    End Sub

    Private Class map_compare_case
        Inherits [case]

        Private Shared Function create_map(ByVal v As vector(Of pair(Of String, String))) As map(Of String, String)
            assert(Not v Is Nothing)
            assert(Not v.empty())
            Dim r As New map(Of String, String)()
            Dim b() As Boolean = Nothing
            ReDim b(CInt(v.size()) - 1)
            For i As Int32 = 0 To CInt(v.size()) - 1
                Dim j As Int32 = rnd_int(0, CInt(v.size()))
                While b(j)
                    j = rnd_int(0, CInt(v.size()))
                End While
                b(j) = True
                r(v(CUInt(j)).first) = v(CUInt(j)).second
            Next
            Return r
        End Function

        Private Shared Function create_pair() As pair(Of String, String)
            Return pair.emplace_of(guid_str(), guid_str())
        End Function

        Private Shared Function create_vector() As vector(Of pair(Of String, String))
            Dim r As New vector(Of pair(Of String, String))()
            Dim c As Int32 = rnd_int(If(isdebugbuild(), 10, 100), If(isdebugbuild(), 100, 1000))
            While c > 0
                c -= 1
                r.emplace_back(create_pair())
            End While
            Return r
        End Function

        Private Shared Function run_case(ByVal l As vector(Of pair(Of String, String)),
                                         ByVal r As vector(Of pair(Of String, String)),
                                         ByVal exp As Int32) As Boolean
            assertion.equal_to_compare(create_map(l), create_map(r), exp)
            assertion.consistently_compare(
                create_map(l).direct_cast_to(Of bt(Of first_const_pair(Of String, String)))(),
                create_map(r).direct_cast_to(Of bt(Of first_const_pair(Of String, String)))())
            Return True
        End Function

        Private Shared Function equal_case() As Boolean
            Dim v As vector(Of pair(Of String, String)) = create_vector()
            Return run_case(v, v, 0)
        End Function

        Private Shared Function unequal_case() As Boolean
            Dim v As vector(Of pair(Of String, String)) = create_vector()
            Dim v2 As vector(Of pair(Of String, String)) = Nothing
            copy(v2, v)
            v2.emplace_back(create_pair())
            Return run_case(v, v2, -1)
        End Function

        Public Overrides Function run() As Boolean
            Return equal_case() AndAlso
                   unequal_case()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class binary_tree_equality_test
    Private Shared Function populate(Of T As obst(Of Int32))(ByVal factory As Func(Of T),
                                                             ByVal ParamArray values() As Int32) As T
        Dim r As T = factory()
        For Each v As Int32 In values
            assertion.is_true(r.insert(v).second)
        Next
        Return r
    End Function

    Private Shared Sub verify_tree_equality(Of T As obst(Of Int32))(ByVal factory As Func(Of T),
                                                                    Optional ByVal cloner As Func(Of T, T) = Nothing)
        Dim a As T = populate(factory, 3, 1, 2)
        Dim b As T = populate(factory, 1, 2, 3)
        Dim diff_val As T = populate(factory, 1, 2, 4)
        Dim shorter As T = populate(factory, 1, 2)

        assertion.is_true(a.Equals(a))
        assertion.is_true(a.Equals(DirectCast(b, obst(Of Int32))))
        assertion.is_true(DirectCast(a, IEquatable(Of obst(Of Int32))).Equals(b))
        assertion.is_true(DirectCast(a, IEquatable(Of bt(Of Int32))).Equals(b))
        assertion.is_true(CObj(a).Equals(CObj(b)))
        assertion.equal(a.GetHashCode(), b.GetHashCode())
        assertion.equal(a.CompareTo(CObj(b)), 0)
        assertion.equal(DirectCast(a, bt(Of Int32)).CompareTo(CObj(b)), 0)

        If Not cloner Is Nothing Then
            Dim cloned As T = cloner(a)
            assertion.is_true(a.Equals(DirectCast(cloned, obst(Of Int32))))
            assertion.is_true(CObj(a).Equals(CObj(cloned)))
            assertion.equal(a.GetHashCode(), cloned.GetHashCode())
        End If

        assertion.is_false(a.Equals(DirectCast(diff_val, obst(Of Int32))))
        assertion.is_false(CObj(a).Equals(CObj(diff_val)))
        assertion.is_false(a.Equals(DirectCast(shorter, obst(Of Int32))))
        assertion.is_false(CObj(a).Equals(CObj(shorter)))
        assertion.is_false(a.Equals(DirectCast(Nothing, obst(Of Int32))))
        assertion.is_false(DirectCast(a, bt(Of Int32)).Equals(DirectCast(Nothing, bt(Of Int32))))

        Dim bad_objs() As Object = {Nothing, 1, "wrong", New Object()}
        For Each bad As Object In bad_objs
            assertion.is_false(CObj(a).Equals(bad))
            assertion.equal(a.CompareTo(bad), 1)
            assertion.equal(DirectCast(a, bt(Of Int32)).CompareTo(bad), 1)
        Next

        Dim hs As New System.Collections.Generic.HashSet(Of T)()
        assertion.is_true(hs.Add(a))
        assertion.is_false(hs.Add(b))
        assertion.is_true(hs.Add(diff_val))
        assertion.is_true(hs.Add(shorter))
        assertion.equal(hs.Count, 3)
    End Sub

    <attributes.test>
    Private Shared Sub bt_and_obst_subclasses_implement_value_equality_and_hash_code()
        verify_tree_equality(Function() New obst(Of Int32)(), Function(x) x.clone())
        verify_tree_equality(Function() New bbst(Of Int32)())
        verify_tree_equality(Function() New sbst(Of Int32)())
        verify_tree_equality(Function() New oset(Of Int32)(), Function(x) x.clone())
        verify_tree_equality(Function() New sset(Of Int32)(), Function(x) x.clone())

        Dim oset1 As oset(Of Int32) = populate(Function() New oset(Of Int32)(), 1, 2, 3)
        Dim sset1 As sset(Of Int32) = populate(Function() New sset(Of Int32)(), 1, 2, 3)
        Dim obst1 As obst(Of Int32) = populate(Function() New obst(Of Int32)(), 1, 2, 3)
        Dim bset1 As bset(Of Int32) = populate(Function() New bset(Of Int32)(), 1, 2, 3)
        Dim bset2 As bset(Of Int32) = populate(Function() New bset(Of Int32)(), 3, 2, 1)

        assertion.is_false(oset1.Equals(CObj(bset1)))
        assertion.is_false(bset1.Equals(CObj(oset1)))
        assertion.is_false(oset1.Equals(DirectCast(bset1, obst(Of Int32))))
        assertion.is_false(oset1.Equals(DirectCast(sset1, obst(Of Int32))))
        assertion.is_false(oset1.Equals(CObj(obst1)))
        assertion.is_false(obst1.Equals(CObj(oset1)))
        assertion.is_true(DirectCast(bset1, bt(Of Int32)).Equals(DirectCast(bset2, bt(Of Int32))))
        assertion.equal(bset1.GetHashCode(), bset2.GetHashCode())

        Dim poly As New System.Collections.Generic.HashSet(Of bt(Of Int32))()
        assertion.is_true(poly.Add(oset1))
        assertion.is_true(poly.Add(sset1))
        assertion.is_true(poly.Add(bset1))
        assertion.is_false(poly.Add(bset2))
        assertion.equal(poly.Count, 3)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class map_equals_readonly_test
    Private NotInheritable Class move_box
        Implements ICloneable, ICloneable(Of move_box), IEquatable(Of move_box)

        Public Shared clone_count As Int32
        Public value As String

        Public Sub New(ByVal value As String)
            Me.value = value
        End Sub

        Public Function Clone() As Object Implements ICloneable.Clone
            Return CloneT()
        End Function

        Public Function CloneT() As move_box Implements ICloneable(Of move_box).Clone
            clone_count += 1
            Dim r As New move_box(Me.value)
            Me.value = Nothing
            Return r
        End Function

        Public Overloads Function Equals(ByVal other As move_box) As Boolean Implements IEquatable(Of move_box).Equals
            Return Not other Is Nothing AndAlso String.Equals(Me.value, other.value, StringComparison.Ordinal)
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, move_box))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return If(value Is Nothing, 0, value.GetHashCode())
        End Function
    End Class

    Private Shared Sub verify_map_unique_ptr(Of M)(ByVal factory As Func(Of M),
                                                   ByVal emplace_fn As Action(Of M, Int32, unique_ptr(Of String)),
                                                   ByVal get_fn As Func(Of M, Int32, unique_ptr(Of String)),
                                                   ByVal eq_typed As Func(Of M, M, Boolean))
        Dim a As M = factory()
        Dim b As M = factory()
        Dim c As M = factory()
        Dim p1 As New unique_ptr(Of String)("one")
        Dim p2 As New unique_ptr(Of String)("two")
        Dim p3 As New unique_ptr(Of String)("one")
        emplace_fn(a, 1, p1)
        emplace_fn(a, 2, p2)
        emplace_fn(b, 1, p3)
        emplace_fn(b, 2, New unique_ptr(Of String)("other"))
        emplace_fn(c, 1, New unique_ptr(Of String)("one"))

        assertion.is_true(eq_typed(a, a))
        assertion.is_true(CObj(a).Equals(CObj(a)))
        assertion.is_false(eq_typed(a, b))
        assertion.is_false(CObj(a).Equals(CObj(b)))
        assertion.is_false(eq_typed(a, c))
        assertion.is_false(eq_typed(a, Nothing))
        assertion.is_false(CObj(a).Equals(Nothing))
        assertion.is_false(CObj(a).Equals("unrelated"))
        assertion.is_false(CObj(a).Equals(42))

        assertion.is_false(get_fn(a, 1).empty())
        assertion.equal(get_fn(a, 1).get(), "one")
        assertion.is_false(get_fn(a, 2).empty())
        assertion.equal(get_fn(a, 2).get(), "two")
        assertion.is_false(get_fn(b, 1).empty())
        assertion.equal(get_fn(b, 1).get(), "one")
        assertion.is_false(get_fn(b, 2).empty())
        assertion.equal(get_fn(b, 2).get(), "other")
    End Sub

    Private Shared Sub verify_map_move_box(Of M)(ByVal factory As Func(Of M),
                                                 ByVal emplace_fn As Action(Of M, Int32, move_box),
                                                 ByVal get_fn As Func(Of M, Int32, move_box),
                                                 ByVal eq_typed As Func(Of M, M, Boolean))
        Dim a As M = factory()
        Dim b As M = factory()
        Dim diff_val As M = factory()
        Dim diff_key As M = factory()
        emplace_fn(a, 1, New move_box("alpha"))
        emplace_fn(a, 2, New move_box("beta"))
        emplace_fn(b, 2, New move_box("beta"))
        emplace_fn(b, 1, New move_box("alpha"))
        emplace_fn(diff_val, 1, New move_box("alpha"))
        emplace_fn(diff_val, 2, New move_box("gamma"))
        emplace_fn(diff_key, 1, New move_box("alpha"))
        emplace_fn(diff_key, 3, New move_box("beta"))

        Dim before As Int32 = move_box.clone_count
        assertion.is_true(eq_typed(a, b))
        assertion.is_true(eq_typed(b, a))
        assertion.is_true(CObj(a).Equals(CObj(b)))
        assertion.is_false(eq_typed(a, diff_val))
        assertion.is_false(eq_typed(a, diff_key))
        assertion.equal(move_box.clone_count, before)
        assertion.equal(get_fn(a, 1).value, "alpha")
        assertion.equal(get_fn(a, 2).value, "beta")
        assertion.equal(get_fn(b, 1).value, "alpha")
        assertion.equal(get_fn(b, 2).value, "beta")
        assertion.equal(get_fn(diff_val, 2).value, "gamma")
        assertion.equal(get_fn(diff_key, 3).value, "beta")
    End Sub

    <attributes.test>
    Private Shared Sub map_variants_equals_is_readonly_and_preserves_unique_ptr_and_type_symmetry()
        verify_map_unique_ptr(Function() New map(Of Int32, unique_ptr(Of String))(),
                              Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                              Function(m, k) (+m.find(k)).second,
                              Function(x, y) x.Equals(y))
        verify_map_unique_ptr(Function() New bmap(Of Int32, unique_ptr(Of String))(),
                              Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                              Function(m, k) (+m.find(k)).second,
                              Function(x, y) x.Equals(y))
        verify_map_unique_ptr(Function() New omap(Of Int32, unique_ptr(Of String))(),
                              Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                              Function(m, k) (+m.find(k)).second,
                              Function(x, y) x.Equals(y))
        verify_map_unique_ptr(Function() New smap(Of Int32, unique_ptr(Of String))(),
                              Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                              Function(m, k) (+m.find(k)).second,
                              Function(x, y) x.Equals(y))
        verify_map_unique_ptr(Function() New unordered_map(Of Int32, unique_ptr(Of String))(),
                              Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                              Function(m, k) (+m.find(k)).second,
                              Function(x, y) x.Equals(y))

        verify_map_move_box(Function() New map(Of Int32, move_box)(),
                            Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                            Function(m, k) (+m.find(k)).second,
                            Function(x, y) x.Equals(y))
        verify_map_move_box(Function() New bmap(Of Int32, move_box)(),
                            Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                            Function(m, k) (+m.find(k)).second,
                            Function(x, y) x.Equals(y))
        verify_map_move_box(Function() New omap(Of Int32, move_box)(),
                            Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                            Function(m, k) (+m.find(k)).second,
                            Function(x, y) x.Equals(y))
        verify_map_move_box(Function() New smap(Of Int32, move_box)(),
                            Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                            Function(m, k) (+m.find(k)).second,
                            Function(x, y) x.Equals(y))
        verify_map_move_box(Function() New unordered_map(Of Int32, move_box)(),
                            Sub(m, k, v) assertion.is_true(m.emplace(k, v).second),
                            Function(m, k) (+m.find(k)).second,
                            Function(x, y) x.Equals(y))

        Dim m1 As New map(Of Int32, Int32)()
        Dim bm1 As New bmap(Of Int32, Int32)()
        Dim om1 As New omap(Of Int32, Int32)()
        Dim sm1 As New smap(Of Int32, Int32)()
        Dim um1 As New unordered_map(Of Int32, Int32)()
        m1(1) = 10 : bm1(1) = 10 : om1(1) = 10 : sm1(1) = 10 : um1(1) = 10
        Dim all() As Object = {m1, bm1, om1, sm1, um1}
        For i As Int32 = 0 To all.Length - 1
            For j As Int32 = 0 To all.Length - 1
                assertion.equal(all(i).Equals(all(j)), i = j)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class set_equals_readonly_test
    Private NotInheritable Class move_key
        Implements ICloneable, ICloneable(Of move_key), IComparable, IComparable(Of move_key), IEquatable(Of move_key)

        Public Shared clone_count As Int32
        Public value As String

        Public Sub New(ByVal value As String)
            Me.value = value
        End Sub

        Public Function Clone() As Object Implements ICloneable.Clone
            Return CloneT()
        End Function

        Public Function CloneT() As move_key Implements ICloneable(Of move_key).Clone
            clone_count += 1
            Dim r As New move_key(Me.value)
            Me.value = Nothing
            Return r
        End Function

        Public Function CompareTo(ByVal other As move_key) As Int32 Implements IComparable(Of move_key).CompareTo
            If other Is Nothing Then
                Return 1
            End If
            Return String.CompareOrdinal(Me.value, other.value)
        End Function

        Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
            Return CompareTo(TryCast(obj, move_key))
        End Function

        Public Overloads Function Equals(ByVal other As move_key) As Boolean Implements IEquatable(Of move_key).Equals
            Return Not other Is Nothing AndAlso String.Equals(Me.value, other.value, StringComparison.Ordinal)
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, move_key))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return If(value Is Nothing, 0, value.GetHashCode())
        End Function
    End Class

    Private Shared Sub verify_set(Of S)(ByVal factory As Func(Of S),
                                        ByVal emplace_fn As Action(Of S, move_key),
                                        ByVal eq_typed As Func(Of S, S, Boolean))
        Dim a As S = factory()
        Dim b As S = factory()
        Dim diff As S = factory()
        Dim shorter As S = factory()
        Dim k1 As New move_key("alpha")
        Dim k2 As New move_key("beta")
        Dim k3 As New move_key("beta")
        Dim k4 As New move_key("alpha")
        Dim k5 As New move_key("alpha")
        Dim k6 As New move_key("gamma")
        Dim k7 As New move_key("alpha")
        emplace_fn(a, k1)
        emplace_fn(a, k2)
        emplace_fn(b, k3)
        emplace_fn(b, k4)
        emplace_fn(diff, k5)
        emplace_fn(diff, k6)
        emplace_fn(shorter, k7)

        Dim before As Int32 = move_key.clone_count
        assertion.is_true(eq_typed(a, a))
        assertion.is_true(eq_typed(a, b))
        assertion.is_true(eq_typed(b, a))
        assertion.is_true(CObj(a).Equals(CObj(b)))
        assertion.is_false(eq_typed(a, diff))
        assertion.is_false(CObj(a).Equals(CObj(diff)))
        assertion.is_false(eq_typed(a, shorter))
        assertion.is_false(eq_typed(a, Nothing))
        assertion.is_false(CObj(a).Equals(Nothing))
        assertion.is_false(CObj(a).Equals("unrelated"))
        assertion.is_false(CObj(a).Equals(42))
        assertion.equal(move_key.clone_count, before)
        assertion.equal(k1.value, "alpha")
        assertion.equal(k2.value, "beta")
        assertion.equal(k3.value, "beta")
        assertion.equal(k4.value, "alpha")
        assertion.equal(k6.value, "gamma")
    End Sub

    <attributes.test>
    Private Shared Sub set_variants_equals_is_readonly_and_preserves_type_symmetry()
        verify_set(Function() New [set](Of move_key)(),
                   Sub(s, k) assertion.is_true(s.emplace(k).second),
                   Function(x, y) x.Equals(y))
        verify_set(Function() New bset(Of move_key)(),
                   Sub(s, k) assertion.is_true(s.emplace(k).second),
                   Function(x, y) x.Equals(y))
        verify_set(Function() New unordered_set(Of move_key)(),
                   Sub(s, k) assertion.is_true(s.emplace(k).second),
                   Function(x, y) x.Equals(y))

        Dim s1 As New [set](Of Int32)()
        Dim bs1 As New bset(Of Int32)()
        Dim us1 As New unordered_set(Of Int32)()
        Dim os1 As New oset(Of Int32)()
        assertion.is_true(s1.insert(1).second)
        assertion.is_true(bs1.insert(1).second)
        assertion.is_true(us1.insert(1).second)
        assertion.is_true(os1.insert(1).second)
        Dim all() As Object = {s1, bs1, us1, os1}
        For i As Int32 = 0 To all.Length - 1
            For j As Int32 = 0 To all.Length - 1
                assertion.equal(all(i).Equals(all(j)), i = j)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
