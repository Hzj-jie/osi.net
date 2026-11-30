
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.math

<test>
Public NotInheritable Class big_udec_power_test
    <test>
    Private Shared Sub power_big_uint_zero_is_one()
        Dim b As New big_udec(5)
        b.power(big_uint.zero())
        assertion.equal(b, big_udec.one())

        Dim c As New big_udec(5)
        c.power(DirectCast(Nothing, big_uint))
        assertion.equal(c, big_udec.one())

        Dim z As big_udec = big_udec.zero()
        z.power(big_uint.zero())
        assertion.equal(z, big_udec.one())
    End Sub

    <test>
    Private Shared Sub _100_power_2()
        Dim b As New big_udec(100)
        b.power(New big_udec(2))
        assertion.equal(b.str(), "10000")
    End Sub

    <test>
    Private Shared Sub _100_power_1_2()
        Dim b As New big_udec(100)
        b.power(big_udec.fraction(1, 2))
        assertion.equal(b.str(), "10")
    End Sub

    <test>
    Private Shared Sub calculate_pi_integral_0_01()
        Dim x As New big_udec()
        Dim dx As New big_udec(0.01)
        Dim s As New big_udec()
        Dim one As big_udec = Nothing
        one = big_udec.one()
        Dim two As New big_udec(2)
        Dim half As big_udec = big_udec.fraction(1, 2)
        While x < one
            s += ((one - x ^ two) ^ half) * dx
            x += dx
        End While

        s *= New big_udec(4)
        assertion.equal(s.str(), "3.1604170400380980599785630495506225368543174823589340931563467947")
        '                         3.14159265
    End Sub

    <command_line_specified>
    <test>
    Private Shared Sub calculate_pi_integral_0_001()
        Dim x As New big_udec()
        Dim dx As New big_udec(0.001)
        Dim s As New big_udec()
        Dim one As big_udec = Nothing
        one = big_udec.one()
        Dim two As New big_udec(2)
        Dim half As big_udec = big_udec.fraction(1, 2)
        While x < one
            s += ((one - x ^ two) ^ half) * dx
            x += dx
        End While

        s *= New big_udec(4)
        assertion.equal(s.str(), "3.143555466911071948935343231220868364057631202804471077508511478")
        '                         3.14159265
    End Sub

    Private Sub New()
    End Sub
End Class
