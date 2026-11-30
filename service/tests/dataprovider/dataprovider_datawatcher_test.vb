
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.dataprovider

<test>
Public NotInheritable Class dataprovider_datawatcher_test
    Private NotInheritable Class fake_dataprovider
        Implements idataprovider

        Private ReadOnly on_update As New weak_event()
        Private lu As Int64
        Private is_valid As Boolean

        Public Sub fire(ByVal ticks As Int64)
            is_valid = True
            lu = ticks
            on_update.raise()
        End Sub

        Public Function last_refered_ticks() As Int64 Implements idataprovider.last_refered_ticks
            Return lu
        End Function

        Public Function last_updated_ticks() As Int64 Implements idataprovider.last_updated_ticks
            Return lu
        End Function

        Public Function get_object() As Object Implements idataprovider.get_object
            Return Nothing
        End Function

        Public Function valid() As Boolean Implements idataprovider.valid
            Return is_valid AndAlso lu > 0
        End Function

        Public Sub expire() Implements idataprovider.expire
        End Sub

        Public Function expired() As Boolean Implements idataprovider.expired
            Return False
        End Function

        Public Sub register_update_event(Of T)(ByVal v As T, ByVal a As Action(Of T)) _
                                              Implements idataprovider.register_update_event
            assert(on_update.attach(v, a))
        End Sub
    End Class

    Private Shared Function consume_trigger(ByVal w As dataprovider_datawatcher) As Boolean
        Dim exp As expiration_controller.settable = expiration_controller.settable.[New]()
        Dim done As New ref(Of Boolean)()
        Dim result As New ref(Of Boolean)()
        Dim ec As event_comb = Nothing
        assert_begin(New event_comb(Function() As Boolean
                                        ec = w.watch(exp)
                                        Return waitfor(ec) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        result.set(ec.end_result())
                                        done.set(True)
                                        Return goto_end()
                                    End Function))
        If Not timeslice_sleep_wait_until(Function() +done, 40) Then
            exp.stop()
            assertion.is_true(timeslice_sleep_wait_until(Function() +done, 5000))
        End If
        Return +result
    End Function

    <test>
    Private Shared Sub trigger_rule_all_waits_for_all_providers_to_advance()
        Dim dp1 As New fake_dataprovider()
        Dim dp2 As New fake_dataprovider()
        Dim w As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, dp1, dp2)

        dp1.fire(10)
        assertion.is_false(consume_trigger(w))

        dp2.fire(20)
        assertion.is_true(consume_trigger(w))

        ' Updating only dp1 while dp2 stays at 20 must not trigger again.
        dp1.fire(30)
        assertion.is_false(consume_trigger(w))
        dp1.fire(40)
        assertion.is_false(consume_trigger(w))

        ' Re-firing dp2 at the same timestamp (<= last_trigger_time_ticks) must not trigger.
        dp2.fire(20)
        assertion.is_false(consume_trigger(w))

        ' Advancing dp2 past 20 satisfies all dependencies.
        dp2.fire(50)
        assertion.is_true(consume_trigger(w))

        ' Updating only dp1 past 50 while dp2 remains at 50 must not trigger.
        dp1.fire(60)
        assertion.is_false(consume_trigger(w))
    End Sub

    <test>
    Private Shared Sub trigger_rule_one_triggers_on_any_provider_update()
        Dim dp1 As New fake_dataprovider()
        Dim dp2 As New fake_dataprovider()
        Dim w As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.one, dp1, dp2)

        dp1.fire(10)
        assertion.is_true(consume_trigger(w))

        dp1.fire(20)
        assertion.is_true(consume_trigger(w))

        dp2.fire(30)
        assertion.is_true(consume_trigger(w))
    End Sub

    Private Sub New()
    End Sub
End Class
