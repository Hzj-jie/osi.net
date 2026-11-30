
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_udec_test
    <test>
    Private Shared Sub copy_constructor_and_big_dec_add()
        Dim src As big_udec = big_udec.fraction(3, 4)
        Dim copy As New big_udec(src)
        assertion.equal(copy, src)
        copy.add(big_udec.one())
        assertion.equal(src, big_udec.fraction(3, 4))
        assertion.equal(copy, big_udec.fraction(7, 4))

        Dim a As New big_dec(2)
        a.add(New big_dec(-5))
        assertion.equal(a.str(), "-3")
    End Sub

    <test>
    Private Shared Sub sub_from_zero_does_not_mutate_rhs()
        Dim z As big_udec = big_udec.zero()
        Dim rhs As big_udec = big_udec.fraction(7, 3)
        Dim overflow As Boolean = False
        z.sub(rhs, overflow)
        assertion.is_true(overflow)
        assertion.equal(z, big_udec.fraction(2, 3))
        assertion.equal(rhs, big_udec.fraction(7, 3))
    End Sub

    <test>
    Private Shared Sub dec_part_does_not_alias_denominator()
        Dim orig As big_udec = big_udec.fraction(7, 4)
        Dim dec As big_udec = orig.dec_part()
        assertion.equal(dec, big_udec.fraction(3, 4))
        dec.add(big_udec.fraction(1, 5))
        assertion.equal(orig, big_udec.fraction(7, 4))
        assertion.equal(dec, big_udec.fraction(19, 20))
    End Sub

    <test>
    Private Shared Sub replace_by_bytes_rejects_zero_denominator()
        Dim target As big_udec = big_udec.fraction(3, 4)
        Dim empty_den() As Byte = array_concat(uint32_bytes(CUInt(4)), uint32_bytes(CUInt(5)))
        assertion.is_false(target.replace_by(empty_den))
        assertion.equal(target, big_udec.fraction(3, 4))

        Dim zero_den() As Byte = array_concat(uint32_bytes(CUInt(4)),
                                              uint32_bytes(CUInt(5)),
                                              New Byte() {0, 0, 0, 0})
        assertion.is_false(target.replace_by(zero_den))
        assertion.equal(target, big_udec.fraction(3, 4))
    End Sub

    Private Sub New()
    End Sub
End Class
