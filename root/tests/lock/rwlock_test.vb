
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class rwlock_test
    <Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design",
                                              "CA1001:TypesThatOwnDisposableFieldsShouldBeDisposable")>
    Private NotInheritable Class test_class
        Private ReadOnly l As rwlock
        Private ReadOnly rac As atomic_int
        Private ReadOnly wac As atomic_int
        Private max_rac As Int32
        Private max_wac As Int32
        Private k As String
        Private v As Int32

        Public Sub New()
            l = New rwlock()
            rac = New atomic_int()
            wac = New atomic_int()
            write()
        End Sub

        Private Shared Sub update_max(ByRef target As Int32, ByVal value As Int32)
            While True
                Dim cur As Int32 = atomic.read(target)
                If value <= cur Then
                    Return
                End If
                If Interlocked.CompareExchange(target, value, cur) = cur Then
                    Return
                End If
            End While
        End Sub

        Public Sub read(Optional ByVal on_read As Action = Nothing)
            Using l.scoped_read_lock()
                Dim c As Int32 = rac.increment()
                assert(c > 0)
                update_max(max_rac, c)
                assertion.equal(k.GetHashCode(), v)
                If Not on_read Is Nothing Then
                    on_read()
                End If
                assert(rac.decrement() >= 0)
            End Using
        End Sub

        Public Sub write()
            Dim c As Int32 = wac.increment()
            assert(c > 0)
            update_max(max_wac, c)
            Using l.scoped_write_lock()
                k = guid_str()
                v = k.GetHashCode()
            End Using
            assert(wac.decrement() >= 0)
        End Sub

        Public Function max_concurrent_read() As UInt32
            Return CUInt(atomic.read(max_rac))
        End Function

        Public Function max_concurrent_write() As UInt32
            Return CUInt(atomic.read(max_wac))
        End Function
    End Class

    <test>
    Private Shared Sub multiple_reads_can_happen_at_same_time()
        Dim t As New test_class()
        Using reader1_in As New ManualResetEvent(False), reader2_in As New ManualResetEvent(False)
            Dim pair_done As New zero_reset_event(2)
            managed_thread_pool.push(Sub()
                                         t.read(Sub()
                                                    assertion.is_true(reader1_in.Set())
                                                    assertion.is_true(reader2_in.WaitOne(5000))
                                                End Sub)
                                         pair_done.decrease()
                                     End Sub)
            managed_thread_pool.push(Sub()
                                         assertion.is_true(reader1_in.WaitOne(5000))
                                         t.read(Sub()
                                                    assertion.is_true(reader2_in.Set())
                                                End Sub)
                                         pair_done.decrease()
                                     End Sub)
            pair_done.wait_and_dispose()
        End Using
        Dim zre As New zero_reset_event(101)
        For i As Int32 = 0 To 100
            managed_thread_pool.push(Sub()
                                         For j As Int32 = 0 To 100
                                             t.read()
                                         Next
                                         zre.decrease()
                                     End Sub)
        Next
        zre.wait_and_dispose()
        assertion.more(t.max_concurrent_read(), uint32_1)
    End Sub

    <test>
    <flaky>
    Private Shared Sub multiple_writes_can_not_happen_in_parallel()
        Dim t As New test_class()
        Dim zre As New zero_reset_event(101)
        For i As Int32 = 0 To 100
            managed_thread_pool.push(Sub()
                                         For j As Int32 = 0 To 100
                                             t.write()
                                             t.read()
                                         Next
                                         zre.decrease()
                                     End Sub)
        Next
        zre.wait_and_dispose()
        assertion.more(t.max_concurrent_read(), uint32_1)
        assertion.more(t.max_concurrent_write(), uint32_1)
    End Sub

    Private Sub New()
    End Sub
End Class
