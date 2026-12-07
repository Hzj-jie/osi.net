
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utils
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.utt

Public Class compare_perf
    Inherits performance_case_wrapper

    Private Class compare_perf_case
        Inherits compare_test

        Public Sub New()
            MyBase.New(1000000, max(Environment.ProcessorCount() >> 1, 1))
        End Sub
    End Class

    Public Sub New()
        MyBase.New(New compare_perf_case())
    End Sub
End Class

Public Class compare_test
    Inherits case_wrapper

    Public Sub New()
        Me.New(20000, 1)
    End Sub

    Private Shared Function chained_case(ByVal repeat_count As Int32) As [case]
        Return chained(repeat(New compare_case(), repeat_count),
                       New not_comparable_case(),
                       New comparer_defined_case())
    End Function

    Protected Sub New(ByVal repeat_count As Int32, ByVal thread_count As Int32)
        MyBase.New(If(thread_count > 1,
                      multithreading(chained_case(repeat_count),
                                     thread_count),
                      chained_case(repeat_count)))
    End Sub

    'to avoid the impact from suppress_compare_error
    Public Overrides Function reserved_processors() As Int16
        Return CShort(Environment.ProcessorCount())
    End Function

    Public Overrides Function run() As Boolean
        Using scoped.atomic_bool(suppress.compare_error)
            Return MyBase.run()
        End Using
    End Function

    Private Class compare_case
        Inherits [case]

        Private Class not_comparable
            Public ReadOnly v As Int32

            Public Sub New(ByVal v As Int32)
                Me.v = v
            End Sub
        End Class

        Private Class comparable_class
            Implements IComparable(Of comparable_class), IComparable(Of not_comparable), IComparable

            Public ReadOnly v As Int32

            Public Sub New(ByVal v As Int32)
                Me.v = v
            End Sub

            Public Function CompareTo(ByVal other As comparable_class) As Int32 _
                Implements IComparable(Of comparable_class).CompareTo
                Return v.CompareTo(other.v)
            End Function

            Public Function CompareTo(ByVal other As not_comparable) As Int32 _
                Implements IComparable(Of not_comparable).CompareTo
                Return v.CompareTo(other.v)
            End Function

            Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
                If TypeOf obj Is comparable_class Then
                    Return CompareTo(cast(Of comparable_class)(obj))
                ElseIf TypeOf obj Is not_comparable Then
                    Return CompareTo(cast(Of not_comparable)(obj))
                Else
                    assertion.is_true(False, "should not call CompareTo in comparable_class with unknown object")
                    Throw New ArgumentException("not comparable")
                    Return rnd_int(min_int32, max_int32)
                End If
            End Function
        End Class

        Private Structure comparable_struct
            Implements IComparable(Of comparable_struct), IComparable(Of not_comparable)

            Public ReadOnly v As Int32

            Public Sub New(ByVal v As Int32)
                Me.v = v
            End Sub

            Public Function CompareTo(ByVal other As comparable_struct) As Int32 _
                Implements IComparable(Of comparable_struct).CompareTo
                Return v.CompareTo(other.v)
            End Function

            Public Function CompareTo(ByVal other As not_comparable) As Int32 _
                Implements IComparable(Of not_comparable).CompareTo
                Return v.CompareTo(other.v)
            End Function
        End Structure

        Private Class comparable
            Implements IComparable

            Public ReadOnly v As Int32

            Public Sub New(ByVal v As Int32)
                Me.v = v
            End Sub

            Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
                Return v.CompareTo(cast(Of comparable)(obj).v)
            End Function
        End Class

        Private Shared Function compare_case(Of T, T2)(ByVal this As T,
                                                       ByVal that As T2,
                                                       ByVal exp As Int32,
                                                       ByVal comparable As Boolean) As Boolean
            assertion.equal(osi.root.connector.comparable(this, that), comparable)
            If comparable Then
                assertion.equal(compare(this, that), exp)
            Else
                assertion.is_false(compare(this, that, 0))
            End If
            Return True
        End Function

        Private Shared Function compare_case(Of T, T2)(ByVal this As T,
                                                       ByVal that As T2,
                                                       ByVal exp As Int32) As Boolean
            Return compare_case(this, that, exp, True)
        End Function

        Private Shared Function not_comparable_case(Of T, T2)(ByVal this As T,
                                                              ByVal that As T2) As Boolean
            Return compare_case(this, that, 0, False)
        End Function

        Private Shared Function string_compare() As Boolean
            Dim s1 As String = Nothing
            Dim s2 As String = Nothing
            s1 = rnd_ascii_display_chars(rnd_int(10, 30))
            s2 = rnd_ascii_display_chars(rnd_int(4, 80))
            Return compare_case(s1, s2, strcmp(s1, s2)) AndAlso
                   compare_case(s1, s1, 0) AndAlso
                   compare_case(s2, s2, 0) AndAlso
                   not_comparable_case(s1, 0) AndAlso
                   not_comparable_case(0, s1)
        End Function

        Private Shared Function int_compare() As Boolean
            Dim i1 As Int32 = 0
            Dim i2 As Int32 = 0
            i1 = rnd_int(min_int32, max_int32)
            i2 = rnd_int(min_int32, max_int32)
            Return compare_case(i1, i2, i1.CompareTo(i2)) AndAlso
                   compare_case(i1, i1, 0) AndAlso
                   compare_case(i2, i2, 0) AndAlso
                   compare_case(i1, Convert.ToInt64(i1), 0) AndAlso
                   compare_case(Convert.ToInt64(i1), i1, 0) AndAlso
                   compare_case(i1, Convert.ToInt64(i2), i1.CompareTo(i2)) AndAlso
                   compare_case(Convert.ToInt64(i1), i2, i1.CompareTo(i2))
        End Function

        Private Shared Function nullable_compare() As Boolean
            Const zero As Int32 = 0
            Dim i1 As Int32 = 0
            Dim i2 As Int32 = 0
            i1 = rnd_int(min_int32, max_int32)
            i2 = rnd_int(min_int32, max_int32)
            Dim n As Int32? = Nothing
            Return compare_case(New Int32?(i1), i2, i1.CompareTo(i2)) AndAlso
                   compare_case(i2, New Int32?(i1), i2.CompareTo(i1)) AndAlso
                   compare_case(New Int32?(i1), i1, 0) AndAlso
                   compare_case(i1, New Int32?(i1), 0) AndAlso
                   compare_case(New Int32?(i2), i2, 0) AndAlso
                   compare_case(i2, New Int32?(i2), 0) AndAlso
                   compare_case(New Int32?(zero), i1, zero.CompareTo(i1)) AndAlso
                   compare_case(i1, New Int32?(zero), i1.CompareTo(zero)) AndAlso
                   compare_case(n, i1, npos) AndAlso
                   compare_case(i1, n, 1) AndAlso
                   not_comparable_case(New Int32?(i1), Convert.ToInt64(i2)) AndAlso
                   not_comparable_case(Convert.ToInt64(i2), New Int32?(i1))
        End Function

        Private Shared Function comparable_compare() As Boolean
            Dim c1 As comparable = Nothing
            Dim c2 As comparable = Nothing
            c1 = New comparable(rnd_int(min_int32, max_int32))
            c2 = New comparable(rnd_int(min_int32, max_int32))
            Return compare_case(c1, c2, c1.CompareTo(c2)) AndAlso
                   compare_case(c1, c2, c1.v.CompareTo(c2.v)) AndAlso
                   compare_case(c1, DirectCast(Nothing, comparable), 1) AndAlso
                   compare_case(c1, c1, 0) AndAlso
                   compare_case(DirectCast(Nothing, comparable), c2, npos) AndAlso
                   compare_case(c2, c2, 0)
        End Function

        Private Shared Function comparable_class_compare() As Boolean
            Dim cc As comparable_class = Nothing
            Dim nc As not_comparable = Nothing
            Dim cc2 As comparable_class = Nothing
            cc = New comparable_class(rnd_int(min_int32, max_int32))
            nc = New not_comparable(rnd_int(min_int32, max_int32))
            cc2 = New comparable_class(rnd_int(min_int32, max_int32))
            Return compare_case(cc, nc, cc.v.CompareTo(nc.v)) AndAlso
                   compare_case(cc, nc, cc.CompareTo(nc)) AndAlso
                   compare_case(nc, cc, comparer.reverse(cc.v.CompareTo(nc.v))) AndAlso
                   compare_case(nc, cc, comparer.reverse(cc.CompareTo(nc))) AndAlso
                   compare_case(cc, cc2, cc.v.CompareTo(cc2.v)) AndAlso
                   compare_case(cc, cc2, cc.CompareTo(cc2)) AndAlso
                   compare_case(cc, cc, 0) AndAlso
                   compare_case(cc, DirectCast(Nothing, comparable_class), 1) AndAlso
                   compare_case(DirectCast(Nothing, comparable_class), cc, npos)
        End Function

        Private Shared Function comparable_struct_compare() As Boolean
            Dim cc As comparable_struct = Nothing
            Dim nc As not_comparable = Nothing
            Dim cc2 As comparable_struct = Nothing
            cc = New comparable_struct(rnd_int(min_int32, max_int32))
            nc = New not_comparable(rnd_int(min_int32, max_int32))
            cc2 = New comparable_struct(rnd_int(min_int32, max_int32))
            'a known issue in .net framework to cause NullReferenceException when DirectCast nothing to a structure
            Dim n As comparable_struct = Nothing

            Return compare_case(cc, nc, cc.v.CompareTo(nc.v)) AndAlso
                   compare_case(cc, nc, cc.CompareTo(nc)) AndAlso
                   compare_case(nc, cc, comparer.reverse(cc.v.CompareTo(nc.v))) AndAlso
                   compare_case(nc, cc, comparer.reverse(cc.CompareTo(nc))) AndAlso
                   compare_case(cc, cc2, cc.v.CompareTo(cc2.v)) AndAlso
                   compare_case(cc, cc2, cc.CompareTo(cc2)) AndAlso
                   compare_case(cc, cc, 0) AndAlso
                   compare_case(cc, n, cc.v.CompareTo(n.v)) AndAlso
                   compare_case(cc, n, comparer.reverse(n.v.CompareTo(cc.v))) AndAlso
                   compare_case(n, cc, comparer.reverse(cc.v.CompareTo(n.v))) AndAlso
                   compare_case(n, cc, n.v.CompareTo(cc.v))
        End Function

        Protected Shared Function not_comparable_compare() As Boolean
            Dim nc1 As not_comparable = Nothing
            Dim nc2 As not_comparable = Nothing
            nc1 = New not_comparable(rnd_int(min_int32, max_int32))
            nc2 = New not_comparable(rnd_int(min_int32, max_int32))
            Return not_comparable_case(nc1, nc2) AndAlso
                   not_comparable_case(nc2, nc1) AndAlso
                   compare_case(nc1, nc1, 0) AndAlso
                   compare_case(nc1, DirectCast(Nothing, not_comparable), 1) AndAlso
                   compare_case(DirectCast(Nothing, not_comparable), nc1, npos)
        End Function

        Private Shared Function compare_as_object() As Boolean
            Dim cc As comparable_class = Nothing
            Dim nc As not_comparable = Nothing
            Dim cc2 As comparable_class = Nothing
            cc = New comparable_class(rnd_int(min_int32, max_int32))
            nc = New not_comparable(rnd_int(min_int32, max_int32))
            cc2 = New comparable_class(rnd_int(min_int32, max_int32))
            Return compare_case(Of Object, Object)(cc, nc, cc.v.CompareTo(nc.v)) AndAlso
                   compare_case(Of Object, Object)(cc, nc, cc.CompareTo(nc)) AndAlso
                   compare_case(Of Object, Object)(nc, cc, comparer.reverse(cc.v.CompareTo(nc.v))) AndAlso
                   compare_case(Of Object, Object)(nc, cc, comparer.reverse(cc.CompareTo(nc))) AndAlso
                   compare_case(Of Object, Object)(cc, cc2, cc.v.CompareTo(cc2.v)) AndAlso
                   compare_case(Of Object, Object)(cc, cc2, cc.CompareTo(cc2)) AndAlso
                   compare_case(Of Object, Object)(cc, cc, 0) AndAlso
                   compare_case(Of Object, Object)(cc, Nothing, 1) AndAlso
                   compare_case(Of Object, Object)(Nothing, cc, npos) AndAlso
                                                                             _
                   compare_case(Of comparable_class, Object)(cc, nc, cc.v.CompareTo(nc.v)) AndAlso
                   compare_case(Of comparable_class, Object)(cc, nc, cc.CompareTo(nc)) AndAlso
                   compare_case(Of not_comparable, Object)(nc, cc, comparer.reverse(cc.v.CompareTo(nc.v))) AndAlso
                   compare_case(Of not_comparable, Object)(nc, cc, comparer.reverse(cc.CompareTo(nc))) AndAlso
                   compare_case(Of comparable_class, Object)(cc, cc2, cc.v.CompareTo(cc2.v)) AndAlso
                   compare_case(Of comparable_class, Object)(cc, cc2, cc.CompareTo(cc2)) AndAlso
                   compare_case(Of comparable_class, Object)(cc, cc, 0) AndAlso
                   compare_case(Of comparable_class, Object)(cc, Nothing, 1) AndAlso
                   compare_case(Of comparable_class, Object)(Nothing, cc, npos) AndAlso
                   compare_case(Of not_comparable, Object)(Nothing, cc, npos) AndAlso
                                                                                     _
                   compare_case(Of Object, not_comparable)(cc, nc, cc.v.CompareTo(nc.v)) AndAlso
                   compare_case(Of Object, not_comparable)(cc, nc, cc.CompareTo(nc)) AndAlso
                   compare_case(Of Object, comparable_class)(nc, cc, comparer.reverse(cc.v.CompareTo(nc.v))) AndAlso
                   compare_case(Of Object, comparable_class)(nc, cc, comparer.reverse(cc.CompareTo(nc))) AndAlso
                   compare_case(Of Object, comparable_class)(cc, cc2, cc.v.CompareTo(cc2.v)) AndAlso
                   compare_case(Of Object, comparable_class)(cc, cc2, cc.CompareTo(cc2)) AndAlso
                   compare_case(Of Object, comparable_class)(cc, cc, 0) AndAlso
                   compare_case(Of Object, comparable_class)(cc, Nothing, 1) AndAlso
                   compare_case(Of Object, not_comparable)(cc, Nothing, 1) AndAlso
                   compare_case(Of Object, comparable_class)(Nothing, cc, npos)
        End Function

        Private Shared Function compare_as_object2() As Boolean
            Dim i As Int32 = 0
            Dim j As Int32 = 0
            i = rnd_int(min_int32, max_int32)
            j = rnd_int(min_int32, max_int32)
            Return compare_case(Of Object, Object)(i, Convert.ToInt64(j), i.CompareTo(j)) AndAlso
                   compare_case(Of Object, Object)(i, j, i.CompareTo(j)) AndAlso
                   compare_case(Of Object, Object)(Convert.ToInt64(i), j, i.CompareTo(j)) AndAlso
                                                                                                 _
                   not_comparable_case(Of Int32, Object)(i, Convert.ToInt64(j)) AndAlso  ' TODO: Make these two workable
                   compare_case(Of Int32, Object)(i, j, i.CompareTo(j)) AndAlso
                   not_comparable_case(Of Int64, Object)(Convert.ToInt64(i), j) AndAlso
                                                                                       _
                   not_comparable_case(Of Object, Int64)(i, Convert.ToInt64(j)) AndAlso
                   compare_case(Of Object, Int32)(i, j, i.CompareTo(j)) AndAlso
                   not_comparable_case(Of Object, Int32)(Convert.ToInt64(i), j)
        End Function

        Public Overrides Function run() As Boolean
            Return string_compare() AndAlso
                   int_compare() AndAlso
                   comparable_compare() AndAlso
                   comparable_class_compare() AndAlso
                   comparable_struct_compare() AndAlso
                   nullable_compare() AndAlso
                   compare_as_object() AndAlso
                   compare_as_object2()
        End Function
    End Class

    Private Class not_comparable_case
        Inherits compare_case

        Public Overrides Function run() As Boolean
            Return not_comparable_compare()
        End Function
    End Class

    Private Class comparer_defined_case
        Inherits [case]

        Private Class C1
        End Class

        Private Class C2
        End Class

        Private Shared ReadOnly result As Int32

        Shared Sub New()
            result = rnd_int()
            comparer.register(Function(i As C1, j As C2) As Int32
                                  assertion.is_not_null(i)
                                  assertion.is_not_null(j)
                                  Return result
                              End Function)
        End Sub

        Public Overrides Function run() As Boolean
            Dim o As Int32 = 0
            assertion.is_true(compare(Of C1, C2)(Nothing, New C2(), o))
            assertion.equal(o, -1)
            assertion.is_true(compare(New C1(), New C2(), o))
            assertion.equal(o, result)
            assertion.is_true(compare(Of C1, C2)(New C1(), Nothing, o))
            assertion.equal(o, 1)
            Return True
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class comparer_registration_test
    Private Class base_item
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Class derived_item
        Inherits base_item

        Public Sub New(ByVal v As Int32)
            MyBase.New(v)
        End Sub
    End Class

    <attributes.test>
    Private Shared Sub derived_base_and_min_int32_reverse()
        comparer(Of derived_item, base_item).register(
            Function(ByVal i As derived_item, ByVal j As base_item) As Int32
                If i.v = min_int32 Then
                    Return min_int32
                End If
                Return i.v.CompareTo(j.v)
            End Function)
        Try
            assertion.is_true(comparer(Of derived_item, base_item).defined())
            assertion.is_true(comparer(Of base_item, derived_item).defined())
            assertion.is_true(type_comparer.defined(GetType(derived_item), GetType(base_item)))
            assertion.is_true(type_comparer.defined(GetType(base_item), GetType(derived_item)))

            assertion.equal(compare(New derived_item(1), New base_item(2)), -1)
            assertion.equal(compare(New base_item(2), New derived_item(1)), 1)
            assertion.equal(compare(New derived_item(3), New base_item(3)), 0)
            assertion.equal(compare(New base_item(3), New derived_item(3)), 0)
            assertion.equal(compare(New derived_item(min_int32), New base_item(0)), min_int32)
            assertion.equal(compare(New base_item(0), New derived_item(min_int32)), max_int32)
        Finally
            comparer(Of derived_item, base_item).unregister()
        End Try
        assertion.is_false(comparer(Of derived_item, base_item).defined())
        assertion.is_false(comparer(Of base_item, derived_item).defined())
        assertion.is_false(type_comparer.defined(GetType(derived_item), GetType(base_item)))
        assertion.is_false(type_comparer.defined(GetType(base_item), GetType(derived_item)))
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class nullable_object_compare_test
    <attributes.test>
    Private Shared Sub nullable_vs_object_uses_type_comparer()
        Dim n100 As Int32? = 100
        Dim n200 As Int32? = 200
        Dim nnull As Int32? = Nothing
        assertion.equal(compare(n100, CObj(100L)), 0)
        assertion.less(compare(n100, CObj(200L)), 0)
        assertion.more(compare(n200, CObj(100L)), 0)
        assertion.equal(compare(CObj(100L), n100), 0)
        assertion.equal(compare(Of Object, Int32?)(CObj(100L), n100), 0)
        assertion.more(compare(Of Object, Int32?)(CObj(200L), n100), 0)
        assertion.equal(compare(n100, CObj(100)), 0)
        assertion.equal(compare(n100, n100), 0)
        assertion.less(compare(n100, n200), 0)
        assertion.less(compare(nnull, CObj(100L)), 0)
        assertion.more(compare(CObj(100L), nnull), 0)
        assertion.more(compare(Of Object, Int32?)(CObj(100L), nnull), 0)
        assertion.equal(compare(nnull, CType(Nothing, Object)), 0)
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class runtime_compare_test
    Private Class rc_a
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Class rc_b
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <attributes.test>
    Private Shared Sub runtime_compare_uses_type_comparer()
        assertion.equal(runtime_compare(CObj(1), CObj(1L)), 0)
        assertion.less(runtime_compare(CObj(1L), CObj(2)), 0)
        assertion.more(runtime_compare(CObj(2), CObj(1L)), 0)

        comparer(Of rc_a, rc_b).register(Function(ByVal i As rc_a, ByVal j As rc_b) As Int32
                                             Return i.v.CompareTo(j.v)
                                         End Function)
        Try
            assertion.equal(runtime_compare(CObj(New rc_a(3)), CObj(New rc_b(5))), -1)
            assertion.equal(runtime_compare(CObj(New rc_b(5)), CObj(New rc_a(3))), 1)
            assertion.equal(runtime_compare(CObj(New rc_a(4)), CObj(New rc_b(4))), 0)
        Finally
            comparer(Of rc_a, rc_b).unregister()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class match_any_compare_test
    <attributes.test>
    Private Shared Sub handles_self_null_and_unrelated_objects()
        Dim m As match_any = match_any.instance
        assertion.equal(m.CompareTo(m), 0)
        assertion.more(m.CompareTo(CType(Nothing, match_any)), 0)
        assertion.equal(m.CompareTo(CType(m, Object)), 0)
        assertion.more(m.CompareTo(CType(Nothing, Object)), 0)
        assertion.more(m.CompareTo(CObj("abc")), 0)

        assertion.is_true(m.Equals(m))
        assertion.is_false(m.Equals(CType(Nothing, match_any)))
        assertion.is_true(m.Equals(CType(m, Object)))
        assertion.is_false(m.Equals(CType(Nothing, Object)))
        assertion.is_false(m.Equals(CObj("abc")))

        assertion.equal(compare(m, m), 0)
        assertion.more(compare(m, CType(Nothing, match_any)), 0)
        assertion.less(compare(CType(Nothing, match_any), m), 0)
        assertion.more(compare(m, CType(Nothing, Object)), 0)
        assertion.is_true(equal(m, m))
        assertion.is_false(equal(m, CType(Nothing, match_any)))
        assertion.is_false(equal(m, CType(Nothing, Object)))
        assertion.is_false(equal(m, CObj("abc")))
    End Sub

    Private NotInheritable Class plain_object
    End Class

    <attributes.test>
    Private Shared Sub failing_compare_preserves_nonzero_output_without_logs_and_match_any_is_symmetric()
        Dim m As match_any = match_any.instance
        Dim log As String = error_event.capture_log(
            error_type.exclamation,
            Sub()
                Dim o As Int32 = 42
                assertion.is_false(compare(Of Object, Object)(New plain_object(), New plain_object(), o))
                assertion.equal(o, 42)
                assertion.is_false(compare(Of Int32, Object)(1, "abc", o))
                assertion.equal(o, 42)
                assertion.is_false(compare(Of String, Object)("a", 1, o))
                assertion.equal(o, 42)
                assertion.is_false(compare(Of Int32?, Int64)(New Int32?(1), 2L, o))
                assertion.equal(o, 42)

                assertion.less(compare("abc", m), 0)
                assertion.more(compare(m, "abc"), 0)
                assertion.less(compare(1, m), 0)
                assertion.more(compare(m, 1), 0)
                assertion.less(compare(New Int32?(1), m), 0)
                assertion.more(compare(m, New Int32?(1)), 0)
                assertion.less(compare(Of Object, Object)(CObj("abc"), CObj(m)), 0)
                assertion.more(compare(Of Object, Object)(CObj(m), CObj("abc")), 0)
                assertion.less(compare(Of Int32, Object)(1, CObj(m)), 0)
                assertion.more(compare(Of Object, Int32)(CObj(m), 1), 0)
            End Sub)
        assertion.equal(log, "")
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class nullable_and_enum_compare_test
    Private NotInheritable Class not_comparable_other
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private Structure comparable_only_struct
        Implements IComparable(Of comparable_only_struct), IComparable(Of not_comparable_other)

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function CompareTo(ByVal other As comparable_only_struct) As Int32 _
            Implements IComparable(Of comparable_only_struct).CompareTo
            Return v.CompareTo(other.v)
        End Function

        Public Function CompareTo(ByVal other As not_comparable_other) As Int32 _
            Implements IComparable(Of not_comparable_other).CompareTo
            Return v.CompareTo(other.v)
        End Function
    End Structure

    Private Structure icomp_only_struct
        Implements IComparable

        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Function CompareTo(ByVal obj As Object) As Int32 Implements IComparable.CompareTo
            If obj Is Nothing Then
                Return 1
            End If
            Return v.CompareTo(direct_cast(Of icomp_only_struct)(obj).v)
        End Function
    End Structure

    Private Structure plain_struct
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Structure

    <attributes.test>
    Private Shared Sub nullable_structs_and_enums_compare_without_exclamation_logs()
        Dim log As String = error_event.capture_log(
            error_type.exclamation,
            Sub()
                Dim cs1 As comparable_only_struct? = New comparable_only_struct(1)
                Dim cs2 As comparable_only_struct? = New comparable_only_struct(2)
                Dim cs_null As comparable_only_struct? = Nothing
                Dim nc As New not_comparable_other(2)
                assertion.less(compare(cs1, cs2), 0)
                assertion.equal(compare(cs1, New comparable_only_struct?(New comparable_only_struct(1))), 0)
                assertion.less(compare(cs_null, cs1), 0)
                assertion.less(compare(cs1, nc), 0)
                assertion.more(compare(nc, cs1), 0)
                assertion.equal(compare(cs2, nc), 0)
                assertion.equal(compare(nc, cs2), 0)

                Dim d_mon As DayOfWeek? = DayOfWeek.Monday
                Dim d_tue As DayOfWeek? = DayOfWeek.Tuesday
                Dim d_null As DayOfWeek? = Nothing
                assertion.less(compare(d_mon, DayOfWeek.Tuesday), 0)
                assertion.more(compare(DayOfWeek.Tuesday, d_mon), 0)
                assertion.equal(compare(d_mon, DayOfWeek.Monday), 0)
                assertion.less(compare(d_mon, d_tue), 0)
                assertion.less(compare(d_null, d_mon), 0)
                assertion.less(compare(d_mon, CObj(DayOfWeek.Tuesday)), 0)
                assertion.more(compare(Of Object, DayOfWeek?)(CObj(DayOfWeek.Tuesday), d_mon), 0)
                assertion.less(compare(d_mon, CObj(match_any.instance)), 0)
                assertion.more(compare(Of Object, DayOfWeek?)(CObj(match_any.instance), d_mon), 0)
                assertion.less(compare(DayOfWeek.Monday, match_any.instance), 0)
                assertion.more(compare(match_any.instance, DayOfWeek.Monday), 0)

                Dim o As Int32 = 17
                assertion.is_false(compare(d_mon, ConsoleColor.Red, o))
                assertion.equal(o, 17)
                assertion.is_false(compare(d_mon, CObj(ConsoleColor.Red), o))
                assertion.equal(o, 17)
                assertion.is_false(compare(Of Object, DayOfWeek?)(CObj(ConsoleColor.Red), d_mon, o))
                assertion.equal(o, 17)
                assertion.is_false(compare(DayOfWeek.Monday, ConsoleColor.Red, o))
                assertion.equal(o, 17)
                assertion.is_false(equal(DayOfWeek.Monday, ConsoleColor.Red))
                assertion.is_false(equal(d_mon, ConsoleColor.Red))

                Dim ic1 As icomp_only_struct? = New icomp_only_struct(3)
                Dim ic2 As icomp_only_struct? = New icomp_only_struct(5)
                assertion.less(compare(ic1, New icomp_only_struct(5)), 0)
                assertion.more(compare(New icomp_only_struct(5), ic1), 0)
                assertion.less(compare(ic1, ic2), 0)
                assertion.equal(compare(ic2, New icomp_only_struct(5)), 0)

                Dim ps1 As plain_struct? = New plain_struct(1)
                Dim ps2 As plain_struct? = New plain_struct(2)
                assertion.is_false(compare(ps1, New plain_struct(2), o))
                assertion.equal(o, 17)
                assertion.is_false(compare(New plain_struct(1), ps2, o))
                assertion.equal(o, 17)
                assertion.is_false(compare(ps1, ps2, o))
                assertion.equal(o, 17)
                assertion.is_true(equal(ps1, New plain_struct?(New plain_struct(1))))
                assertion.is_false(equal(ps1, ps2))
                assertion.is_false(comparable(Of plain_struct?, plain_struct?)())
                assertion.is_false(comparable(Of Int32?, Int64)())
                assertion.is_false(comparable(Of DayOfWeek?, ConsoleColor)())
            End Sub)
        assertion.equal(log, "")
    End Sub

    Private Structure lazy_cmp_struct
        Public id As Int32
        Public data() As Byte

        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cmp_struct, ByVal j As lazy_cmp_struct) As Int32
                                  Dim c As Int32 = compare(i.id, j.id)
                                  Return If(c <> 0, c, compare(i.data, j.data))
                              End Function)
        End Sub
    End Structure

    Private Structure lazy_cmp_direct_struct
        Public v As Int32

        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cmp_direct_struct, ByVal j As lazy_cmp_direct_struct) As Int32
                                  Return compare(i.v, j.v)
                              End Function)
        End Sub
    End Structure

    Private NotInheritable Class lazy_cmp_defined_class
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cmp_defined_class, ByVal j As lazy_cmp_defined_class) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_cmp_ref_class
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cmp_ref_class, ByVal j As lazy_cmp_ref_class) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_cmp_comparable_class
        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cmp_comparable_class, ByVal j As lazy_cmp_comparable_class) As Int32
                                  Return 0
                              End Function)
        End Sub
    End Class

    Private NotInheritable Class lazy_cmp_left
        Public ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    Private NotInheritable Class lazy_cmp_right
        Public ReadOnly v As Int32

        Shared Sub New()
            comparer.register(Function(ByVal i As lazy_cmp_left, ByVal j As lazy_cmp_right) As Int32
                                  Return compare(i.v, j.v)
                              End Function)
        End Sub

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub
    End Class

    <attributes.test>
    Private Shared Sub lazy_comparer_initializes_uninitialized_structs_and_classes()
        Dim s1 As lazy_cmp_struct
        s1.id = 1
        s1.data = New Byte() {1, 2}
        Dim s2 As lazy_cmp_struct
        s2.id = 1
        s2.data = New Byte() {1, 2}
        Dim s3 As lazy_cmp_struct
        s3.id = 1
        s3.data = New Byte() {1, 3}
        assertion.equal(compare(s1, s2), 0)
        assertion.less(compare(s1, s3), 0)
        assertion.more(compare(s3, s1), 0)

        Dim d1 As lazy_cmp_direct_struct
        d1.v = 4
        Dim d2 As lazy_cmp_direct_struct
        d2.v = 9
        assertion.less(comparer(Of lazy_cmp_direct_struct, lazy_cmp_direct_struct).compare(d1, d2), 0)

        assertion.is_true(comparer(Of lazy_cmp_defined_class, lazy_cmp_defined_class).defined())
        assertion.is_not_null(comparer(Of lazy_cmp_ref_class, lazy_cmp_ref_class).ref())
        assertion.is_true(comparable(Of lazy_cmp_comparable_class, lazy_cmp_comparable_class)())

        assertion.is_true(comparable(Of lazy_cmp_left, lazy_cmp_right)())
        assertion.is_true(comparer(Of lazy_cmp_left, lazy_cmp_right).defined())
        assertion.is_true(comparer(Of lazy_cmp_right, lazy_cmp_left).defined())
        assertion.is_not_null(comparer(Of lazy_cmp_left, lazy_cmp_right).ref())
        assertion.less(compare(New lazy_cmp_left(1), New lazy_cmp_right(2)), 0)
        assertion.more(compare(New lazy_cmp_right(2), New lazy_cmp_left(1)), 0)
    End Sub

    Private Sub New()
    End Sub
End Class
