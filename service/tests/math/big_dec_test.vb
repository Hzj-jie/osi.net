
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_dec_test
    <test>
    Private Shared Sub arithmetic_and_parse_cases()
        Dim a As big_dec = big_dec.parse("-1.5")
        Dim b As big_dec = big_dec.parse("0.25")
        assertion.equal((a + b).str(), "-1.25")
        assertion.equal((a - b).str(), "-1.75")
        assertion.equal((a * b).str(), "-0.375")
        assertion.equal((a / b).str(), "-6")
        assertion.is_true(a < b)
        assertion.is_true((-a) > b)
    End Sub

    <test>
    Private Shared Sub power_cases()
        assertion.equal((New big_dec(2) ^ New big_dec(-2)).str(), "0.25")
        assertion.equal((New big_dec(-2) ^ New big_dec(-2)).str(), "0.25")
        assertion.equal((New big_dec(-2) ^ New big_dec(-3)).str(), "-0.125")
        assertion.equal((New big_dec(-1) ^ New big_dec(-2)).str(), "1")
        assertion.equal((New big_dec(-1) ^ New big_dec(-3)).str(), "-1")
        assertion.equal((New big_dec(4) ^ (-New big_dec(big_udec.fraction(1, 2)))).str(), "0.5")
        assertion.equal((New big_dec(-8) ^ New big_dec(big_udec.fraction(1, 3))).str(), "-2")
        assertion.equal((New big_dec(-8) ^ (-New big_dec(big_udec.fraction(1, 3)))).str(), "-0.5")
        assertion.equal((New big_dec(-8) ^ New big_dec(big_udec.fraction(2, 3))).str(), "4")
        assertion.equal((New big_dec(-2) ^ New big_dec(big_udec.fraction(6, 3))).str(), "4")
        assertion.equal((New big_dec(0) ^ New big_dec(0)).str(), "1")
        assertion.equal((New big_dec(0) ^ New big_dec(2)).str(), "0")
    End Sub

    <test>
    Private Shared Sub power_error_cases()
        Dim dbz As Boolean = False
        Dim img As Boolean = False

        Dim z As New big_dec(0)
        z.power(New big_dec(-1), dbz, img)
        assertion.is_true(dbz)
        assertion.is_false(img)
        assertion.thrown(Of DivideByZeroException)(Sub()
                                                       Dim x As big_dec = New big_dec(0) ^ New big_dec(-1)
                                                   End Sub)

        Dim n4 As New big_dec(-4)
        n4.power(New big_dec(big_udec.fraction(1, 2)), dbz, img)
        assertion.is_false(dbz)
        assertion.is_true(img)
        assertion.thrown(Of ImaginaryNumberException)(Sub()
                                                          Dim x As big_dec = New big_dec(-4) ^ (-New big_dec(big_udec.fraction(1, 2)))
                                                      End Sub)
        assertion.thrown(Of ImaginaryNumberException)(Sub()
                                                          Dim x As big_dec = New big_dec(-1) ^ New big_dec(big_udec.fraction(1, 2))
                                                      End Sub)
    End Sub

    <test>
    Private Shared Sub extract_cases()
        assertion.equal(New big_dec(4).assert_extract(New big_dec(2)).str(), "2")
        assertion.equal(New big_dec(4).assert_extract(New big_dec(-2)).str(), "0.5")
        assertion.equal(New big_dec(-8).assert_extract(New big_dec(3)).str(), "-2")
        assertion.equal(New big_dec(-8).assert_extract(New big_dec(-3)).str(), "-0.5")
        assertion.equal(New big_dec(-2).assert_extract(New big_dec(big_udec.fraction(1, 2))).str(), "4")
        assertion.equal(New big_dec(-2).assert_extract(-New big_dec(big_udec.fraction(1, 2))).str(), "0.25")
        assertion.equal(New big_dec(0).assert_extract(New big_dec(2)).str(), "0")
    End Sub

    <test>
    Private Shared Sub extract_error_cases()
        Dim dbz As Boolean = False
        Dim img As Boolean = False

        Dim z As New big_dec(0)
        z.extract(New big_dec(-2), dbz, img)
        assertion.is_true(dbz)
        assertion.is_false(img)
        assertion.thrown(Of DivideByZeroException)(Sub()
                                                       Dim x As big_dec = New big_dec(0).extract(New big_dec(-2))
                                                   End Sub)

        Dim n4 As New big_dec(-4)
        n4.extract(New big_dec(2), dbz, img)
        assertion.is_false(dbz)
        assertion.is_true(img)
        assertion.thrown(Of ImaginaryNumberException)(Sub()
                                                          Dim x As big_dec = New big_dec(-4).extract(New big_dec(-2))
                                                      End Sub)
        assertion.thrown(Of ImaginaryNumberException)(Sub()
                                                          Dim x As big_dec = New big_dec(-1).extract(New big_dec(2))
                                                      End Sub)
    End Sub

    <test>
    Private Shared Sub parse_sign_and_whitespace()
        Dim r As big_dec = Nothing
        assertion.is_true(big_dec.parse(" -5", r))
        assertion.equal(r.str(), "-5")
        assertion.is_true(big_dec.parse(" +5 ", r))
        assertion.equal(r.str(), "5")
        assertion.is_true(big_dec.parse("-0", r))
        assertion.equal(r.str(), "0")
        assertion.is_true(r.is_zero())
        assertion.is_true(big_dec.parse("-.5", r))
        assertion.equal(r.str(), "-0.5")
        assertion.is_true(big_dec.parse(" -0.25 ", r))
        assertion.equal(r.str(), "-0.25")
        assertion.is_true(big_dec.parse(" +.5 ", r))
        assertion.equal(r.str(), "0.5")
        assertion.is_true(big_dec.parse("", r))
        assertion.is_true(r.is_zero())
        assertion.is_true(big_dec.parse("   ", r))
        assertion.is_true(r.is_zero())
        assertion.is_true(big_dec.parse(Nothing, r))
        assertion.is_true(r.is_zero())

        Dim sentinel As New big_dec(42)
        r = sentinel
        For Each bad As String In {"-", "+", " - ", "-   ", "+   ", "- 5", "+ 5", "- .5", "+ .5"}
            assertion.is_false(big_dec.parse(bad, r), bad)
            assertion.reference_equal(r, sentinel, bad)
            assertion.equal(r.str(), "42", bad)
        Next
    End Sub

    <test>
    Private Shared Sub rnd_unsupport_str_char_excludes_signs_and_dot()
        For Each b As Byte In {CByte(2), CByte(10), CByte(16), CByte(36)}
            For i As Int32 = 0 To 2047
                Dim ic As Char = big_int.rnd_unsupport_str_char(b)
                assertion.not_equal(ic, "+"c)
                assertion.not_equal(ic, "-"c)

                Dim dc As Char = big_dec.rnd_unsupport_str_char(b)
                assertion.not_equal(dc, "+"c)
                assertion.not_equal(dc, "-"c)
                assertion.not_equal(dc, "."c)
            Next
        Next
    End Sub

    <test>
    Private Shared Sub object_equals_and_compare_are_type_exact_and_symmetric()
        Dim five As New big_dec(5)
        Dim five2 As New big_dec(big_udec.fraction(10, 2))
        Dim six As New big_dec(6)

        assertion.is_true(five.Equals(CObj(five2)))
        assertion.is_true(five2.Equals(CObj(five)))
        assertion.equal(five.CompareTo(CObj(five2)), 0)
        assertion.is_false(five.Equals(CObj(six)))
        assertion.less(five.CompareTo(CObj(six)), 0)
        assertion.is_false(five.Equals(Nothing))
        assertion.more(five.CompareTo(CObj(Nothing)), 0)

        For Each other As Object In New Object() {5, 5L, 5UI, 5UL, 5.0R, New big_uint(5UI), New big_udec(5UI), New big_int(5), "5"}
            assertion.is_false(five.Equals(other))
            assertion.is_false(other.Equals(CObj(five)))
            assertion.more(five.CompareTo(other), 0)
        Next

        assertion.equal(five.CompareTo(New big_udec(5UI)), 0)
        assertion.less(five.CompareTo(New big_udec(6UI)), 0)
    End Sub

    <test>
    Private Shared Sub str_returns_nothing_for_unsupported_bases()
        Dim values() As big_dec = {New big_dec(-5), New big_dec(0), New big_dec(5), big_dec.parse("-1.5")}
        For Each b As Byte In New Byte() {CByte(0), CByte(1), CByte(63), CByte(255)}
            For Each v As big_dec In values
                assertion.is_null(v.str(b))
                assertion.is_null(v.str(b, True))
            Next
        Next

        assertion.equal((New big_dec(-15)).str(16), "-F")
        assertion.equal((New big_dec(15)).str(16, True), "+F")
        assertion.equal((New big_dec(0)).str(10, True), "+0")
        For Each b As Byte In New Byte() {CByte(2), CByte(10), CByte(16)}
            For Each v As big_dec In values
                Dim parsed As big_dec = Nothing
                assertion.is_true(big_dec.parse(v.str(b), parsed, b))
                assertion.equal(parsed, v)
            Next
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
