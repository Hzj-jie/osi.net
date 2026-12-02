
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
