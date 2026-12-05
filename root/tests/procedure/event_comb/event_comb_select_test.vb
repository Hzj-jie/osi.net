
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

    Private NotInheritable Class lifecycle_select
        Inherits event_comb_select(Of atomic_bool)

        Public ReadOnly init_calls As atomic_int
        Public ReadOnly final_calls As atomic_int

        Public Sub New(ByVal init_calls As atomic_int, ByVal final_calls As atomic_int)
            MyBase.New(Function() As event_comb
                           init_calls.increment()
                           Return event_comb.succeeded()
                       End Function,
                       Function() As event_comb
                           final_calls.increment()
                           Return event_comb.succeeded()
                       End Function,
                       1)
            Me.init_calls = init_calls
            Me.final_calls = final_calls
        End Sub

        Protected Overrides Function [select](ByVal i As atomic_bool) As Boolean
            Return +i
        End Function
    End Class

    <test>
    Private Shared Sub cancel_and_timeout_drain_queue_and_release_rcec()
        Dim init_calls As New atomic_int()
        Dim final_calls As New atomic_int()
        Dim s As New lifecycle_select(init_calls, final_calls)

        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim expected_final As Int32 = (+final_calls) + 1
            Dim unready As New atomic_bool(False)
            Dim ec As event_comb = s.queue(unready)
            assert_begin(ec)
            assertion.is_true(sleep_wait_until(Function() s.size() = 1UI, 1, seconds_to_milliseconds(5)))
            If use_timeout Then
                ec.cancellation_control.timeout(30)
            Else
                ec.cancel()
            End If
            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
            assertion.is_false(ec.end_result())
            assertion.is_true(sleep_wait_until(Function() s.empty() AndAlso s.size() = 0UI,
                                               1,
                                               seconds_to_milliseconds(5)))
            assertion.is_true(sleep_wait_until(Function() (+final_calls) = expected_final,
                                               1,
                                               seconds_to_milliseconds(5)))
        Next

        ' Cancelling before assert_begin must not enqueue or invoke init/final.
        Dim pre_init As Int32 = +init_calls
        Dim pre_final As Int32 = +final_calls
        Dim pre_ec As event_comb = s.queue(New atomic_bool(False))
        pre_ec.cancel()
        assertion.is_true(pre_ec.end())
        assertion.is_false(pre_ec.end_result())
        assertion.is_true(s.empty())
        assertion.equal(+init_calls, pre_init)
        assertion.equal(+final_calls, pre_final)

        ' Subsequent queued item still succeeds and triggers final cleanly.
        Dim ready As New atomic_bool(False)
        Dim ok_ec As event_comb = s.queue(ready)
        assert_begin(ok_ec)
        assertion.is_true(sleep_wait_until(Function() s.size() = 1UI, 1, seconds_to_milliseconds(5)))
        ready.set(True)
        assertion.is_true(sleep_wait_until(Function() ok_ec.end(), 1, seconds_to_milliseconds(5)))
        assertion.is_true(ok_ec.end_result())
        assertion.is_true(s.empty())
        assertion.is_true(sleep_wait_until(Function() (+final_calls) = pre_final + 1,
                                           1,
                                           seconds_to_milliseconds(5)))
    End Sub

    Private Sub New()
    End Sub
End Class
