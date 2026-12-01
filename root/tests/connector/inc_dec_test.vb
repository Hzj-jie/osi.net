
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class inc_dec_test
    Private Shared Sub run_generic(Of T)(ByVal start As T,
                                         ByVal step_v As T,
                                         ByVal expected_after_inc As T,
                                         ByVal expected_after_dec As T)
        Dim v As T = start
        assertion.equal(_inc(v, step_v), expected_after_inc)
        assertion.equal(v, expected_after_inc)
        assertion.equal(_dec(v, step_v), start)
        assertion.equal(v, start)

        assertion.equal(inc_(v, step_v), start)
        assertion.equal(v, expected_after_inc)
        assertion.equal(dec_(v, step_v), expected_after_inc)
        assertion.equal(v, start)

        assertion.equal(inc(v, step_v), expected_after_inc)
        assertion.equal(v, expected_after_inc)
        assertion.equal(dec(v, step_v), start)
        assertion.equal(v, start)
        assertion.equal(dec_(v, step_v), start)
        assertion.equal(v, expected_after_dec)
    End Sub

    <test>
    Private Shared Sub generic_inc_dec_mutates_byref_argument()
        run_generic(10, 3, 13, 7)
        run_generic(100L, 25L, 125L, 75L)
        run_generic(1.5, 0.5, 2.0, 1.0)
        run_generic(10.5D, 2.25D, 12.75D, 8.25D)

        Dim x As Int32 = 10
        assertion.equal(inc_(Of Int32)(x, 4), 10)
        assertion.equal(x, 14)
        assertion.equal(dec_(Of Int32)(x, 6), 14)
        assertion.equal(x, 8)
        assertion.equal(_inc(Of Int32)(x, 5), 13)
        assertion.equal(x, 13)
        assertion.equal(_dec(Of Int32)(x, 3), 10)
        assertion.equal(x, 10)
        assertion.equal(inc(Of Int32)(x, 2), 12)
        assertion.equal(x, 12)
        assertion.equal(dec(Of Int32)(x, 7), 5)
        assertion.equal(x, 5)
    End Sub

    Private Sub New()
    End Sub
End Class
