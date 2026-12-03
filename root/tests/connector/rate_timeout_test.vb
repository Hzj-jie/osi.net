
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class rate_timeout_test
    Inherits [case]

    Private Shared Function case1() As Boolean
        Dim t As New rate_timeout(0)
        t.update(0)
        sleep()
        assertion.is_false(t.timeout())
        t.update(100)
        sleep()
        assertion.is_false(t.timeout())
        Return True
    End Function

    Private Shared Function case2() As Boolean
        Dim t As New rate_timeout(1)
        t.update(0)
        sleep_seconds()
        assertion.is_true(t.timeout())
        t.update(1)
        sleep_seconds(2)
        assertion.is_true(t.timeout())
        t.update(100)
        sleep_seconds()
        assertion.is_false(t.timeout())
        Return True
    End Function

    Private Shared Function case3() As Boolean
        Dim zero_rate As New rate_timeout(0, 100)
        assertion.equal(zero_rate.timeout_ms(10), npos)
        assertion.equal(zero_rate.clone().timeout_ms(10), npos)

        Dim t As New rate_timeout(1000, 500)
        assertion.equal(t.timeout_ms(0), 500)
        assertion.equal(t.timeout_ms(1500), 2000)

        Dim c As rate_timeout = t.clone()
        assertion.equal(c.timeout_ms(0), 500)
        assertion.equal(c.timeout_ms(1500), 2000)

        Dim big As New rate_timeout(1000, 1000)
        big.update(max_uint32)
        assertion.equal(big.timeout_ms(max_uint32), CLng(max_uint32) + 1000)
        Return True
    End Function

    Private Shared Function case4() As Boolean
        Dim fresh As New rate_timeout(1000, 10000)
        assertion.is_false(fresh.timeout())
        assertion.is_false(fresh.clone().timeout())

        Dim short_t As New rate_timeout(1000, 20)
        sleep(100)
        assertion.is_true(short_t.timeout())
        Return True
    End Function

    Public Overrides Function reserved_processors() As Int16
        Return 0
    End Function

    Public Overrides Function run() As Boolean
        Return case1() AndAlso
               case2() AndAlso
               case3() AndAlso
               case4()
    End Function
End Class
