
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class event_comb_select_test
    Private NotInheritable Class test_select
        Inherits event_comb_select(Of atomic_bool)

        Public Sub New()
            MyBase.New(1)
        End Sub

        Public Sub call_foreach_empty()
            foreach(Function(ByVal p As pair(Of atomic_bool, Action)) As Boolean
                        assertion.not_reach()
                        Return True
                    End Function)
        End Sub

        Protected Overrides Function [select](ByVal i As atomic_bool) As Boolean
            Return +i
        End Function
    End Class

    <test>
    Private Shared Sub foreach_handles_empty_queue_and_selects_ready_items()
        Dim s As New test_select()
        s.call_foreach_empty()
        assertion.is_true(s.empty())

        Dim ready1 As New atomic_bool(False)
        Dim ready2 As New atomic_bool(False)
        Dim ec1 As event_comb = s.queue(ready1)
        Dim ec2 As event_comb = s.queue(ready2)
        assert_begin(ec1)
        assert_begin(ec2)
        assertion.is_true(timeslice_sleep_wait_until(Function() s.size() = 2,
                                                     seconds_to_milliseconds(5)))

        ready2.set(True)
        assertion.is_true(timeslice_sleep_wait_until(Function() ec2.end(),
                                                     seconds_to_milliseconds(5)))
        assertion.is_true(ec2.end_result())
        assertion.is_false(ec1.end())

        ready1.set(True)
        assertion.is_true(timeslice_sleep_wait_until(Function() ec1.end(),
                                                     seconds_to_milliseconds(5)))
        assertion.is_true(ec1.end_result())
        assertion.is_true(s.empty())
    End Sub

    Private Sub New()
    End Sub
End Class
