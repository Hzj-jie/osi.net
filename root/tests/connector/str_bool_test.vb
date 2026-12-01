
Imports osi.root.connector
Imports osi.root.utt

Public Class str_bool_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.is_true("true".true())
        assertion.is_true("   tRuE     ".true())
        assertion.is_true("1".true())
        assertion.is_true(" 1   ".true())
        assertion.is_true("                        yes ".true())
        assertion.is_false("  10".true())
        assertion.is_false(DirectCast(Nothing, String).true())
        assertion.is_false("     no ".true())
        assertion.is_false("no".true())
        assertion.is_true("banana".false())
        assertion.is_true("  10".false())
        assertion.is_false("yes".false())

        Dim true_inputs() As String = {"true", "TRUE", "   tRuE  ", "1", " 1 ", "yes", " YeS "}
        For Each s As String In true_inputs
            Dim o As Boolean = False
            assertion.is_true(str_bool(s, o))
            assertion.is_true(o)
        Next

        Dim false_inputs() As String = {"false", "FALSE", "   FaLsE  ", "0", " 0 ", "no", " No "}
        For Each s As String In false_inputs
            Dim o As Boolean = True
            assertion.is_true(str_bool(s, o))
            assertion.is_false(o)
        Next

        Dim invalid_inputs() As String = {"10", "  10", "banana", "true1", "yesno", "", "   ", Nothing}
        For Each s As String In invalid_inputs
            Dim keep_true As Boolean = True
            assertion.is_false(str_bool(s, keep_true))
            assertion.is_true(keep_true)

            Dim keep_false As Boolean = False
            assertion.is_false(str_bool(s, keep_false))
            assertion.is_false(keep_false)
        Next
        Return True
    End Function
End Class
