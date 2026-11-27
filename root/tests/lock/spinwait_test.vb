
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class spinwait_test
    <test>
    Private Shared Sub try_wait_when_stops_after_timeout_and_condition()
        Dim rounds As Int64 = 0
        assertion.is_true(try_wait_when(Function() True, 20, rounds))
        assertion.more_or_equal(rounds, 1)

        Dim count As Int32 = 0
        assertion.is_false(try_wait_when(Function() As Boolean
                                             count += 1
                                             Return count < 3
                                         End Function,
                                         1000))
        assertion.equal(count, 3)
    End Sub

    Private Sub New()
    End Sub
End Class
