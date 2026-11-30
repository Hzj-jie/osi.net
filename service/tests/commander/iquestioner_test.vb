
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander

<test>
Public NotInheritable Class iquestioner_test
    Private NotInheritable Class stub_questioner
        Inherits iquestioner(Of _true)

        Public ReadOnly normal_calls As New atomic_int()
        Public ReadOnly ping_calls As New atomic_int()
        Public ReadOnly allow_ping As New atomic_int(1)
        Public succeed_normal As Boolean = True

        Protected Overrides Function communicate(ByVal request As command,
                                                 ByVal response As ref(Of command)) As event_comb
            If Not request Is Nothing AndAlso request.action_is(constants.action.ping) Then
                Return New event_comb(Function() As Boolean
                                          ping_calls.increment()
                                          Return waitfor(Function() (+allow_ping) <> 0) AndAlso
                                                 goto_next()
                                      End Function,
                                      Function() As Boolean
                                          assert(Not response Is Nothing)
                                          response.set(command.[New](constants.response.success))
                                          Return goto_end()
                                      End Function)
            End If
            Return New event_comb(Function() As Boolean
                                      normal_calls.increment()
                                      If Not succeed_normal Then
                                          Return False
                                      End If
                                      assert(Not response Is Nothing)
                                      response.set(command.[New](constants.response.success))
                                      Return goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub interleaved_failures_do_not_trip_auto_ping()
        Dim q As New stub_questioner()
        Dim failures_per_round As Int32 = constants.last_error_count \ 2
        assert(failures_per_round > 0 AndAlso failures_per_round < constants.last_error_count)
        Dim rounds As Int32 = 4
        assert(failures_per_round * rounds > constants.last_error_count)

        For round As Int32 = 0 To rounds - 1
            q.succeed_normal = False
            For i As Int32 = 0 To failures_per_round - 1
                Dim resp As New ref(Of command)()
                assertion.is_false(async_sync(q(New command(), resp)))
            Next

            q.succeed_normal = True
            Dim ok_resp As New ref(Of command)()
            assertion.is_true(async_sync(q(New command(), ok_resp)))
            assertion.is_not_null(+ok_resp)
            assertion.is_true((+ok_resp).action_is(constants.response.success))
        Next

        assertion.equal(+q.ping_calls, 0)
        assertion.equal(+q.normal_calls, (failures_per_round + 1) * rounds)
    End Sub

    <test>
    Private Shared Sub consecutive_failures_trip_auto_ping_and_recover()
        Dim q As New stub_questioner()
        q.allow_ping.set(0)
        q.succeed_normal = False

        For i As Int32 = 0 To constants.last_error_count - 1
            Dim resp As New ref(Of command)()
            assertion.is_false(async_sync(q(New command(), resp)))
        Next

        assertion.is_true(timeslice_sleep_wait_until(Function() (+q.ping_calls) = 1,
                                                     seconds_to_milliseconds(5)))

        q.succeed_normal = True
        Dim rejected_resp As New ref(Of command)()
        assertion.is_false(async_sync(q(New command(), rejected_resp)))
        assertion.equal(+q.normal_calls, constants.last_error_count)

        q.allow_ping.set(1)
        Dim recovered_resp As New ref(Of command)()
        assertion.is_true(timeslice_sleep_wait_until(Function() async_sync(q(New command(), recovered_resp)),
                                                     seconds_to_milliseconds(5)))
        assertion.is_not_null(+recovered_resp)
        assertion.is_true((+recovered_resp).action_is(constants.response.success))
        assertion.equal(+q.ping_calls, 1)
    End Sub

    Private Sub New()
    End Sub
End Class
