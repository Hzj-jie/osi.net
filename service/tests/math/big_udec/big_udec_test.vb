
Option Explicit On
Option Infer Off
Option Strict On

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

    Private Sub New()
    End Sub
End Class
