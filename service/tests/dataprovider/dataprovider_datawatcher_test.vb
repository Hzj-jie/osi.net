
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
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

    <test>
    Private Shared Sub trigger_rule_all_waits_for_all_providers_to_advance()
        Dim dp1 As New fake_dataprovider()
        Dim dp2 As New fake_dataprovider()
        Dim w As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, dp1, dp2)

        dp1.fire(10)
        assertion.is_false(wait_watch_trigger(w, 60))

        dp2.fire(20)
        assertion.is_true(wait_watch_trigger(w, 5000))

        ' Updating only dp1 while dp2 stays at 20 must not trigger again.
        dp1.fire(30)
        assertion.is_false(wait_watch_trigger(w, 60))
        dp1.fire(40)
        assertion.is_false(wait_watch_trigger(w, 60))

        ' Re-firing dp2 at the same timestamp (<= last_trigger_time_ticks) must not trigger.
        dp2.fire(20)
        assertion.is_false(wait_watch_trigger(w, 60))

        ' Advancing dp2 past 20 satisfies all dependencies.
        dp2.fire(50)
        assertion.is_true(wait_watch_trigger(w, 5000))

        ' Updating only dp1 past 50 while dp2 remains at 50 must not trigger.
        dp1.fire(60)
        assertion.is_false(wait_watch_trigger(w, 60))
    End Sub

    <test>
    Private Shared Sub trigger_rule_one_triggers_on_any_provider_update()
        Dim dp1 As New fake_dataprovider()
        Dim dp2 As New fake_dataprovider()
        Dim w As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.one, dp1, dp2)

        dp1.fire(10)
        assertion.is_true(wait_watch_trigger(w, 5000))

        dp1.fire(20)
        assertion.is_true(wait_watch_trigger(w, 5000))

        dp2.fire(30)
        assertion.is_true(wait_watch_trigger(w, 5000))
    End Sub

    <test>
    Private Shared Sub pre_valid_providers_trigger_on_construction()
        ' Invalid providers must not trigger on construction (including single-provider with trigger_rule.all).
        Dim inv1 As New fake_dataprovider()
        Dim inv2 As New fake_dataprovider()
        assertion.is_false(wait_watch_trigger(New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.one, inv1, inv2), 60))
        assertion.is_false(wait_watch_trigger(New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, inv1, inv2), 60))
        assertion.is_false(wait_watch_trigger(New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, inv1), 60))

        ' Single pre-valid provider triggers once under both trigger_rule.one and trigger_rule.all.
        Dim single_valid As New fake_dataprovider()
        single_valid.fire(10)
        Dim ws_one As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.one, single_valid)
        assertion.is_true(wait_watch_trigger(ws_one, 5000))
        assertion.is_false(wait_watch_trigger(ws_one, 60))
        Dim ws_all As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, single_valid)
        assertion.is_true(wait_watch_trigger(ws_all, 5000))
        assertion.is_false(wait_watch_trigger(ws_all, 60))

        ' trigger_rule.one with one or both providers pre-valid triggers once immediately.
        Dim o1 As New fake_dataprovider()
        Dim o2 As New fake_dataprovider()
        o1.fire(10)
        Dim w_one_partial As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.one, o1, o2)
        assertion.is_true(wait_watch_trigger(w_one_partial, 5000))
        assertion.is_false(wait_watch_trigger(w_one_partial, 60))
        o2.fire(20)
        Dim w_one_both As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.one, o1, o2)
        assertion.is_true(wait_watch_trigger(w_one_both, 5000))
        assertion.is_false(wait_watch_trigger(w_one_both, 60))

        ' trigger_rule.all with only one pre-valid provider does not trigger until the other fires.
        Dim ap1 As New fake_dataprovider()
        Dim ap2 As New fake_dataprovider()
        ap1.fire(10)
        Dim w_all_partial As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, ap1, ap2)
        assertion.is_false(wait_watch_trigger(w_all_partial, 60))
        ap2.fire(15)
        assertion.is_true(wait_watch_trigger(w_all_partial, 5000))

        ' trigger_rule.all with all providers pre-valid triggers once and requires all inputs to advance past max tick.
        Dim a1 As New fake_dataprovider()
        Dim a2 As New fake_dataprovider()
        a1.fire(10)
        a2.fire(20)
        Dim w_all_ready As New dataprovider_datawatcher(dataprovider_datawatcher.trigger_rule.all, a1, a2)
        assertion.is_true(wait_watch_trigger(w_all_ready, 5000))
        assertion.is_false(wait_watch_trigger(w_all_ready, 60))
        a1.fire(30)
        assertion.is_false(wait_watch_trigger(w_all_ready, 60))
        a2.fire(20)
        assertion.is_false(wait_watch_trigger(w_all_ready, 60))
        a2.fire(40)
        assertion.is_true(wait_watch_trigger(w_all_ready, 5000))

        ' combine_dataprovider over already-valid providers becomes valid without a second update.
        For Each r As dataprovider_datawatcher.trigger_rule In {dataprovider_datawatcher.trigger_rule.one,
                                                                dataprovider_datawatcher.trigger_rule.all}
            Dim cdp As New combine_dataprovider(Of String)(
                r,
                Function(ByVal dps() As idataprovider) As String
                    Return strcat(dps(0).last_updated_ticks(), ":", dps(1).last_updated_ticks())
                End Function,
                a1,
                a2)
            Try
                assertion.is_true(sleep_wait_until(Function() cdp.valid(), 1, 5000))
                assertion.equal(cdp.get(), "30:40")
            Finally
                cdp.expire()
                cdp.waitfor_stop()
            End Try
        Next
    End Sub

    <test>
    Private Shared Sub trigger_datawatcher_concurrent_watch_does_not_double_release()
        Dim r As New ref(Of singleentry)()
        assertion.is_false(r.mark_not_in_use())
        assertion.is_true(r.mark_in_use())
        assertion.is_true(r.mark_not_in_use())
        assertion.is_false(r.mark_not_in_use())

        For iter As Int32 = 0 To 15
            Dim w As New trigger_datawatcher(20)
            Dim exp As expiration_controller.settable = expiration_controller.settable.[New]()
            Dim ecs(7) As event_comb
            For i As Int32 = 0 To ecs.Length - 1
                ecs(i) = w.watch(exp)
                assert_begin(ecs(i))
            Next
            assertion.is_true(sleep_wait_until(Function() As Boolean
                                                   For i As Int32 = 0 To ecs.Length - 1
                                                       If Not ecs(i).pending() Then
                                                           Return False
                                                       End If
                                                   Next
                                                   Return True
                                               End Function,
                                               1,
                                               seconds_to_milliseconds(10)))
            w.trigger()
            assertion.is_true(sleep_wait_until(Function() As Boolean
                                                   For i As Int32 = 0 To ecs.Length - 1
                                                       If ecs(i).end() Then
                                                           Return True
                                                       End If
                                                   Next
                                                   Return False
                                               End Function,
                                               1,
                                               seconds_to_milliseconds(10)))
            exp.stop()
            If assertion.is_true(sleep_wait_until(Function() As Boolean
                                                      For i As Int32 = 0 To ecs.Length - 1
                                                          If Not ecs(i).end() Then
                                                              Return False
                                                          End If
                                                      Next
                                                      Return True
                                                  End Function,
                                                  1,
                                                  seconds_to_milliseconds(10))) Then
                Dim succeeded As Int32 = 0
                For i As Int32 = 0 To ecs.Length - 1
                    If ecs(i).end_result() Then
                        succeeded += 1
                    End If
                Next
                assertion.equal(succeeded, 1)
            End If
        Next
    End Sub

    Private NotInheritable Class tracking_stream
        Inherits IO.MemoryStream

        Public closed_count As Int32
        Public disposed_count As Int32

        Public Overrides Sub Close()
            closed_count += 1
            MyBase.Close()
        End Sub

        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            If disposing Then
                disposed_count += 1
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Private NotInheritable Class null_ec_stream_dataloader
        Inherits stream_dataloader(Of String)

        Public last_stream As tracking_stream

        Protected Overrides Function create(ByVal localfile As String) As IO.Stream
            last_stream = New tracking_stream()
            Return last_stream
        End Function

        Protected Overrides Function load(ByVal s As IO.Stream, ByVal result As ref(Of String)) As event_comb
            Return Nothing
        End Function
    End Class

    <test>
    Private Shared Sub stream_dataloader_closes_stream_when_inner_load_returns_nothing()
        Dim loader As New null_ec_stream_dataloader()
        Dim r As New ref(Of String)()
        assertion.is_false(async_sync(loader.load("dummy", r)))
        assertion.is_not_null(loader.last_stream)
        assertion.more(loader.last_stream.closed_count, 0)
        assertion.more(loader.last_stream.disposed_count, 0)
    End Sub

    Private Shared Function wait_watch_trigger(ByVal w As idatawatcher, ByVal timeout_ms As Int64) As Boolean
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
        If Not timeslice_sleep_wait_until(Function() +done, timeout_ms) Then
            exp.stop()
            assertion.is_true(timeslice_sleep_wait_until(Function() +done, 5000))
        End If
        Return +result
    End Function

    <test>
    Private Shared Sub localfile_datawatcher_triggers_for_existing_and_newly_created_files()
        Dim existing_file As String = Path.Combine(deploys.temp_folder, guid_str())
        Dim created_file As String = Path.Combine(deploys.temp_folder, guid_str())
        Try
            File.WriteAllText(existing_file, "initial")
            Using w_existing As localfile_datawatcher = localfile_datawatcher.generate(existing_file)
                assertion.is_true(wait_watch_trigger(w_existing, 2000))
            End Using

            File.Delete(created_file)
            Using w_created As localfile_datawatcher = localfile_datawatcher.generate(created_file)
                File.WriteAllText(created_file, "created")
                assertion.is_true(wait_watch_trigger(w_created, 2000))
            End Using
        Finally
            File.Delete(existing_file)
            File.Delete(created_file)
        End Try
    End Sub

    Private NotInheritable Class test_compare_datawatcher
        Inherits compare_datawatcher

        Public Sub New(ByVal field_count As Int32)
            MyBase.New(field_count, 20)
        End Sub
    End Class

    <test>
    Private Shared Sub compare_datawatcher_triggers_on_initial_zero()
        Dim w As New test_compare_datawatcher(2)

        w.field(0, 0)
        assertion.is_true(wait_watch_trigger(w, 5000))

        w.field(0, 0)
        assertion.is_false(wait_watch_trigger(w, 60))

        w.field(0, 1)
        assertion.is_true(wait_watch_trigger(w, 5000))

        w.field(0, 1)
        assertion.is_false(wait_watch_trigger(w, 60))

        w.field(1, 0)
        assertion.is_true(wait_watch_trigger(w, 5000))

        w.field(1, 0)
        assertion.is_false(wait_watch_trigger(w, 60))
    End Sub

    <test>
    Private Shared Sub file_datawatcher_generate_returns_independent_watchers_for_same_file()
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str())
        Try
            File.WriteAllText(f, "initial")
            Dim w1 As idatawatcher = file_datawatcher.generate(f, 20)
            assertion.is_true(wait_watch_trigger(w1, 5000))

            Dim w2 As idatawatcher = file_datawatcher.generate(f, 20)
            assertion.not_reference_equal(w1, w2)
            assertion.is_true(wait_watch_trigger(w2, 5000))

            File.WriteAllText(f, "updated-content")
            assertion.is_true(wait_watch_trigger(w1, 5000))
            assertion.is_true(wait_watch_trigger(w2, 5000))
        Finally
            File.Delete(f)
        End Try
    End Sub

    <test>
    Private Shared Sub localfile_datawatcher_generate_returns_independent_disposable_watchers()
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str())
        Try
            File.WriteAllText(f, "initial")
            Using w1 As localfile_datawatcher = localfile_datawatcher.generate(f),
                  w2 As localfile_datawatcher = localfile_datawatcher.generate(f)
                assertion.not_reference_equal(w1, w2)
                assertion.is_true(wait_watch_trigger(w1, 5000))
                assertion.is_true(wait_watch_trigger(w2, 5000))

                File.WriteAllText(f, "updated-1")
                assertion.is_true(wait_watch_trigger(w1, 5000))
                assertion.is_true(wait_watch_trigger(w2, 5000))

                w1.Dispose()
                w1.Dispose()

                File.WriteAllText(f, "updated-2")
                assertion.is_true(wait_watch_trigger(w2, 5000))
                assertion.is_false(wait_watch_trigger(w1, 100))
            End Using

            Dim dp As dataprovider(Of String) =
                direct_cast(Of dataprovider(Of String))(localfile_content_dataprovider.generate(f))
            assertion.is_true(timeslice_sleep_wait_until(Function() dp.valid(), 5000))
            assertion.equal(dp.get(), "updated-2")
            dp.expire()
            dp.waitfor_stop()
            assertion.is_true(dp.expired())
        Finally
            File.Delete(f)
        End Try
    End Sub

    Private NotInheritable Class failing_trigger_datawatcher
        Inherits trigger_datawatcher

        Public ReadOnly calls As New atomic_int()

        Public Sub New(ByVal interval_ms As Int64)
            MyBase.New(interval_ms)
        End Sub

        Protected Overrides Function run_watch() As event_comb
            calls.increment()
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub trigger_datawatcher_waits_on_failed_run_watch_and_wakes_on_stop()
        Dim w As New failing_trigger_datawatcher(seconds_to_milliseconds(60))
        Dim exp As expiration_controller.settable = expiration_controller.settable.[New]()
        Dim ec As event_comb = w.watch(exp)
        assert_begin(ec)
        Try
            assertion.is_true(sleep_wait_until(Function() (+w.calls) = 1, 1, seconds_to_milliseconds(5)))
            sleep(50)
            assertion.equal(+w.calls, 1)
            assertion.is_false(ec.end())

            exp.stop()
            queue_runner.trigger()
            Using assertion.timelimited_operation(0, 5000)
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
            End Using
            assertion.is_false(ec.end_result())
            assertion.equal(+w.calls, 1)
        Finally
            exp.stop()
            queue_runner.trigger()
            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5)))
        End Try

        Dim w_short As New failing_trigger_datawatcher(20)
        Dim exp2 As expiration_controller.settable = expiration_controller.settable.[New]()
        assertion.is_false(async_sync(w_short.watch(exp2), seconds_to_milliseconds(5)))
        assertion.equal(+w_short.calls, 1)
    End Sub

    Private NotInheritable Class stub_size_time_datawatcher
        Inherits size_time_datawatcher

        Public sz As UInt64
        Public tm As UInt64

        Public Sub New(ByVal interval_ms As Int64)
            MyBase.New(interval_ms)
        End Sub

        Protected Overrides Function info(ByVal sz As ref(Of UInt64), ByVal tm As ref(Of UInt64)) As event_comb
            Return sync_async(Sub()
                                  eva(sz, Me.sz)
                                  eva(tm, Me.tm)
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub size_time_datawatcher_handles_uint64_above_max_int64()
        Dim high As UInt64 = CULng(Int64.MaxValue) + 1UL
        Dim w As New stub_size_time_datawatcher(20) With {
            .sz = high,
            .tm = UInt64.MaxValue
        }
        assertion.is_true(wait_watch_trigger(w, 5000))
        assertion.is_false(wait_watch_trigger(w, 60))

        w.sz = UInt64.MaxValue
        assertion.is_true(wait_watch_trigger(w, 5000))
        assertion.is_false(wait_watch_trigger(w, 60))

        w.tm = high
        assertion.is_true(wait_watch_trigger(w, 5000))
    End Sub

    <test>
    Private Shared Sub file_datawatcher_info_stages_outputs_and_handles_missing_and_cancel()
        Dim info_method As MethodInfo =
            GetType(file_datawatcher).GetMethod("info", BindingFlags.Instance Or BindingFlags.NonPublic)
        assert(Not info_method Is Nothing)

        Dim tmp_file As String = Path.Combine(deploys.temp_folder, guid_str())
        Dim missing_file As String = Path.Combine(deploys.temp_folder, guid_str())
        Try
            File.WriteAllBytes(tmp_file, New Byte() {1, 2, 3, 4, 5})
            Dim fi As New FileInfo(tmp_file)
            Dim expected_sz As UInt64 = CULng(fi.Length())
            Dim expected_tm As UInt64 = CULng(fi.LastWriteTime().Ticks())

            Dim w As idatawatcher = file_datawatcher.generate(tmp_file)
            Dim sz As New ref(Of UInt64)(0UL)
            Dim tm As New ref(Of UInt64)(0UL)
            assertion.is_true(async_sync(DirectCast(info_method.Invoke(w, New Object() {sz, tm}), event_comb)))
            assertion.equal(+sz, expected_sz)
            assertion.equal(+tm, expected_tm)
            assertion.is_true(async_sync(DirectCast(info_method.Invoke(w, New Object() {Nothing, Nothing}), event_comb)))

            Dim w_missing As idatawatcher = file_datawatcher.generate(missing_file)
            sz.set(111UL)
            tm.set(222UL)
            assertion.is_false(async_sync(DirectCast(info_method.Invoke(w_missing, New Object() {sz, tm}), event_comb)))
            assertion.equal(+sz, 111UL)
            assertion.equal(+tm, 222UL)

            Dim cancelled As New System.Collections.Generic.List(Of Tuple(Of ref(Of UInt64), ref(Of UInt64)))()
            For i As Int32 = 0 To 19
                Dim c_sz As New ref(Of UInt64)(111UL)
                Dim c_tm As New ref(Of UInt64)(222UL)
                Dim ec As event_comb = DirectCast(info_method.Invoke(w, New Object() {c_sz, c_tm}), event_comb)
                assert_begin(ec)
                ec.cancellation_control.cancel()
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, seconds_to_milliseconds(5))) Then
                    If Not ec.end_result() Then
                        assertion.equal(+c_sz, 111UL)
                        assertion.equal(+c_tm, 222UL)
                        cancelled.Add(Tuple.Create(c_sz, c_tm))
                    End If
                End If
            Next
            sleep(50)
            For Each item As Tuple(Of ref(Of UInt64), ref(Of UInt64)) In cancelled
                assertion.equal(+item.Item1, 111UL)
                assertion.equal(+item.Item2, 222UL)
            Next
        Finally
            If File.Exists(tmp_file) Then
                File.Delete(tmp_file)
            End If
        End Try
    End Sub

    Private NotInheritable Class blocking_trigger_datawatcher
        Inherits trigger_datawatcher

        Public ReadOnly calls As New atomic_int()
        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Sub New(ByVal interval_ms As Int64)
            MyBase.New(interval_ms)
        End Sub

        Protected Overrides Function run_watch() As event_comb
            calls.increment()
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function
    End Class

    Private NotInheritable Class blocking_size_time_datawatcher
        Inherits size_time_datawatcher

        Public ReadOnly started As New signal_event()
        Public ReadOnly gate As New signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Sub New(ByVal interval_ms As Int64)
            MyBase.New(interval_ms)
        End Sub

        Protected Overrides Function info(ByVal sz As ref(Of UInt64), ByVal tm As ref(Of UInt64)) As event_comb
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         eva(sz, 10UL)
                                         eva(tm, 20UL)
                                         Return goto_end()
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function
    End Class

    <test>
    Private Shared Sub trigger_and_size_time_datawatchers_forward_cancel_and_timeout()
        Dim stopped_exp As expiration_controller.settable = expiration_controller.settable.[New]()
        stopped_exp.stop()
        Dim pre_w As New blocking_trigger_datawatcher(1000)
        assertion.is_false(async_sync(pre_w.watch(stopped_exp)))
        assertion.equal(+pre_w.calls, 0)

        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim tw As New blocking_trigger_datawatcher(seconds_to_milliseconds(60))
            Dim exp1 As expiration_controller.settable = expiration_controller.settable.[New]()
            Dim ec1 As event_comb = tw.watch(exp1)
            Try
                assert_begin(ec1)
                assertion.is_true(tw.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+tw.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec1.cancellation_control.timeout(30)
                Else
                    ec1.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec1.end(), 1, 2000))
                assertion.is_false(ec1.end_result())
                assertion.is_true(sleep_wait_until(Function() (+tw.inner_ec).end(), 1, 2000))
                assertion.is_false((+tw.inner_ec).end_result())
            Finally
                tw.gate.mark()
                exp1.stop()
                If Not (+tw.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+tw.inner_ec).end(), 1, 2000)
                End If
            End Try

            Dim sw As New blocking_size_time_datawatcher(seconds_to_milliseconds(60))
            Dim exp2 As expiration_controller.settable = expiration_controller.settable.[New]()
            Dim ec2 As event_comb = sw.watch(exp2)
            Try
                assert_begin(ec2)
                assertion.is_true(sw.started.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+sw.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec2.cancellation_control.timeout(30)
                Else
                    ec2.cancel()
                End If
                assertion.is_true(sleep_wait_until(Function() ec2.end(), 1, 2000))
                assertion.is_false(ec2.end_result())
                assertion.is_true(sleep_wait_until(Function() (+sw.inner_ec).end(), 1, 2000))
                assertion.is_false((+sw.inner_ec).end_result())
            Finally
                sw.gate.mark()
                exp2.stop()
                If Not (+sw.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+sw.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
