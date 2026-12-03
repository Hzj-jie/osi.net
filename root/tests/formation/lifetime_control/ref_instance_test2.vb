
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class ref_instance_test2
    Private NotInheritable Class cycle_item
        Public ReadOnly cycle As Int32

        Public Sub New(ByVal cycle As Int32)
            Me.cycle = cycle
        End Sub
    End Class

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Sub create_and_abandon_second_cycle(ByVal c1 As atomic_int, ByVal c2 As atomic_int)
        Dim next_cycle As Int32 = 0
        Dim r As ref_instance(Of cycle_item) = ref_instance.[New](
            Function() As cycle_item
                next_cycle += 1
                Return New cycle_item(next_cycle)
            End Function,
            ref:=uint32_1,
            disposer:=Sub(ByVal x As cycle_item)
                          If x.cycle = 1 Then
                              c1.increment()
                          ElseIf x.cycle = 2 Then
                              c2.increment()
                          End If
                      End Sub)
        assertion.equal(r.unref(), uint32_0)
        assertion.equal(r.ref(), uint32_1)
        assertion.is_not_null(r.get())
        assertion.equal(r.get().cycle, 2)
    End Sub

    <test>
    Private Shared Sub multi_cycle_ref_unref_disposes_each_instance()
        Dim created_count As Int32 = 0
        Dim disposed_count As Int32 = 0
        Dim created_events As Int32 = 0
        Dim disposed_events As Int32 = 0
        Dim r As ref_instance(Of cycle_item) = Nothing
        r = ref_instance.[New](
            Function() As cycle_item
                created_count += 1
                Return New cycle_item(created_count)
            End Function,
            ref:=uint32_0,
            disposer:=Sub(ByVal x As cycle_item)
                          assertion.is_not_null(x)
                          assertion.equal(object_compare(x, r.get()), 0)
                          disposed_count += 1
                          assertion.equal(x.cycle, disposed_count)
                      End Sub)
        AddHandler r.created, Sub()
                                  created_events += 1
                              End Sub
        AddHandler r.disposed, Sub()
                                   disposed_events += 1
                               End Sub

        assertion.is_null(r.get())
        assertion.is_false(r.referred())

        Dim prev As cycle_item = Nothing
        For c As Int32 = 1 To 3
            assertion.equal(r.ref(), uint32_1)
            Dim cur As cycle_item = r.get()
            assertion.is_not_null(cur)
            assertion.equal(cur.cycle, c)
            assertion.is_false(Object.ReferenceEquals(prev, cur))
            prev = cur

            assertion.equal(r.ref(), uint32_2)
            assertion.equal(r.unref(), uint32_1)
            assertion.equal(disposed_count, c - 1)
            assertion.equal(r.unref(), uint32_0)
            assertion.equal(disposed_count, c)
            assertion.equal(created_events, c)
            assertion.equal(disposed_events, c)
            assertion.is_null(r.get())
        Next
    End Sub

    <test>
    Private Shared Sub should_release_object_in_finalize_after_reuse_cycle()
        Dim c1 As New atomic_int()
        Dim c2 As New atomic_int()
        For i As Int32 = 0 To 10000
            create_and_abandon_second_cycle(c1, c2)
            assertion.equal(+c1, i + 1)
            garbage_collector.waitfor_collect()
            If +c2 > 0 Then
                Return
            End If
        Next
        garbage_collector.waitfor_collect()
        assertion.more(+c2, 0)
    End Sub

    <test>
    Private Shared Sub should_release_object_in_finalize()
        garbage_collector.repeat_collect()
        Dim base_constructed As UInt32 = cd_object(Of joint_type(Of ref_instance_test2, _0)).constructed()
        Dim base_disposed As UInt32 = cd_object(Of joint_type(Of ref_instance_test2, _0)).disposed()
        For i As Int32 = 0 To 10000
            Dim r As ref_instance(Of cd_object(Of joint_type(Of ref_instance_test2, _0))) = ref_instance.[New](Function() As cd_object(Of joint_type(Of ref_instance_test2, _0))
                                                                                                                   Return New cd_object(Of joint_type(Of ref_instance_test2, _0))()
                                                                                                               End Function)
            r.ref()
            assertion.equal(cd_object(Of joint_type(Of ref_instance_test2, _0)).constructed(),
                            base_constructed + CUInt(i + 1))
            r = Nothing
            garbage_collector.waitfor_collect()
            If cd_object(Of joint_type(Of ref_instance_test2, _0)).disposed() > base_disposed Then
                Return
            End If
        Next
        garbage_collector.waitfor_collect()

        assertion.more(cd_object(Of joint_type(Of ref_instance_test2, _0)).disposed(), base_disposed)
    End Sub

    <test>
    Private Shared Sub throwing_new_rolls_back_ref_count_and_releases_lock()
        Dim calls As Int32 = 0
        Dim r As ref_instance(Of cycle_item) = ref_instance.[New](
            Function() As cycle_item
                calls += 1
                If calls = 1 Then
                    Throw New InvalidOperationException("ctor failed")
                End If
                Return New cycle_item(calls)
            End Function,
            ref:=uint32_0,
            disposer:=Sub(ByVal x As cycle_item)
                      End Sub)
        Dim caught As Boolean = False
        Try
            r.ref()
        Catch ex As InvalidOperationException
            caught = True
        End Try
        assertion.is_true(caught)
        assertion.equal(r.ref_count(), uint32_0)
        assertion.is_null(r.get())

        Dim other_ref As UInt32 = 0
        Dim other_cycle As Int32 = 0
        Dim t As New Thread(Sub()
                                other_ref = r.ref()
                                Dim item As cycle_item = r.get()
                                If Not item Is Nothing Then
                                    other_cycle = item.cycle
                                End If
                                assertion.equal(r.unref(), uint32_0)
                            End Sub)
        t.Start()
        assertion.is_true(t.Join(5000))
        assertion.equal(other_ref, uint32_1)
        assertion.equal(other_cycle, 2)
        assertion.equal(r.ref_count(), uint32_0)
        assertion.is_null(r.get())
    End Sub

    <test>
    Private Shared Sub throwing_disposed_handler_releases_lock()
        Dim created As Int32 = 0
        Dim disposed As Int32 = 0
        Dim event_calls As Int32 = 0
        Dim r As ref_instance(Of cycle_item) = ref_instance.[New](
            Function() As cycle_item
                created += 1
                Return New cycle_item(created)
            End Function,
            ref:=uint32_1,
            disposer:=Sub(ByVal x As cycle_item)
                          disposed += 1
                      End Sub)
        AddHandler r.disposed, Sub()
                                   event_calls += 1
                                   If event_calls = 1 Then
                                       Throw New InvalidOperationException("disposed event failed")
                                   End If
                               End Sub
        Dim caught As Boolean = False
        Try
            r.unref()
        Catch ex As InvalidOperationException
            caught = True
        End Try
        assertion.is_true(caught)
        assertion.equal(r.ref_count(), uint32_0)
        assertion.is_null(r.get())

        Dim other_ref As UInt32 = 0
        Dim other_cycle As Int32 = 0
        Dim t As New Thread(Sub()
                                other_ref = r.ref()
                                Dim item As cycle_item = r.get()
                                If Not item Is Nothing Then
                                    other_cycle = item.cycle
                                End If
                                assertion.equal(r.unref(), uint32_0)
                            End Sub)
        t.Start()
        assertion.is_true(t.Join(5000))
        assertion.equal(other_ref, uint32_1)
        assertion.equal(other_cycle, 2)
        assertion.equal(disposed, 2)
        assertion.equal(event_calls, 2)
        assertion.equal(r.ref_count(), uint32_0)
        assertion.is_null(r.get())
    End Sub

    <test>
    Private Shared Sub try_get_and_getters_are_atomic_and_preserve_output()
        Dim sentinel As New cycle_item(999)
        Dim next_cycle As Int32 = 0
        Dim disposed As Int32 = 0
        Dim r As ref_instance(Of cycle_item) = ref_instance.[New](
            Function() As cycle_item
                Return New cycle_item(Interlocked.Increment(next_cycle))
            End Function,
            ref:=uint32_0,
            disposer:=Sub(ByVal x As cycle_item)
                          assertion.is_not_null(x)
                          Interlocked.Increment(disposed)
                      End Sub)
        Dim g As getter(Of cycle_item) = r.getter()
        Dim ag As getter(Of cycle_item) = r.assert_getter()

        Dim out_item As cycle_item = sentinel
        assertion.is_false(r.get(out_item))
        assertion.reference_equal(out_item, sentinel)
        assertion.is_false(g.get(out_item))
        assertion.reference_equal(out_item, sentinel)

        assertion.equal(r.ref(), uint32_1)
        assertion.is_true(r.get(out_item))
        assertion.equal(out_item.cycle, 1)
        out_item = sentinel
        assertion.is_true(g.get(out_item))
        assertion.equal(out_item.cycle, 1)
        out_item = sentinel
        assertion.is_true(ag.get(out_item))
        assertion.equal(out_item.cycle, 1)

        assertion.equal(r.unref(), uint32_0)
        out_item = sentinel
        assertion.is_false(r.get(out_item))
        assertion.reference_equal(out_item, sentinel)
        assertion.is_false(g.get(out_item))
        assertion.reference_equal(out_item, sentinel)

        Dim done As New atomic_bool()
        Dim readers(1) As Thread
        For i As Int32 = 0 To readers.Length - 1
            Dim use_getter As Boolean = (i = 0)
            readers(i) = New Thread(Sub()
                                        While Not (+done)
                                            Dim k As cycle_item = sentinel
                                            Dim ok As Boolean = If(use_getter, g.get(k), r.get(k))
                                            If ok Then
                                                assertion.is_not_null(k)
                                                assertion.not_reference_equal(k, sentinel)
                                            Else
                                                assertion.reference_equal(k, sentinel)
                                            End If
                                        End While
                                    End Sub)
            readers(i).Start()
        Next
        For iter As Int32 = 0 To 49999
            r.ref()
            r.unref()
        Next
        done.set(True)
        For i As Int32 = 0 To readers.Length - 1
            assertion.is_true(readers(i).Join(10000))
        Next
        assertion.equal(r.ref_count(), uint32_0)
        assertion.equal(disposed, 50001)
    End Sub

    Private Sub New()
    End Sub
End Class
