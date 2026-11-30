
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

    Private Sub New()
    End Sub
End Class
