
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections.Generic
Imports System.Reflection
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.lock.slimlock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class sequentiallock_behavior_test
    Private NotInheritable Class lock_holder
        Public l As sequentiallock
    End Class

    Private Shared Function read_assign_token(ByVal holder As lock_holder) As Int32
        Dim lock_field As FieldInfo = GetType(lock_holder).GetField("l", BindingFlags.Instance Or BindingFlags.Public)
        Dim assign_field As FieldInfo = GetType(sequentiallock).GetField("assign_token",
                                                                         BindingFlags.Instance Or BindingFlags.NonPublic)
        assert(Not lock_field Is Nothing AndAlso Not assign_field Is Nothing)
        Return DirectCast(assign_field.GetValue(lock_field.GetValue(holder)), Int32)
    End Function

    <test>
    Private Shared Sub mutual_exclusion_under_contention()
        Dim holder As New lock_holder()
        Dim counter As Int32 = 0
        Dim active As New atomic_int()
        Dim overlap As New atomic_int()
        Const thread_count As Int32 = 8
        Const rounds As Int32 = 500
        Dim threads(thread_count - 1) As Thread
        For t As Int32 = 0 To thread_count - 1
            threads(t) = New Thread(Sub()
                                        For i As Int32 = 0 To rounds - 1
                                            holder.l.wait()
                                            If active.increment() <> 1 Then
                                                overlap.increment()
                                            End If
                                            counter += 1
                                            active.decrement()
                                            holder.l.release()
                                        Next
                                    End Sub)
            threads(t).Start()
        Next
        For Each th As Thread In threads
            th.Join()
        Next
        assertion.equal(+overlap, 0)
        assertion.equal(counter, thread_count * rounds)
    End Sub

    <test>
    Private Shared Sub strict_fifo_ordering()
        Dim holder As New lock_holder()
        Dim order As New List(Of Int32)()
        Const waiter_count As Int32 = 4
        Dim threads(waiter_count - 1) As Thread

        holder.l.wait()
        For i As Int32 = 0 To waiter_count - 1
            Dim id As Int32 = i
            Dim expected_assign As Int32 = i + 2
            threads(i) = New Thread(Sub()
                                        holder.l.wait()
                                        order.Add(id)
                                        holder.l.release()
                                    End Sub)
            threads(i).Start()
            assertion.is_true(timeslice_sleep_wait_until(Function() read_assign_token(holder) = expected_assign,
                                                         seconds_to_milliseconds(5)))
        Next
        holder.l.release()

        For Each th As Thread In threads
            th.Join()
        Next
        assertion.equal(order.Count, waiter_count)
        For i As Int32 = 0 To waiter_count - 1
            assertion.equal(order(i), i)
        Next
    End Sub

    <test>
    Private Shared Sub wraparound_across_max_int32_to_min_int32()
        Dim boxed As ValueType = New sequentiallock()
        Dim assign_field As FieldInfo = GetType(sequentiallock).GetField("assign_token",
                                                                         BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim token_field As FieldInfo = GetType(sequentiallock).GetField("token",
                                                                        BindingFlags.Instance Or BindingFlags.NonPublic)
        assert(Not assign_field Is Nothing AndAlso Not token_field Is Nothing)
        assign_field.SetValue(boxed, max_int32 - 1)
        token_field.SetValue(boxed, max_int32 - 1)

        Dim holder As New lock_holder()
        holder.l = DirectCast(boxed, sequentiallock)

        Dim order As New List(Of Int32)()
        Dim entered As New atomic_int()

        ' Main thread acquires max_int32 - 1 (assign_token becomes max_int32).
        holder.l.wait()
        assertion.equal(read_assign_token(holder), max_int32)

        ' Thread 1 gets max_int32 (assign_token wraps to min_int32).
        Dim t1 As New Thread(Sub()
                                 holder.l.wait()
                                 entered.increment()
                                 order.Add(1)
                                 holder.l.release()
                             End Sub)
        t1.Start()
        assertion.is_true(timeslice_sleep_wait_until(Function() read_assign_token(holder) = min_int32,
                                                     seconds_to_milliseconds(5)))

        ' Thread 2 gets min_int32 (assign_token becomes min_int32 + 1).
        Dim t2 As New Thread(Sub()
                                 holder.l.wait()
                                 entered.increment()
                                 order.Add(2)
                                 holder.l.release()
                             End Sub)
        t2.Start()
        assertion.is_true(timeslice_sleep_wait_until(Function() read_assign_token(holder) = min_int32 + 1,
                                                     seconds_to_milliseconds(5)))

        ' Neither waiter may enter while main thread holds the lock across wraparound.
        sleep(20)
        assertion.equal(+entered, 0)

        holder.l.release()
        t1.Join()
        t2.Join()

        assertion.equal(order.Count, 2)
        assertion.equal(order(0), 1)
        assertion.equal(order(1), 2)

        ' Subsequent acquire/release after wraparound succeeds cleanly.
        holder.l.wait()
        holder.l.release()
    End Sub

    Private Sub New()
    End Sub
End Class
