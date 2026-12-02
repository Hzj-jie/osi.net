
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports System.Threading
Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.dataprovider

Public NotInheritable Class dataprovider_test
    Inherits [case]

    Private Shared ReadOnly ds() As String = {"first text",
                                              "second text",
                                              "third text",
                                              "forth text"}

    Private Overloads Shared Function run(ByVal ctor As Func(Of String, idataprovider)) As Boolean
        assert(Not ctor Is Nothing)
        Dim filename As String = Path.Combine(deploys.temp_folder, guid_str())
        File.Delete(filename)
        Dim sz As Int64 = collection.dataprovider_count()
        Dim dp As dataprovider(Of String) = cast(Of dataprovider(Of String))(ctor(filename))
        Try
            assertion.equal(collection.dataprovider_count(), sz + 1)
            assertion.is_false(dp.valid())
            For i As Int32 = 0 To array_size_i(ds) - 1
                Dim expected As String = ds(i)
                File.WriteAllText(filename, expected)
                assertion.is_true(sleep_wait_until(Function() dp.valid() AndAlso strsame(dp.get(), expected),
                                                   10,
                                                   seconds_to_milliseconds(10)))
                If assertion.is_true(dp.valid()) Then
                    assertion.equal(dp.get(), expected)
                End If
            Next
            File.Delete(filename)
            If assertion.is_true(dp.valid()) Then
                assertion.equal(dp.get(), ds(array_size_i(ds) - 1))
            End If
            Return True
        Finally
            dp.expire()
            dp.waitfor_stop()
            File.Delete(filename)
        End Try
    End Function

    Public Overrides Function reserved_processors() As Int16
        Return CShort(Environment.ProcessorCount())
    End Function

    Public Overrides Function run() As Boolean
        collection.stop_auto_cleanup()
        collection.waitfor_auto_cleanup_stop()
        Return run(Function(ByVal filename As String) file_content_dataprovider.generate(filename, 500)) AndAlso
               run(Function(ByVal filename As String) localfile_content_dataprovider.generate(filename))
    End Function
End Class

<test>
Public NotInheritable Class dataprovider_publication_test
    Private NotInheritable Class payload
        Public ReadOnly a As Int64
        Public ReadOnly b As Int64
        Public ReadOnly c As Int64
        Public ReadOnly tag As String

        Public Sub New(ByVal seq As Int64)
            Me.a = seq
            Me.b = seq * 2
            Me.c = seq * 3
            Me.tag = Convert.ToString(seq)
        End Sub
    End Class

    Private NotInheritable Class manual_watcher
        Implements idatawatcher

        Private ReadOnly ev As New AutoResetEvent(False)
        Private ReadOnly done As New ManualResetEvent(False)

        Public Sub trigger()
            ev.Set()
        End Sub

        Public Sub wait_done()
            assertion.is_true(done.WaitOne(CInt(seconds_to_milliseconds(5))))
        End Sub

        Public Sub close()
            ev.Close()
            done.Close()
        End Sub

        Public Function watch(ByVal exp As expiration_controller) As event_comb Implements idatawatcher.watch
            Return New event_comb(Function() As Boolean
                                      If exp.expired() Then
                                          done.Set()
                                          Return False
                                      End If
                                      Return waitfor(ev, 50) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      If exp.expired() Then
                                          done.Set()
                                          Return False
                                      End If
                                      Return goto_end()
                                  End Function)
        End Function
    End Class

    Private NotInheritable Class noop_fetcher
        Implements idatafetcher

        Public Function fetch(ByVal localfile As String) As event_comb Implements idatafetcher.fetch
            Return event_comb.succeeded()
        End Function
    End Class

    Private NotInheritable Class counting_loader
        Implements idataloader(Of payload)

        Private seq As Int64 = 0

        Public Function count() As Int64
            Return Interlocked.Read(seq)
        End Function

        Public Function load(ByVal localfile As String,
                             ByVal result As ref(Of payload)) As event_comb Implements idataloader(Of payload).load
            Dim next_seq As Int64 = Interlocked.Increment(seq)
            Return New event_comb(Function() As Boolean
                                      Return eva(result, New payload(next_seq)) AndAlso
                                             goto_end()
                                  End Function)
        End Function
    End Class

    <test>
    Private Shared Sub concurrent_valid_get_and_timestamps_observe_consistent_publication()
        Dim start_ticks As Int64 = nowadays.ticks()
        Dim watcher As New manual_watcher()
        Dim loader As New counting_loader()
        Dim dp As New dataprovider(Of payload)(watcher, New noop_fetcher(), loader)
        Dim stop_readers As New singleentry()
        Dim observed_valid As New atomic_int64()
        Dim readers(3) As Thread
        Try
            assertion.is_false(dp.valid())
            assertion.equal(dp.last_updated_ticks(), 0L)

            For i As Int32 = 0 To readers.Length - 1
                readers(i) = New Thread(Sub()
                                            Dim prev_lu As Int64 = 0
                                            While stop_readers.not_in_use()
                                                If dp.valid() Then
                                                    Dim v As payload = dp.get()
                                                    assertion.is_not_null(v)
                                                    assertion.more(v.a, 0L)
                                                    assertion.equal(v.b, v.a * 2)
                                                    assertion.equal(v.c, v.a * 3)
                                                    assertion.equal(v.tag, Convert.ToString(v.a))
                                                    Dim lu As Int64 = dp.last_updated_ticks()
                                                    assertion.more(lu, 0L)
                                                    assertion.more_or_equal(lu, prev_lu)
                                                    prev_lu = lu
                                                    observed_valid.increment()
                                                End If
                                                assertion.more_or_equal(dp.last_refered_ticks(), start_ticks)
                                            End While
                                        End Sub)
                readers(i).Start()
            Next

            For target As Int64 = 1 To 100
                Dim expected As Int64 = target
                watcher.trigger()
                assertion.is_true(sleep_wait_until(Function() As Boolean
                                                       Return dp.valid() AndAlso dp.get().a >= expected
                                                   End Function,
                                                   1,
                                                   seconds_to_milliseconds(5)))
            Next

            stop_readers.mark_in_use()
            For i As Int32 = 0 To readers.Length - 1
                readers(i).Join()
            Next
            assertion.more(+observed_valid, 0L)
            assertion.is_true(dp.valid())
            assertion.more_or_equal(dp.get().a, 100L)
        Finally
            stop_readers.mark_in_use()
            For i As Int32 = 0 To readers.Length - 1
                If Not readers(i) Is Nothing AndAlso readers(i).IsAlive() Then
                    readers(i).Join()
                End If
            Next
            dp.expire()
            watcher.trigger()
            watcher.wait_done()
            dp.waitfor_stop()
            watcher.close()
        End Try
    End Sub

    <test>
    Private Shared Sub expire_wakes_long_interval_trigger_datawatcher_promptly()
        Dim dp As New dataprovider(Of payload)(New trigger_datawatcher(minutes_to_milliseconds(60)),
                                               New noop_fetcher(),
                                               New counting_loader())
        sleep(20)
        Using assertion.timelimited_operation(0, 5000)
            dp.expire()
            dp.waitfor_stop()
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
