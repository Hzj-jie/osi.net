
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.utt

Public NotInheritable Class duallock_test
    Inherits multithreading_case_wrapper

    Private Shared Shadows Function threadcount() As Int32
        Return (4 << (If(isreleasebuild(), 1, 0)))
    End Function

    Private Shared Function round() As Int64
        Return (128 << (If(isreleasebuild(), 2, 0)))
    End Function

    Public Sub New()
        MyBase.New(repeat(New duallock_case(), round()), threadcount())
    End Sub

    Private NotInheritable Class duallock_case
        Inherits random_run_case

        Private l As duallock
        Private test_string As String = Nothing

        Public Sub New()
            MyBase.New()
            insert_call(0.5, AddressOf read)
            insert_call(0.5, AddressOf write)
        End Sub

        Private Shared Sub _sleep()
            sleep(rnd_int(0, CInt(2 * timeslice_length_ms)))
        End Sub

        Private Function write() As Boolean
            If rnd(0, 1) < 0.2 Then
                l.writer_wait()
                _sleep()
                test_string = guid_str()
                _sleep()
                l.writer_release()
            Else
                _sleep()
                _sleep()
            End If
            Return True
        End Function

        Private Function read() As Boolean
            l.reader_wait()
            Dim s As String = Nothing
            copy(s, test_string)
            _sleep()
            assertion.equal(s, test_string)
            _sleep()
            assertion.equal(s, test_string)
            l.reader_release()
            Return True
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class duallock_contention_test
    <attributes.test>
    Private Shared Sub writer_and_reader_mutual_exclusion_under_tight_contention()
        Dim l As duallock = Nothing
        Dim active_readers As Int32 = 0
        Dim active_writers As Int32 = 0
        Const reader_threads As Int32 = 4
        Const writer_threads As Int32 = 2
        Const iterations As Int32 = 2000

        Dim threads(reader_threads + writer_threads - 1) As Thread
        For i As Int32 = 0 To reader_threads - 1
            threads(i) = New Thread(Sub()
                                        For k As Int32 = 0 To iterations - 1
                                            l.reader_wait()
                                            Interlocked.Increment(active_readers)
                                            assertion.equal(atomic.read(active_writers), 0)
                                            Interlocked.Decrement(active_readers)
                                            l.reader_release()
                                        Next
                                    End Sub)
        Next
        For i As Int32 = 0 To writer_threads - 1
            threads(reader_threads + i) = New Thread(Sub()
                                                         For k As Int32 = 0 To iterations - 1
                                                             l.writer_wait()
                                                             assertion.equal(atomic.read(active_readers), 0)
                                                             assertion.equal(Interlocked.Increment(active_writers), 1)
                                                             assertion.equal(atomic.read(active_readers), 0)
                                                             assertion.equal(Interlocked.Decrement(active_writers), 0)
                                                             l.writer_release()
                                                         Next
                                                     End Sub)
        Next
        For i As Int32 = 0 To threads.Length - 1
            threads(i).Start()
        Next
        For i As Int32 = 0 To threads.Length - 1
            assertion.is_true(threads(i).Join(30000))
        Next
        assertion.equal(atomic.read(active_readers), 0)
        assertion.equal(atomic.read(active_writers), 0)
    End Sub

    Private Sub New()
    End Sub
End Class
