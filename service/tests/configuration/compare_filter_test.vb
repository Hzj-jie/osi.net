
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.configuration

<test>
Public NotInheritable Class compare_filter_test
    <test>
    Private Shared Sub parses_all_operators_and_rejects_invalid_filter()
        Dim ge As New compare_filter(Of Int32)(">=5")
        assertion.is_false(ge.match("4"))
        assertion.is_true(ge.match("5"))
        assertion.is_true(ge.match("6"))

        Dim gt As New compare_filter(Of Int32)(">5")
        assertion.is_false(gt.match("5"))
        assertion.is_true(gt.match("6"))

        Dim le As New compare_filter(Of Int32)("<=5")
        assertion.is_true(le.match("4"))
        assertion.is_true(le.match("5"))
        assertion.is_false(le.match("6"))

        Dim lt As New compare_filter(Of Int32)("<5")
        assertion.is_true(lt.match("4"))
        assertion.is_false(lt.match("5"))

        Dim eq1 As New compare_filter(Of Int32)("=5")
        assertion.is_true(eq1.match("5"))
        assertion.is_false(eq1.match("4"))

        Dim eq2 As New compare_filter(Of Int32)("5")
        assertion.is_true(eq2.match("5"))
        assertion.is_false(eq2.match("4"))

        Dim invalid As New compare_filter(Of Int32)("not-a-number")
        assertion.is_false(invalid.match("-1"))
        assertion.is_false(invalid.match("0"))
        assertion.is_false(invalid.match("1"))
    End Sub

    <test>
    Private Shared Sub interval_filter_handles_negative_bounds_and_rejects_invalid()
        Dim f1 As New interval_filter(Of Int32)("[-10, 5]")
        assertion.is_false(f1.match("-11"))
        assertion.is_true(f1.match("-10"))
        assertion.is_true(f1.match("0"))
        assertion.is_true(f1.match("5"))
        assertion.is_false(f1.match("6"))

        Dim f2 As New interval_filter(Of Int32)("(-10, -5)")
        assertion.is_false(f2.match("-10"))
        assertion.is_true(f2.match("-9"))
        assertion.is_true(f2.match("-6"))
        assertion.is_false(f2.match("-5"))

        Dim f3 As New interval_filter(Of Int32)("[1, -5]")
        assertion.is_false(f3.match("-5"))
        assertion.is_false(f3.match("0"))
        assertion.is_false(f3.match("1"))
        assertion.is_false(f3.match("3"))

        Dim f4 As New interval_filter(Of Int32)("-10,5")
        assertion.is_false(f4.match("-10"))
        assertion.is_true(f4.match("-9"))
        assertion.is_true(f4.match("4"))
        assertion.is_false(f4.match("5"))

        Dim f5 As New interval_filter(Of Int32)("-10-5")
        assertion.is_false(f5.match("-10"))
        assertion.is_true(f5.match("0"))
        assertion.is_false(f5.match("5"))

        Dim f6 As New interval_filter(Of Int32)("[-10--5]")
        assertion.is_false(f6.match("-11"))
        assertion.is_true(f6.match("-10"))
        assertion.is_true(f6.match("-5"))
        assertion.is_false(f6.match("-4"))

        Dim f7 As New interval_filter(Of Int32)("-10 - -5")
        assertion.is_false(f7.match("-10"))
        assertion.is_true(f7.match("-7"))
        assertion.is_false(f7.match("-5"))

        Dim fd As New interval_filter(Of Double)("0-0.4999999")
        assertion.is_false(fd.match("0"))
        assertion.is_true(fd.match("0.25"))
        assertion.is_false(fd.match("0.4999999"))

        Dim fd_neg As New interval_filter(Of Double)("[-1.5, -0.5)")
        assertion.is_true(fd_neg.match("-1.5"))
        assertion.is_true(fd_neg.match("-1.0"))
        assertion.is_false(fd_neg.match("-0.5"))

        For Each bad As String In {"1-2-3", "[1, 2, 3]", "-10", "[-]", "[1,]", "[,1]"}
            Dim inv As New interval_filter(Of Int32)(bad)
            assertion.is_false(inv.match("0"), bad)
            assertion.is_false(inv.match("1"), bad)
            assertion.is_false(inv.match("2"), bad)
            assertion.is_false(inv.match("-10"), bad)
        Next
    End Sub

    <test>
    Private Shared Sub compare_and_interval_filters_support_int64_bounds()
        Dim gt As New compare_filter(Of Int64)(">4294967296")
        assertion.is_false(gt.match("4294967296"))
        assertion.is_true(gt.match("4294967297"))
        assertion.is_true(gt.match("8589934592"))

        Dim ge As New compare_filter(Of Int64)(">=8589934592")
        assertion.is_false(ge.match("8589934591"))
        assertion.is_true(ge.match("8589934592"))
        assertion.is_true(ge.match("8589934593"))

        Dim eq As New cast_filter(Of Int64)("4294967296")
        assertion.is_true(eq.match("4294967296"))
        assertion.is_false(eq.match("4294967295"))

        Dim iv As New interval_filter(Of Int64)("[2147483648, 8589934592]")
        assertion.is_false(iv.match("2147483647"))
        assertion.is_true(iv.match("2147483648"))
        assertion.is_true(iv.match("4294967296"))
        assertion.is_true(iv.match("8589934592"))
        assertion.is_false(iv.match("8589934593"))
    End Sub

    <test>
    Private Shared Sub string_compare_filter_rejects_bare_operators_and_matches_operands()
        For Each bad As String In {">", ">=", "<", "<=", "=", "", Nothing}
            Dim f As New compare_filter(Of String)(bad)
            assertion.is_false(f.match(""), bad)
            assertion.is_false(f.match("a"), bad)
            assertion.is_false(f.match("A"), bad)
            assertion.is_false(f.match(Nothing), bad)
        Next

        Dim gt As New compare_filter(Of String)(">b")
        assertion.is_false(gt.match("a"))
        assertion.is_false(gt.match("b"))
        assertion.is_true(gt.match("c"))

        Dim ge As New compare_filter(Of String)(">=b")
        assertion.is_false(ge.match("a"))
        assertion.is_true(ge.match("b"))
        assertion.is_true(ge.match("c"))

        Dim lt As New compare_filter(Of String)("<b")
        assertion.is_true(lt.match("a"))
        assertion.is_false(lt.match("b"))
        assertion.is_false(lt.match("c"))

        Dim le As New compare_filter(Of String)("<=b")
        assertion.is_true(le.match("a"))
        assertion.is_true(le.match("b"))
        assertion.is_false(le.match("c"))

        Dim eq1 As New compare_filter(Of String)("=b")
        assertion.is_false(eq1.match("a"))
        assertion.is_true(eq1.match("b"))
        assertion.is_false(eq1.match("c"))

        Dim eq2 As New compare_filter(Of String)("b")
        assertion.is_false(eq2.match("a"))
        assertion.is_true(eq2.match("b"))
        assertion.is_false(eq2.match("c"))
    End Sub

    Private Sub New()
    End Sub
End Class
