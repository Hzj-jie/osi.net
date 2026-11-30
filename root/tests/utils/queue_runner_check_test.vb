
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class queue_runner_check_test
    <test>
    Private Shared Sub check_rejects_null_callbacks()
        Dim f As Func(Of Boolean) = Nothing
        assertion.is_false(queue_runner.check(Nothing, Sub() Return, f))
        assertion.is_false(queue_runner.check(Function() True, Nothing, f))
        assertion.is_false(queue_runner.check(Nothing, Sub() Return, 10, f))
        assertion.is_false(queue_runner.check(Function() True, Nothing, 10, f))
        assertion.is_false(queue_runner.check(Nothing, Sub() Return, -1, f))
        assertion.is_false(queue_runner.check(Function() True, Nothing, -1, f))
    End Sub

    <test>
    Private Shared Sub check_with_max_int64_timeout_does_not_overflow_and_fires_on_condition()
        Dim ready As Boolean = False
        Dim fired As Int32 = 0
        Dim f As Func(Of Boolean) = queue_runner.check(Function() ready,
                                                       Sub() fired += 1,
                                                       max_int64)
        assertion.is_not_null(f)
        assertion.is_true(f())
        assertion.equal(fired, 0)

        ready = True
        assertion.is_false(f())
        assertion.equal(fired, 1)
    End Sub

    <test>
    Private Shared Sub check_fires_when_short_timeout_elapses()
        Dim fired_long As Int32 = 0
        Dim f_long As Func(Of Boolean) = queue_runner.check(Function() False,
                                                            Sub() fired_long += 1,
                                                            seconds_to_milliseconds(10))
        assertion.is_true(f_long())
        assertion.equal(fired_long, 0)

        Dim fired_short As Int32 = 0
        Dim f_short As Func(Of Boolean) = queue_runner.check(Function() False,
                                                             Sub() fired_short += 1,
                                                             20)
        sleep(50)
        assertion.is_false(f_short())
        assertion.equal(fired_short, 1)
    End Sub

    Private Sub New()
    End Sub
End Class
