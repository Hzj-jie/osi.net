
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports envs = osi.root.envs
Imports osi.root.lock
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

    <test>
    Private Shared Sub selfhealth_return_clear_does_not_drop_concurrent_updates()
        Dim t As Type = GetType(counter._counter_selfhealth).GetNestedType("selfhealth", BindingFlags.NonPublic)
        assertion.is_not_null(t)
        Dim rec_inc As MethodInfo = t.GetMethod("record_increase_latency", BindingFlags.Static Or BindingFlags.Public)
        Dim rec_write As MethodInfo = t.GetMethod("record_write_latency", BindingFlags.Static Or BindingFlags.Public)
        Dim get_inc_times As MethodInfo = t.GetMethod("increase_times", BindingFlags.Static Or BindingFlags.Public)
        Dim get_inc_lat As MethodInfo = t.GetMethod("increase_latency", BindingFlags.Static Or BindingFlags.Public)
        Dim get_write_times As MethodInfo = t.GetMethod("write_times", BindingFlags.Static Or BindingFlags.Public)
        Dim get_write_lat As MethodInfo = t.GetMethod("write_latency", BindingFlags.Static Or BindingFlags.Public)
        assertion.is_not_null(rec_inc)
        assertion.is_not_null(rec_write)
        assertion.is_not_null(get_inc_times)
        assertion.is_not_null(get_inc_lat)
        assertion.is_not_null(get_write_times)
        assertion.is_not_null(get_write_lat)

        If Not envs.counter_selfhealth Then
            rec_inc.Invoke(Nothing, New Object() {DateTime.Now().Ticks()})
            rec_write.Invoke(Nothing, New Object() {DateTime.Now().Ticks()})
            assertion.equal(CLng(get_inc_times.Invoke(Nothing, Nothing)), 0L)
            assertion.equal(CLng(get_inc_lat.Invoke(Nothing, Nothing)), 0L)
            assertion.equal(CLng(get_write_times.Invoke(Nothing, Nothing)), 0L)
            assertion.equal(CLng(get_write_lat.Invoke(Nothing, Nothing)), 0L)
            Return
        End If

        ' Drain any pre-existing counts before measuring concurrent updates.
        get_inc_times.Invoke(Nothing, Nothing)
        get_inc_lat.Invoke(Nothing, Nothing)
        get_write_times.Invoke(Nothing, Nothing)
        get_write_lat.Invoke(Nothing, Nothing)

        Const writers As Int32 = 4
        Const per_writer As Int32 = 20000
        Dim done As New atomic_bool()
        Dim total_inc_times As Int64 = 0
        Dim total_write_times As Int64 = 0
        Dim reader As New Thread(Sub()
                                     While Not (+done)
                                         total_inc_times += CLng(get_inc_times.Invoke(Nothing, Nothing))
                                         get_inc_lat.Invoke(Nothing, Nothing)
                                         total_write_times += CLng(get_write_times.Invoke(Nothing, Nothing))
                                         get_write_lat.Invoke(Nothing, Nothing)
                                     End While
                                 End Sub)
        reader.Start()

        Dim ts(writers - 1) As Thread
        For i As Int32 = 0 To writers - 1
            ts(i) = New Thread(Sub()
                                   Dim ticks As Int64 = DateTime.Now().Ticks()
                                   For j As Int32 = 0 To per_writer - 1
                                       rec_inc.Invoke(Nothing, New Object() {ticks})
                                       rec_write.Invoke(Nothing, New Object() {ticks})
                                   Next
                               End Sub)
            ts(i).Start()
        Next
        For i As Int32 = 0 To writers - 1
            ts(i).Join()
        Next
        done.set(True)
        reader.Join()

        total_inc_times += CLng(get_inc_times.Invoke(Nothing, Nothing))
        total_write_times += CLng(get_write_times.Invoke(Nothing, Nothing))
        assertion.more_or_equal(total_inc_times, CLng(writers) * per_writer)
        assertion.more_or_equal(total_write_times, CLng(writers) * per_writer)
    End Sub

    <test>
    Private Shared Sub rate_and_last_rate_clamp_and_average_reads_safely()
        Dim id As Int64 = counter.builder.[New]().
            with_name(strcat("counter_rate_clamp_", guid_str())).
            write_average().
            write_rate().
            write_last_rate().
            with_last_rate_length(2).
            with_sample_rate(1.0).
            register()
        Dim empty_snap As counter.snapshot = counter.snapshot.[New](id)
        assertion.equal(+empty_snap.average, CLng(npos))

        assertion.is_true(counter.increase(id, 100))
        assertion.is_true(counter.increase(id, 200))
        Dim avg_snap As counter.snapshot = counter.snapshot.[New](id)
        assertion.equal(+avg_snap.average, 150L)

        Dim rec As Object = record_of(id)
        Dim rec_type As Type = rec.GetType()
        Dim count_f As FieldInfo = rec_type.GetField("count", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim calltimes_f As FieldInfo = rec_type.GetField("calltimes", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim reg_f As FieldInfo = rec_type.GetField("register_time_ticks", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim last_avg_f As FieldInfo = rec_type.GetField("last_averages", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim last_t_f As FieldInfo = rec_type.GetField("last_times_ticks", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim clamp_m As MethodInfo = rec_type.GetMethod("clamp_rate", BindingFlags.Static Or BindingFlags.NonPublic)
        assertion.is_not_null(count_f)
        assertion.is_not_null(calltimes_f)
        assertion.is_not_null(reg_f)
        assertion.is_not_null(last_avg_f)
        assertion.is_not_null(last_t_f)
        assertion.is_not_null(clamp_m)

        assertion.equal(CLng(clamp_m.Invoke(Nothing, New Object() {CDbl(max_int64)})), max_int64)
        assertion.equal(CLng(clamp_m.Invoke(Nothing, New Object() {Double.PositiveInfinity})), max_int64)
        assertion.equal(CLng(clamp_m.Invoke(Nothing, New Object() {CDbl(min_int64)})), min_int64)
        assertion.equal(CLng(clamp_m.Invoke(Nothing, New Object() {Double.NegativeInfinity})), min_int64)
        assertion.equal(CLng(clamp_m.Invoke(Nothing, New Object() {12345.0})), 12345L)

        Dim recent_ticks As Int64 = DateTime.Now().Ticks() - milli_tick
        Dim last_avgs() As Int64 = DirectCast(last_avg_f.GetValue(rec), Int64())
        Dim last_ts() As Int64 = DirectCast(last_t_f.GetValue(rec), Int64())
        calltimes_f.SetValue(rec, 1L)
        reg_f.SetValue(rec, recent_ticks)
        last_ts(0) = recent_ticks

        count_f.SetValue(rec, max_int64)
        last_avgs(0) = max_int64
        Dim hi_snap As counter.snapshot = counter.snapshot.[New](id)
        assertion.equal(+hi_snap.rate, max_int64)
        assertion.equal(+hi_snap.last_rate, max_int64)

        count_f.SetValue(rec, min_int64)
        last_avgs(0) = min_int64
        reg_f.SetValue(rec, DateTime.Now().Ticks() - milli_tick)
        last_ts(0) = DateTime.Now().Ticks() - milli_tick
        Dim lo_snap As counter.snapshot = counter.snapshot.[New](id)
        assertion.equal(+lo_snap.rate, min_int64)
        assertion.equal(+lo_snap.last_rate, min_int64)
    End Sub

    Private Sub New()
    End Sub
End Class
