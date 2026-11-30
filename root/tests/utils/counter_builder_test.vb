
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports counter_constants = osi.root.constants.counter

<test>
Public NotInheritable Class counter_builder_test
    <test>
    Private Shared Sub default_sample_rate_is_nonzero_and_samples_increases()
        Dim b As counter.builder = counter.builder.[New]().
            with_name(strcat("counter_builder_test_", guid_str())).
            write_average()
        assertion.equal(valuer.get_recursively(Of counter.builder, Double)(
                            b,
                            binding_flags.instance_private,
                            "sample_rate"),
                        counter_constants.default_sample_rate)
        assertion.more(counter_constants.default_sample_rate, 0.0)

        Dim id As Int64 = b.register()
        Dim sampled As Boolean = False
        For i As Int32 = 0 To 500000 - 1
            If counter.increase(id, 42) Then
                sampled = True
                Exit For
            End If
        Next
        assertion.is_true(sampled)
        Dim snap As counter.snapshot = counter.snapshot.[New](id)
        assertion.is_not_null(snap)
        assertion.is_not_null(snap.average)
        assertion.equal(+snap.average, 42L)
    End Sub

    Private Shared Function record_of(ByVal id As Int64) As Object
        Dim m As MethodInfo = GetType(counter._counter_collection).GetMethod("counter",
                                                                             BindingFlags.Static Or
                                                                             BindingFlags.NonPublic)
        assertion.is_not_null(m)
        Dim r As Object = m.Invoke(Nothing, New Object() {id})
        assertion.is_not_null(r)
        Return r
    End Function

    Private Shared Function field_array_length(ByVal obj As Object, ByVal name As String) As Int32
        Dim f As FieldInfo = obj.GetType().GetField(name, BindingFlags.Instance Or BindingFlags.NonPublic)
        assertion.is_not_null(f)
        Dim arr As Array = DirectCast(f.GetValue(obj), Array)
        If arr Is Nothing Then
            Return -1
        End If
        Return arr.Length()
    End Function

    <test>
    Private Shared Sub enabled_last_window_length_is_not_overridden_by_disabled_default()
        Dim avg_id As Int64 = counter.builder.[New]().
            with_name(strcat("counter_last_avg_", guid_str())).
            write_last_average().
            with_last_average_length(4).
            with_sample_rate(1.0).
            register()
        Dim avg_rec As Object = record_of(avg_id)
        assertion.equal(field_array_length(avg_rec, "last_averages"), 4)
        assertion.equal(field_array_length(avg_rec, "last_times_ticks"), -1)
        For i As Int32 = 0 To 3
            assertion.is_true(counter.increase(avg_id, 100))
        Next
        For i As Int32 = 0 To 3
            assertion.is_true(counter.increase(avg_id, 200))
        Next
        Dim avg_snap As counter.snapshot = counter.snapshot.[New](avg_id)
        assertion.is_not_null(avg_snap.last_average)
        assertion.equal(+avg_snap.last_average, 200L)

        Dim rate_id As Int64 = counter.builder.[New]().
            with_name(strcat("counter_last_rate_", guid_str())).
            write_last_rate().
            with_last_rate_length(5).
            register()
        Dim rate_rec As Object = record_of(rate_id)
        assertion.equal(field_array_length(rate_rec, "last_averages"), 5)
        assertion.equal(field_array_length(rate_rec, "last_times_ticks"), 5)

        Dim reg_id As Int64 = counter.register(strcat("counter_reg_last_avg_", guid_str()),
                                               write_count:=False,
                                               write_last_average:=True,
                                               last_average_length:=6)
        Dim reg_rec As Object = record_of(reg_id)
        assertion.equal(field_array_length(reg_rec, "last_averages"), 6)
        assertion.equal(field_array_length(reg_rec, "last_times_ticks"), -1)

        Dim both_id As Int64 = counter.builder.[New]().
            with_name(strcat("counter_both_", guid_str())).
            write_last_average().
            with_last_average_length(4).
            write_last_rate().
            with_last_rate_length(12).
            register()
        Dim both_rec As Object = record_of(both_id)
        assertion.equal(field_array_length(both_rec, "last_averages"), 12)
        assertion.equal(field_array_length(both_rec, "last_times_ticks"), 12)

        Dim helper_avg_id As Int64 = counter.register_last_average(strcat("counter_helper_avg_", guid_str()), 7)
        assertion.equal(field_array_length(record_of(helper_avg_id), "last_averages"), 7)
        Dim helper_rate_id As Int64 = counter.register_last_rate(strcat("counter_helper_rate_", guid_str()), 9)
        assertion.equal(field_array_length(record_of(helper_rate_id), "last_times_ticks"), 9)
    End Sub

    Private Sub New()
    End Sub
End Class
