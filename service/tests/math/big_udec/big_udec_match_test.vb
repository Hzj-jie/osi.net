
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math
Imports constants = osi.service.resources.math

<command_line_specified>
<test>
Public NotInheritable Class big_udec_match_test
    Private Shared Sub match_digits(ByVal i As UInt32)
        raise_error(error_type.warning, "Match first ", i, " digits")
    End Sub

    Private Shared Sub match_more_digits(ByVal i As UInt32)
        raise_error(error_type.warning, "Match more than first ", i, " digits")
    End Sub

    <test>
    Private Shared Sub pi_fractional_str()
        Dim pi As String = constants.pi_10m()
        Dim r As UInt32 = big_udec.parse_fraction(IO.File.ReadAllText("pi.txt")).str_match(pi)
        If r < pi.strlen() Then
            match_digits(r)
        Else
            match_more_digits(pi.strlen())
        End If
    End Sub

    <test>
    Private Shared Sub e_fractional_str()
        Dim e As String = constants.e_2m()
        Dim r As UInt32 = big_udec.parse_fraction(IO.File.ReadAllText("e.txt")).str_match(e)
        If r < e.strlen() Then
            match_digits(r)
        Else
            match_more_digits(e.strlen())
        End If
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class big_udec_str_match_test
    <test>
    Private Shared Sub handles_unsupported_base_empty_and_partial_prefixes()
        Dim v As big_udec = big_udec.parse("123.45")
        For Each bad_base As Byte In {CByte(0), CByte(1), CByte(37)}
            assertion.equal(v.str_match(".5", bad_base), uint32_0, bad_base)
            assertion.equal(v.str_match(".", bad_base), uint32_0, bad_base)
            assertion.equal(v.str_match("1.5", bad_base), uint32_0, bad_base)
        Next

        assertion.equal(v.str_match(Nothing), uint32_0)
        assertion.equal(v.str_match(""), uint32_0)

        assertion.equal(v.str_match("999"), uint32_0)
        assertion.equal(v.str_match("12"), 2UI)
        assertion.equal(v.str_match("124.45"), 2UI)
        assertion.equal(v.str_match("123"), 3UI)
        assertion.equal(v.str_match("123."), 4UI)
        assertion.equal(v.str_match("123.4"), 5UI)
        assertion.equal(v.str_match("123.45"), 6UI)
        assertion.equal(v.str_match("123.46"), 5UI)
        assertion.equal(v.str_match("123.4500"), 8UI)

        assertion.equal(big_udec.fraction(1, 3).str_match("0.33334"), 6UI)

        Dim hex As big_udec = big_udec.parse("255.5")
        assertion.equal(hex.str_match("FF.8", 16), 4UI)
        assertion.equal(hex.str_match("FA.8", 16), 1UI)
    End Sub

    Private Sub New()
    End Sub
End Class
