
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_udec_parse_str_test
    <test>
    <repeat(100)>
    Private Shared Sub run()
        Dim u As big_udec = big_udec.random()
        Dim i As Byte = 2
        While big_udec.support_base(i)
            Dim o As big_udec = Nothing
            assertion.is_true(big_udec.parse(u.as_str().with_str_base(i).increase_upure_length(CUInt(5)), o, i))
            assertion.equal(u.str(i), o.str(i))
            i += byte_1
        End While
    End Sub

    <test>
    Private Shared Sub parse_whitespace_returns_zero()
        Dim o As big_udec = Nothing
        assertion.is_true(big_udec.parse("   ", o))
        assertion.is_true(o.is_zero())
        assertion.is_true(big_udec.parse_fraction("   ", o))
        assertion.is_true(o.is_zero())
    End Sub

    <test>
    Private Shared Sub parse_rejects_whitespace_after_dot_and_preserves_output()
        Dim sentinel As big_udec = big_udec.fraction(3, 4)
        Dim o As big_udec = sentinel
        For Each bad As String In {". 5", ".   5", strcat(".", character.tab, "5"), "1. 5", ".", "1."}
            assertion.is_false(big_udec.parse(bad, o), bad)
            assertion.reference_equal(o, sentinel, bad)
            assertion.equal(o, big_udec.fraction(3, 4), bad)
        Next

        assertion.is_true(big_udec.parse(".5", o))
        assertion.equal(o.str(), "0.5")
        assertion.is_true(big_udec.parse(" .5 ", o))
        assertion.equal(o.str(), "0.5")
    End Sub

    Private Sub New()
    End Sub
End Class
