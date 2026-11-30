
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports System.Threading
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class expiration_controller_test
    <test>
    Private Shared Sub ms_negative_zero_and_positive_lazy_start()
        Dim neg As expiration_controller = expiration_controller.[New](-1)
        assertion.is_true(neg.expired())
        assertion.is_false(neg.alive())

        Dim zero As expiration_controller = expiration_controller.[New](0)
        zero.expired()
        sleep(20)
        assertion.is_true(zero.expired())
        assertion.is_false(zero.alive())

        ' Positive ms starts its clock lazily on the first expired() call, not in the constructor.
        Dim pos As expiration_controller = expiration_controller.[New](80)
        sleep(100)
        assertion.is_false(pos.expired())
        assertion.is_true(pos.alive())
        sleep(110)
        assertion.is_true(pos.expired())
        assertion.is_false(pos.alive())
    End Sub

    <test>
    Private Shared Sub ms_concurrent_first_call_initializes_start_ms_once()
        Dim ec As expiration_controller = expiration_controller.[New](5000)
        Dim before_ms As Int64 = nowadays.milliseconds()
        Const thread_count As Int32 = 8
        Dim barrier As New Barrier(thread_count)
        Dim any_expired As New atomic_int()
        Dim threads(thread_count - 1) As Thread
        For t As Int32 = 0 To thread_count - 1
            threads(t) = New Thread(Sub()
                                        barrier.SignalAndWait()
                                        If ec.expired() Then
                                            any_expired.increment()
                                        End If
                                    End Sub)
            threads(t).Start()
        Next
        For Each th As Thread In threads
            th.Join()
        Next
        Dim after_ms As Int64 = nowadays.milliseconds()
        assertion.equal(+any_expired, 0)

        Dim start_field As FieldInfo = ec.GetType().GetField("start_ms",
                                                             BindingFlags.Instance Or BindingFlags.NonPublic)
        assert(Not start_field Is Nothing)
        Dim s1 As Int64 = DirectCast(start_field.GetValue(ec), Int64)
        assertion.more_or_equal(s1, before_ms)
        assertion.less_or_equal(s1, after_ms)

        sleep(20)
        assertion.is_false(ec.expired())
        Dim s2 As Int64 = DirectCast(start_field.GetValue(ec), Int64)
        assertion.equal(s2, s1)
    End Sub

    <test>
    Private Shared Sub func_bool_and_settable_controllers()
        Dim null_out As expiration_controller = Nothing
        assertion.is_false(expiration_controller.[New](DirectCast(Nothing, Func(Of Boolean)), null_out))
        assertion.is_null(null_out)

        Dim stopped As Boolean = False
        Dim fc As expiration_controller = expiration_controller.[New](Function() stopped)
        assertion.is_false(fc.expired())
        assertion.is_true(fc.alive())
        assertion.is_false(fc.stopping_signal()())
        stopped = True
        assertion.is_true(fc.expired())
        assertion.is_false(fc.alive())
        assertion.is_true(fc.stopping_signal()())

        Dim null_settable As expiration_controller.settable = Nothing
        assertion.is_false(expiration_controller.[New](DirectCast(Nothing, ref(Of singleentry)), null_settable))
        assertion.is_null(null_settable)

        Dim sc As expiration_controller.settable = expiration_controller.settable.[New]()
        assertion.is_false(sc.expired())
        assertion.is_true(sc.alive())
        assertion.is_true(sc.stop())
        assertion.is_true(sc.expired())
        assertion.is_false(sc.alive())
        assertion.is_false(sc.stop())
    End Sub

    Private Sub New()
    End Sub
End Class
