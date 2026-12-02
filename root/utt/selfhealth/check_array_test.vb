
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class check_array_test
    Private NotInheritable Class noop_is_true
        Inherits __void(Of Boolean, Object())

        Public Overrides Sub at(ByRef v As Boolean, ByRef msg() As Object)
        End Sub
    End Class

    Private NotInheritable Class silent_check
        Inherits check(Of noop_is_true)

        Private Sub New()
        End Sub
    End Class

    Private NotInheritable Class silent_checks
        Inherits checks(Of noop_is_true)

        Private Sub New()
        End Sub
    End Class

    Private NotInheritable Class eq_only
        Implements IEquatable(Of eq_only)

        Private ReadOnly v As Int32

        Public Sub New(ByVal v As Int32)
            Me.v = v
        End Sub

        Public Overloads Function Equals(ByVal other As eq_only) As Boolean Implements IEquatable(Of eq_only).Equals
            Return Not other Is Nothing AndAlso v = other.v
        End Function

        Public Overrides Function Equals(ByVal obj As Object) As Boolean
            Return Equals(TryCast(obj, eq_only))
        End Function

        Public Overrides Function GetHashCode() As Int32
            Return v
        End Function
    End Class

    <test>
    Private Shared Sub array_equal_and_not_equal_agree_on_equals_only_type()
        Dim a() As eq_only = {New eq_only(1), New eq_only(2)}
        Dim b() As eq_only = {New eq_only(1), New eq_only(2)}
        Dim c() As eq_only = {New eq_only(1), New eq_only(3)}
        Dim d() As eq_only = {New eq_only(1)}

        assertion.is_true(silent_check.array_equal(a, b))
        assertion.is_false(silent_check.array_not_equal(a, b))
        assertion.array_equal(a, b)

        assertion.is_false(silent_check.array_equal(a, c))
        assertion.is_true(silent_check.array_not_equal(a, c))
        assertion.array_not_equal(a, c)

        assertion.is_false(silent_check.array_equal(a, d))
        assertion.is_true(silent_check.array_not_equal(a, d))
    End Sub

    <test>
    Private Shared Sub near_match_rejects_nan_and_infinity_diffs()
        assertion.is_true(silent_check.near_match(1.0, 1.0005))
        assertion.is_true(silent_check.near_match(1.0, 1.05, 0.1))
        assertion.near_match(1.0, 1.0005)

        assertion.is_false(silent_check.near_match(1.0, 1.0, 0.0))
        assertion.is_false(silent_check.near_match(1.0, 1.002))
        assertion.is_false(silent_check.near_match(1.0, 1.0, -0.1))
        assertion.is_false(silent_check.near_match(Double.NaN, 1.0))
        assertion.is_false(silent_check.near_match(1.0, Double.NaN))
        assertion.is_false(silent_check.near_match(Double.NaN, Double.NaN))
        assertion.is_false(silent_check.near_match(1.0, 1.0, Double.NaN))
        assertion.is_false(silent_check.near_match(Double.PositiveInfinity, Double.PositiveInfinity))
        assertion.is_false(silent_check.near_match(Double.NegativeInfinity, Double.NegativeInfinity))
        assertion.is_false(silent_check.near_match(Double.PositiveInfinity, Double.NegativeInfinity))
    End Sub

    <test>
    Private Shared Sub string_starts_with_handles_null_expected()
        assertion.is_true(silent_checks.of("hello").starts_with("he"))
        assertion.is_true(silent_checks.of("hello").starts_with(""))
        assertion.is_false(silent_checks.of("hello").starts_with("lo"))
        assertion.is_false(silent_checks.of("hello").starts_with(Nothing))
        assertion.is_false(silent_checks.of(CType(Nothing, String)).starts_with("he"))
        assertion.is_false(silent_checks.of(CType(Nothing, String)).starts_with(Nothing))
    End Sub

    <test>
    Private Shared Sub string_starts_with_uses_ordinal_comparison()
        assertion.is_false(silent_checks.of("$" + ChrW(&HAD) + "(a)").starts_with("$("))
        assertion.is_false(silent_checks.of("$" + ChrW(0) + "(a)").starts_with("$("))
        assertion.is_true(silent_checks.of("$(a)").starts_with("$("))
    End Sub

    <test>
    Private Shared Sub str_contains_and_not_contains_handle_empty_and_null()
        assertion.is_true(silent_check.str_contains("abc", New String() {}))
        assertion.is_true(silent_checks.of("abc").contains())
        assertion.is_true(silent_check.str_not_contains("abc", New String() {}))
        assertion.is_true(silent_checks.of("abc").not_contains())

        assertion.is_false(silent_check.str_contains(Nothing, New String() {}))
        assertion.is_false(silent_checks.of(CType(Nothing, String)).contains())
        assertion.is_false(silent_check.str_not_contains(Nothing, New String() {}))
        assertion.is_false(silent_checks.of(CType(Nothing, String)).not_contains())

        assertion.is_false(silent_check.str_contains("abc", DirectCast(Nothing, String())))
        assertion.is_false(silent_check.str_not_contains("abc", DirectCast(Nothing, String())))

        assertion.is_true(silent_check.str_contains("abcdef", New String() {"ab", "ef"}))
        assertion.is_false(silent_check.str_contains("abcdef", New String() {"ab", "zz"}))
        assertion.is_true(silent_check.str_not_contains("abcdef", New String() {"xx", "yy"}))
        assertion.is_false(silent_check.str_not_contains("abcdef", New String() {"xx", "cd"}))
    End Sub

    <test>
    Private Shared Sub vector_equal_and_not_equal_distinguish_null_from_empty()
        Dim null_v As vector(Of Int32) = Nothing
        Dim empty_a As New vector(Of Int32)()
        Dim empty_b As New vector(Of Int32)()
        Dim a As vector(Of Int32) = vector.emplace_of(1, 2)
        Dim b As vector(Of Int32) = vector.emplace_of(1, 2)
        Dim c As vector(Of Int32) = vector.emplace_of(1, 3)

        assertion.is_true(silent_checks.of(null_v).equal(null_v))
        assertion.is_false(silent_checks.of(null_v).not_equal(null_v))

        assertion.is_false(silent_checks.of(empty_a).equal(null_v))
        assertion.is_true(silent_checks.of(empty_a).not_equal(null_v))
        assertion.is_false(silent_checks.of(null_v).equal(empty_a))
        assertion.is_true(silent_checks.of(null_v).not_equal(empty_a))

        assertion.is_true(silent_checks.of(empty_a).equal(empty_b))
        assertion.is_false(silent_checks.of(empty_a).not_equal(empty_b))

        assertion.is_true(silent_checks.of(a).equal(b))
        assertion.is_false(silent_checks.of(a).not_equal(b))

        assertion.is_false(silent_checks.of(a).equal(c))
        assertion.is_true(silent_checks.of(a).not_equal(c))
    End Sub

    Private Sub New()
    End Sub
End Class
