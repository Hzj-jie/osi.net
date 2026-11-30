
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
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
        For i As Int32 = 0 To 10000
            Dim r As ref_instance(Of cd_object(Of joint_type(Of ref_instance_test2, _0))) = ref_instance.[New](Function() As cd_object(Of joint_type(Of ref_instance_test2, _0))
                                                                                                                   Return New cd_object(Of joint_type(Of ref_instance_test2, _0))()
                                                                                                               End Function)
            r.ref()
            assertion.equal(cd_object(Of joint_type(Of ref_instance_test2, _0)).constructed(), CUInt(i + 1))
            r = Nothing
            garbage_collector.waitfor_collect()
            If cd_object(Of joint_type(Of ref_instance_test2, _0)).disposed() > 0 Then
                Return
            End If
        Next
        garbage_collector.waitfor_collect()

        assertion.more(cd_object(Of joint_type(Of ref_instance_test2, _0)).disposed(), uint32_0)
    End Sub

    Private Sub New()
    End Sub
End Class
