
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_udec_fractional_str_test
    <test>
    <repeat(100)>
    Private Shared Sub run()
        Dim d As big_udec = big_udec.random()
        Dim i As Byte = 2
        While big_udec.support_base(i)
            Dim o As big_udec = Nothing
            assertion.is_true(big_udec.parse_fraction(d.fractional_str(i), o, i))
            assertion.equal(d, o)
            i += byte_1
        End While
    End Sub

    <test>
    Private Shared Sub parse_fraction_without_spaces()
        Dim o As big_udec = Nothing
        assertion.is_true(big_udec.parse_fraction("1/2", o))
        assertion.equal(o, big_udec.fraction(1, 2))
        assertion.is_true(big_udec.parse_fraction("12/5", o))
        assertion.equal(o, big_udec.fraction(12, 5))
        assertion.is_true(big_udec.parse_fraction("12 / 5", o))
        assertion.equal(o, big_udec.fraction(12, 5))
    End Sub

    <test>
    Private Shared Sub unsupported_bases_return_nothing()
        Dim values() As big_udec = {New big_udec(), New big_udec(7), big_udec.fraction(3, 5)}
        For Each b As Byte In New Byte() {CByte(0), CByte(1), CByte(63), CByte(255)}
            For Each v As big_udec In values
                assertion.is_null(v.fractional_str(b))
            Next
        Next

        assertion.equal((New big_udec(7)).fractional_str(10), "7 / 1")
        assertion.equal(big_udec.fraction(3, 5).fractional_str(10), "3 / 5")
        assertion.equal(big_udec.fraction(3, 5).fractional_str(2), "11 / 101")
        For Each b As Byte In New Byte() {CByte(2), CByte(10), CByte(16), CByte(36), CByte(62)}
            For Each v As big_udec In values
                Dim parsed As big_udec = Nothing
                assertion.is_true(big_udec.parse_fraction(v.fractional_str(b), parsed, b))
                assertion.equal(parsed, v)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
