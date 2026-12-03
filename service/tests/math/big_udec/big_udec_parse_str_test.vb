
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

    <test>
    Private Shared Sub rnd_support_str_and_unsupport_char_are_valid()
        For Each length As UInt32 In {0UI, 1UI, 2UI, 10UI}
            For i As Int32 = 0 To 63
                Dim us As String = big_udec.rnd_support_str(length)
                assertion.equal(strlen(us), length, us)
                Dim uo As big_udec = Nothing
                assertion.is_true(big_udec.parse(us, uo), us)

                Dim ds As String = big_dec.rnd_support_str(length)
                assertion.equal(strlen(ds), length, ds)
                Dim d_out As big_dec = Nothing
                assertion.is_true(big_dec.parse(ds, d_out), ds)
            Next
        Next

        Dim b As Byte = 2
        While big_udec.support_base(b)
            For Each length As UInt32 In {0UI, 1UI, 2UI, 6UI}
                Dim us As String = big_udec.rnd_support_str(length, b)
                assertion.equal(strlen(us), length, us)
                Dim uo As big_udec = Nothing
                assertion.is_true(big_udec.parse(us, uo, b), us)
            Next
            b += byte_1
        End While

        For Each check_base As Byte In {CByte(2), CByte(10), CByte(16), CByte(36)}
            For i As Int32 = 0 To 1023
                assertion.not_equal(big_udec.rnd_unsupport_str_char(check_base), character.dot)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
