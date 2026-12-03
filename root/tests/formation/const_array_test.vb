
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class const_array_test
    <test>
    Private Shared Sub basics_case()
        Dim a As const_array(Of Int32) = const_array.of(New Int32() {1, 2, 3})
        assertion.is_false(a.empty())
        assertion.is_false(a.null_or_empty())
        assertion.equal(a.size(), CUInt(3))
        assertion.equal(a(0), 1)
        assertion.equal(a(1), 2)
        assertion.equal(a(2), 3)
        assertion.equal(a.ToString(), "[1, 2, 3]")

        Dim raw() As Int32 = a.as_array()
        assertion.array_equal(raw, New Int32() {1, 2, 3})
        raw(0) = 99
        assertion.equal(a(0), 1)

        Dim via_plus() As Int32 = +a
        assertion.array_equal(via_plus, New Int32() {1, 2, 3})

        Dim empty_arr As const_array(Of Int32) = const_array.of(New Int32() {})
        assertion.is_true(empty_arr.empty())
        assertion.is_true(empty_arr.null_or_empty())
        assertion.equal(empty_arr.size(), uint32_0)
        assertion.array_equal(empty_arr.as_array(), New Int32() {})

        Dim null_arr As const_array(Of Int32) = Nothing
        assertion.is_true(null_arr.null_or_empty())
        assertion.is_null(+null_arr)
    End Sub

    <test>
    Private Shared Sub factory_case()
        Dim e As const_array(Of String) = const_array.elements("a", "b", "c")
        assertion.equal(e.size(), CUInt(3))
        assertion.equal(e(0), "a")
        assertion.equal(e(1), "b")
        assertion.equal(e(2), "c")

        Dim r As const_array(Of Int32) = const_array.repeat_of(7, CUInt(4))
        assertion.array_equal(r.as_array(), New Int32() {7, 7, 7, 7})

        Dim idx As Int32 = 0
        Dim g As const_array(Of Int32) = const_array.alloc_of(Function() As Int32
                                                                  idx += 1
                                                                  Return idx * 10
                                                              End Function,
                                                              CUInt(3))
        assertion.array_equal(g.as_array(), New Int32() {10, 20, 30})
        assertion.equal(g.stream().aggregate(stream(Of Int32).aggregators.sum), 60)
    End Sub

    <test>
    Private Shared Sub equals_and_compare_case()
        Dim a As const_array(Of Int32) = const_array.elements(1, 2, 3)
        Dim b As const_array(Of Int32) = const_array.elements(1, 2, 3)
        Dim c As const_array(Of Int32) = const_array.elements(1, 2, 4)
        Dim empty1 As const_array(Of Int32) = const_array.of(New Int32() {})
        Dim empty2 As const_array(Of Int32) = const_array.of(New Int32() {})

        assertion.is_true(a.Equals(b))
        assertion.is_true(a.Equals(direct_cast(Of Object)(b)))
        assertion.equal(a.GetHashCode(), b.GetHashCode())
        assertion.is_false(a.Equals(c))
        assertion.is_false(a.Equals(direct_cast(Of Object)(c)))
        assertion.is_false(a.Equals(direct_cast(Of const_array(Of Int32))(Nothing)))
        assertion.is_false(a.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(a.Equals(direct_cast(Of Object)("not a const_array")))
        assertion.is_false(a.Equals(direct_cast(Of Object)(New const_array(Of Int32)() {a})))

        assertion.is_true(empty1.Equals(empty2))
        assertion.is_true(empty1.Equals(direct_cast(Of Object)(empty2)))
        assertion.is_false(empty1.Equals(direct_cast(Of const_array(Of Int32))(Nothing)))
        assertion.is_false(empty1.Equals(direct_cast(Of Object)(Nothing)))
        assertion.is_false(empty1.Equals(direct_cast(Of Object)("x")))

        assertion.equal(a.CompareTo(b), 0)
        assertion.equal(a.CompareTo(direct_cast(Of Object)(b)), 0)
        assertion.less(a.CompareTo(c), 0)
        assertion.more(c.CompareTo(a), 0)
        assertion.more(a.CompareTo(direct_cast(Of const_array(Of Int32))(Nothing)), 0)
        assertion.more(a.CompareTo(direct_cast(Of Object)(Nothing)), 0)
        assertion.equal(const_array.compare(direct_cast(Of const_array(Of Int32))(Nothing),
                                            direct_cast(Of const_array(Of Int32))(Nothing)),
                        0)
        assertion.less(const_array.compare(Nothing, a), 0)
        assertion.more(const_array.compare(a, Nothing), 0)

        Dim raw() As Int32 = {1, 2, 3}
        assertion.is_false(a.Equals(CObj(raw)))
        assertion.is_false(raw.Equals(CObj(a)))
        assertion.more(a.CompareTo(CObj(raw)), 0)
        Dim empty_raw() As Int32 = {}
        assertion.is_false(empty1.Equals(CObj(empty_raw)))
        assertion.is_false(empty_raw.Equals(CObj(empty1)))
        assertion.more(empty1.CompareTo(CObj(empty_raw)), 0)

        Dim mut As array(Of Int32) = array.elements(1, 2, 3)
        assertion.is_true(a.Equals(CObj(mut)))
        assertion.is_true(mut.Equals(CObj(a)))
        assertion.equal(a.GetHashCode(), mut.GetHashCode())
        assertion.equal(a.CompareTo(CObj(mut)), 0)
        assertion.equal(mut.CompareTo(CObj(a)), 0)
    End Sub

    <test>
    Private Shared Sub clone_and_move_case()
        Dim src As const_array(Of String) = const_array.elements("x", "y", "z")
        Dim cloned As const_array(Of String) = src.CloneT()
        assertion.is_true(src.Equals(cloned))
        assertion.is_false(Object.ReferenceEquals(src, cloned))
        assertion.is_true(src.Equals(src.Clone()))

        Dim moved As const_array(Of String) = const_array(Of String).move(src)
        assertion.array_equal(moved.as_array(), New String() {"x", "y", "z"})
        assertion.array_equal(src.as_array(), New String() {Nothing, Nothing, Nothing})
        assertion.is_null(const_array(Of String).move(Nothing))
    End Sub

    Private NotInheritable Class equatable_only
        Implements IEquatable(Of equatable_only)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As equatable_only) As Boolean _
                Implements IEquatable(Of equatable_only).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, equatable_only))
        End Function
    End Class

    Private NotInheritable Class plain_ref
    End Class

    <test>
    Private Shared Sub equals_supports_non_comparable_elements_case()
        Dim m1 As New unordered_map(Of String, Int32)()
        m1.emplace("a", 1)
        Dim m2 As New unordered_map(Of String, Int32)()
        m2.emplace("a", 1)
        Dim m3 As New unordered_map(Of String, Int32)()
        m3.emplace("a", 2)

        Dim cm1 As const_array(Of unordered_map(Of String, Int32)) = const_array.elements(m1)
        Dim cm2 As const_array(Of unordered_map(Of String, Int32)) = const_array.elements(m2)
        Dim cm3 As const_array(Of unordered_map(Of String, Int32)) = const_array.elements(m3)
        assertion.is_true(cm1.Equals(cm2))
        assertion.is_true(cm1.Equals(DirectCast(cm2, Object)))
        assertion.is_true(equal(cm1, cm2))
        assertion.is_false(cm1.Equals(cm3))
        assertion.is_false(equal(cm1, cm3))
        assertion.is_false(cm1.Equals(DirectCast(Nothing, const_array(Of unordered_map(Of String, Int32)))))
        assertion.is_false(cm1.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(cm1.Equals(DirectCast("other", Object)))

        Dim ce1 As const_array(Of equatable_only) = const_array.elements(New equatable_only(3), New equatable_only(4))
        Dim ce2 As const_array(Of equatable_only) = const_array.elements(New equatable_only(3), New equatable_only(4))
        Dim ce3 As const_array(Of equatable_only) = const_array.elements(New equatable_only(3), New equatable_only(5))
        assertion.is_true(ce1.Equals(ce2))
        assertion.is_true(ce1.Equals(DirectCast(ce2, Object)))
        assertion.is_true(equal(ce1, ce2))
        assertion.is_false(ce1.Equals(ce3))
        assertion.is_false(equal(ce1, ce3))

        Dim p1 As New plain_ref()
        Dim p2 As New plain_ref()
        Dim cp1 As const_array(Of plain_ref) = const_array.elements(p1)
        Dim cp2 As const_array(Of plain_ref) = const_array.elements(p1)
        Dim cp3 As const_array(Of plain_ref) = const_array.elements(p2)
        assertion.is_true(cp1.Equals(cp2))
        assertion.is_true(cp1.Equals(DirectCast(cp2, Object)))
        assertion.is_true(equal(cp1, cp2))
        assertion.is_false(cp1.Equals(cp3))
        assertion.is_false(equal(cp1, cp3))

        Dim empty1 As const_array(Of equatable_only) = const_array.of(New equatable_only() {})
        Dim empty2 As const_array(Of equatable_only) = const_array.of(New equatable_only() {})
        assertion.is_true(empty1.Equals(empty2))
        assertion.is_true(equal(empty1, empty2))
        assertion.is_false(empty1.Equals(ce1))
    End Sub

    <test>
    Private Shared Sub array_factory_mutation_and_zero_copy_case()
        Dim idx As Int32 = 0
        Dim allocated As array(Of Int32) = array.alloc_of(Function() As Int32
                                                              idx += 1
                                                              Return idx * 10
                                                          End Function,
                                                          CUInt(3))
        assertion.array_equal(allocated.as_array(), New Int32() {10, 20, 30})
        allocated(1) = 25
        assertion.equal(allocated(1), 25)
        Dim backing() As Int32 = allocated.as_array()
        backing(2) = 35
        assertion.equal(allocated(2), 35)
        Dim via_cast() As Int32 = allocated
        assertion.reference_equal(via_cast, backing)
        assertion.equal(allocated.stream().aggregate(stream(Of Int32).aggregators.sum), 70)

        Dim repeated As array(Of Int32) = array.repeat_of(7, CUInt(4))
        assertion.array_equal(repeated.as_array(), New Int32() {7, 7, 7, 7})
        repeated(0) = 9
        assertion.equal(repeated(0), 9)

        Dim elems As array(Of String) = array.elements("a", "b")
        assertion.array_equal(elems.as_array(), New String() {"a", "b"})

        Dim raw_s() As String = {"x", "y"}
        Dim wrapped As array(Of String) = array.of(raw_s)
        assertion.reference_equal(wrapped.as_array(), raw_s)

        Dim cloned As array(Of String) = wrapped.CloneT()
        cloned(0) = "z"
        assertion.equal(wrapped(0), "x")
        assertion.equal(cloned(0), "z")

        Dim moved As array(Of String) = array(Of String).move(wrapped)
        assertion.array_equal(moved.as_array(), New String() {"x", "y"})
        assertion.array_equal(wrapped.as_array(), New String() {Nothing, Nothing})
        assertion.is_null(array(Of String).move(Nothing))
    End Sub

    Private Sub New()
    End Sub
End Class
