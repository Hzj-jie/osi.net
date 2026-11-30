
Option Explicit On
Option Infer Off
Option Strict On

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

    Private Sub New()
    End Sub
End Class
