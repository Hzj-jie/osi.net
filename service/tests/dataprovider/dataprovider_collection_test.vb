
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.dataprovider

Public NotInheritable Class dataprovider_collection_test
    Inherits [case]

    Private Shared ReadOnly lifetime_ms As Int64 = seconds_to_milliseconds(4)

    Private NotInheritable Class fake_datawatcher
        Inherits cd_object(Of fake_datawatcher)
        Implements idatawatcher

        Private Sub New()
            MyBase.New()
        End Sub

        Public Shared Function generate() As idatawatcher
            Return collection.generate("fake-datawatcher://", Function() New fake_datawatcher())
        End Function

        Public Function watch(ByVal exp As expiration_controller) As event_comb Implements idatawatcher.watch
            Dim first As Boolean = True
            Return sync_async(Sub()
                                  If first Then
                                      first = False
                                  Else
                                      assert_waitfor(2 * timeslice_length_ms)
                                  End If
                              End Sub)
        End Function
    End Class

    Private NotInheritable Class fake_datafetcher
        Inherits cd_object(Of fake_datafetcher)
        Implements idatafetcher

        Private Sub New()
            MyBase.New()
        End Sub

        Public Shared Function generate() As idatafetcher
            Return collection.generate("fake-datafetcher://", Function() New fake_datafetcher())
        End Function

        Public Function fetch(ByVal localfile As String) As event_comb Implements idatafetcher.fetch
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class fake_dataloader
        Implements idataloader(Of Byte)

        Public Shared ReadOnly instance As fake_dataloader

        Private Sub New()
        End Sub

        Shared Sub New()
            instance = New fake_dataloader()
        End Sub

        Public Function load(ByVal localfile As String, ByVal result As ref(Of Byte)) As event_comb _
                            Implements idataloader(Of Byte).load
            Return sync_async(Function() eva(result, 0))
        End Function
    End Class

    Private NotInheritable Class fake_dataprovider
        Inherits dataprovider(Of Byte)

        Private Sub New()
            MyBase.New(fake_datawatcher.generate(), fake_datafetcher.generate(), fake_dataloader.instance)
        End Sub

        Public Shared Function generate() As idataprovider
            Return collection.generate("fake-dataprovider://", Function() New fake_dataprovider())
        End Function
    End Class

    Public Overrides Function reserved_processors() As Int16
        Return CShort(Environment.ProcessorCount())
    End Function

    Public Overrides Function run() As Boolean
        Using garbage_collector.force_aggressive_collecting
            collection.start_auto_cleanup(lifetime_ms)
            timeslice_sleep_wait_until(Function() collection.dataprovider_count() = 0, lifetime_ms << 1)
            assertion.equal(collection.dataprovider_count(), uint32_0)

            Dim wc As UInt32 = fake_datawatcher.constructed()
            Dim fc As UInt32 = fake_datafetcher.constructed()
            Dim wd As UInt32 = fake_datawatcher.destructed()
            Dim fd As UInt32 = fake_datafetcher.destructed()

            Dim i As idataprovider = fake_dataprovider.generate()
            assertion.equal(collection.dataprovider_count(), uint32_1)
            timeslice_sleep_wait_until(Function() i.valid(), lifetime_ms >> 2)
            assertion.is_true(i.valid())
            assertion.equal(fake_datawatcher.constructed(), wc + uint32_1)
            assertion.equal(fake_datafetcher.constructed(), fc + uint32_1)
            assertion.equal(fake_datawatcher.destructed(), wd)
            assertion.equal(fake_datafetcher.destructed(), fd)
            GC.KeepAlive(i)
            i = Nothing
            sleep(lifetime_ms << 1)
            assertion.equal(collection.dataprovider_count(), uint32_0)
            assertion.equal(fake_datawatcher.constructed(), wc + uint32_1)
            assertion.equal(fake_datafetcher.constructed(), fc + uint32_1)
            expectation.happening(Function() As Boolean
                                      garbage_collector.repeat_collect()
                                      Return fake_datawatcher.destructed() = wd + uint32_1
                                  End Function)
            expectation.happening(Function() As Boolean
                                      garbage_collector.repeat_collect()
                                      Return fake_datafetcher.destructed() = fd + uint32_1
                                  End Function)

            i = fake_dataprovider.generate()
            assertion.equal(collection.dataprovider_count(), uint32_1)
            timeslice_sleep_wait_until(Function() i.valid(), lifetime_ms >> 2)
            assertion.is_true(i.valid())
            expectation.equal(fake_datawatcher.constructed(), wc + uint32_2)
            expectation.equal(fake_datafetcher.constructed(), fc + uint32_2)
            expectation.equal(fake_datawatcher.destructed(), wd + uint32_1)
            expectation.equal(fake_datafetcher.destructed(), fd + uint32_1)
            GC.KeepAlive(i)
            i = Nothing
            sleep(0)
            garbage_collector.repeat_collect()
            assertion.equal(collection.dataprovider_count(), uint32_1)
            expectation.equal(fake_datawatcher.constructed(), wc + uint32_2)
            expectation.equal(fake_datafetcher.constructed(), fc + uint32_2)
            expectation.equal(fake_datawatcher.destructed(), wd + uint32_1)
            expectation.equal(fake_datafetcher.destructed(), fd + uint32_1)

            sleep(lifetime_ms << 1)
            garbage_collector.repeat_collect()
            assertion.equal(collection.dataprovider_count(), uint32_0)
            expectation.equal(fake_datawatcher.constructed(), wc + uint32_2)
            expectation.equal(fake_datafetcher.constructed(), fc + uint32_2)
            expectation.happening(Function() As Boolean
                                      garbage_collector.repeat_collect()
                                      Return fake_datawatcher.destructed() = wd + uint32_2
                                  End Function)
            expectation.happening(Function() As Boolean
                                      garbage_collector.repeat_collect()
                                      Return fake_datafetcher.destructed() = fd + uint32_2
                                  End Function)

            collection.stop_auto_cleanup()
            collection.waitfor_auto_cleanup_stop()
            concurrent_stop_auto_cleanup_case()
        End Using
        stop_auto_cleanup_wakes_long_interval_promptly()
        Return True
    End Function

    Private Shared Sub stop_auto_cleanup_wakes_long_interval_promptly()
        collection.stop_auto_cleanup()
        collection.waitfor_auto_cleanup_stop()
        collection.start_auto_cleanup(minutes_to_milliseconds(60))
        sleep(20)
        Using assertion.timelimited_operation(0, 5000)
            collection.stop_auto_cleanup()
            collection.waitfor_auto_cleanup_stop()
        End Using
    End Sub

    Private Shared Sub concurrent_stop_auto_cleanup_case()
        Const rounds As Int32 = 32
        Const workers As Int32 = 8
        collection.stop_auto_cleanup()
        For r As Int32 = 0 To rounds - 1
            collection.start_auto_cleanup(2)
            Using gate As New ManualResetEventSlim(False)
                Using ready As New CountdownEvent(workers)
                    Dim threads(workers - 1) As Thread
                    For i As Int32 = 0 To workers - 1
                        threads(i) = New Thread(Sub()
                                                    ready.Signal()
                                                    gate.Wait()
                                                    collection.stop_auto_cleanup()
                                                End Sub)
                        threads(i).Start()
                    Next
                    ready.Wait()
                    gate.Set()
                    For i As Int32 = 0 To workers - 1
                        threads(i).Join()
                    Next
                End Using
            End Using
            collection.waitfor_auto_cleanup_stop()
        Next
    End Sub
End Class

<osi.root.utt.attributes.test>
Public NotInheritable Class dataprovider_collection_generate_test
    Private NotInheritable Class stub_dataprovider
        Implements idataprovider

        Private ReadOnly keep_fresh As Boolean
        Private expired_flag As Int32
        Public expire_calls As Int32

        Public Sub New(Optional ByVal keep_fresh As Boolean = True)
            Me.keep_fresh = keep_fresh
        End Sub

        Public Function last_refered_ticks() As Int64 Implements idataprovider.last_refered_ticks
            Return If(keep_fresh, nowadays.ticks(), 0L)
        End Function

        Public Function last_updated_ticks() As Int64 Implements idataprovider.last_updated_ticks
            Return 1L
        End Function

        Public Function get_object() As Object Implements idataprovider.get_object
            Return Nothing
        End Function

        Public Function valid() As Boolean Implements idataprovider.valid
            Return Not expired()
        End Function

        Public Sub expire() Implements idataprovider.expire
            Interlocked.Increment(expire_calls)
            Interlocked.Exchange(expired_flag, 1)
        End Sub

        Public Function expired() As Boolean Implements idataprovider.expired
            Return atomic.read(expired_flag) <> 0
        End Function

        Public Sub register_update_event(Of T)(ByVal v As T, ByVal a As Action(Of T)) _
                                              Implements idataprovider.register_update_event
        End Sub
    End Class

    Private Shared Function new_collection() As Object
        Dim t As Type = GetType(collection).Assembly.GetType("osi.service.dataprovider.dataprovider_collection")
        assert(Not t Is Nothing)
        Return Activator.CreateInstance(t, True)
    End Function

    Private Shared Function call_generate(ByVal col As Object,
                                          ByVal key As String,
                                          ByVal ctor As Func(Of idataprovider)) As idataprovider
        Dim m As System.Reflection.MethodInfo =
            col.GetType().GetMethod("generate", New Type() {GetType(String), GetType(Func(Of idataprovider))})
        assert(Not m Is Nothing)
        Return DirectCast(m.Invoke(col, New Object() {key, ctor}), idataprovider)
    End Function

    <osi.root.utt.attributes.test>
    Private Shared Sub generate_replaces_expired_and_expires_concurrent_losers()
        Dim col As Object = new_collection()
        Dim p1 As New stub_dataprovider()
        Dim p2 As New stub_dataprovider()
        assertion.reference_equal(call_generate(col, "k", Function() p1), p1)
        assertion.reference_equal(call_generate(col, "k", Function()
                                                              assertion.is_true(False)
                                                              Return p2
                                                          End Function),
                                  p1)
        p1.expire()
        assertion.reference_equal(call_generate(col, "k", Function() p2), p2)
        assertion.is_false(p2.expired())

        ' Concurrent generate must expire every losing speculative instance.
        Const workers As Int32 = 8
        Dim created(workers - 1) As stub_dataprovider
        Dim returned(workers - 1) As idataprovider
        Using ready As New CountdownEvent(workers)
            Using gate As New ManualResetEventSlim(False)
                Dim threads(workers - 1) As Thread
                For i As Int32 = 0 To workers - 1
                    Dim idx As Int32 = i
                    threads(idx) = New Thread(
                        Sub()
                            returned(idx) = call_generate(col,
                                                          "race",
                                                          Function() As idataprovider
                                                              Dim inst As New stub_dataprovider()
                                                              created(idx) = inst
                                                              ready.Signal()
                                                              gate.Wait()
                                                              Return inst
                                                          End Function)
                        End Sub)
                    threads(idx).Start()
                Next
                assertion.is_true(ready.Wait(5000))
                gate.Set()
                For i As Int32 = 0 To workers - 1
                    threads(i).Join()
                Next
            End Using
        End Using

        Dim winner As idataprovider = returned(0)
        assertion.is_not_null(winner)
        assertion.is_false(winner.expired())
        Dim losers As Int32 = 0
        For i As Int32 = 0 To workers - 1
            assertion.reference_equal(returned(i), winner)
            If Object.ReferenceEquals(created(i), winner) Then
                assertion.equal(atomic.read(created(i).expire_calls), 0)
            Else
                losers += 1
                assertion.is_true(created(i).expired())
                assertion.equal(atomic.read(created(i).expire_calls), 1)
            End If
        Next
        assertion.equal(losers, workers - 1)

        ' Also exercise public collection.generate after expire().
        Dim pub_key As String = strcat("dp-gen-test://", guid_str())
        Dim pub1 As New stub_dataprovider()
        Dim pub2 As New stub_dataprovider()
        assertion.reference_equal(collection.generate(pub_key, Function() pub1), pub1)
        pub1.expire()
        assertion.reference_equal(collection.generate(pub_key, Function() pub2), pub2)
        assertion.is_false(pub2.expired())
        pub2.expire()
    End Sub

    <osi.root.utt.attributes.test>
    Private Shared Sub auto_cleanup_preserves_replaced_live_provider()
        Dim col As Object = new_collection()
        Dim start_m As System.Reflection.MethodInfo = col.GetType().GetMethod("start_auto_cleanup")
        Dim stop_m As System.Reflection.MethodInfo = col.GetType().GetMethod("stop_auto_cleanup")
        Dim wait_m As System.Reflection.MethodInfo = col.GetType().GetMethod("waitfor_auto_cleanup_stop")
        assert(Not start_m Is Nothing AndAlso Not stop_m Is Nothing AndAlso Not wait_m Is Nothing)

        start_m.Invoke(col, New Object() {2L})
        Try
            For i As Int32 = 0 To 31
                Dim key As String = strcat("replace_", i)
                Dim old_p As New stub_dataprovider(keep_fresh:=False)
                Dim live_p As New stub_dataprovider(keep_fresh:=True)
                assertion.reference_equal(call_generate(col, key, Function() old_p), old_p)
                old_p.expire()
                assertion.reference_equal(call_generate(col, key, Function() live_p), live_p)
                sleep(5)
                assertion.reference_equal(call_generate(col, key, Function() New stub_dataprovider()), live_p)
                assertion.is_false(live_p.expired())
            Next
        Finally
            stop_m.Invoke(col, Nothing)
            wait_m.Invoke(col, Nothing)
        End Try
        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
