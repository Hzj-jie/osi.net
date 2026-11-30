
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utt
Imports osi.service.device

Public Class manual_device_exporter_test
    Inherits multithreading_case_wrapper

    Private Const test_size As Int32 = 1024 * 64
    Private Const thread_count As Int32 = 8
    Private Const device_id_space As Int32 = test_size * thread_count

    Public Sub New()
        MyBase.New(repeat(New run_case(), test_size), thread_count)
    End Sub

    Private Class run_case
        Inherits [case]

        Private ReadOnly m As imanual_device_exporter(Of Int32)
        Private ReadOnly i As atomic_int
        Private ReadOnly c As atomic_int
        Private ReadOnly b As bit_array_thread_safe

        Public Sub New()
            m = New manual_device_exporter(Of Int32)()
            i = New atomic_int()
            c = New atomic_int()
            b = New bit_array_thread_safe()
            AddHandler m.new_device_exported, Sub(d As idevice(Of Int32), ByRef export_result As Boolean)
                                                  If assertion.is_not_null(d) Then
                                                      c.increment()
                                                      assertion.less_or_equal(+c, +i)
                                                      Dim id As UInt32 = CUInt(d.get())
                                                      assertion.is_false(b(id))
                                                      b(id) = True
                                                  End If
                                                  export_result = True
                                              End Sub
        End Sub

        Public Overrides Function prepare() As Boolean
            If MyBase.prepare() Then
                b.resize(CUInt(device_id_space))
                Return True
            Else
                Return False
            End If
        End Function

        Public Overrides Function run() As Boolean
            assertion.is_true(m.inject((i.increment() - 1).make_device()))
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            assertion.equal(+c, device_id_space)
            assertion.equal(+i, device_id_space)
            b.clear()
            Return MyBase.finish()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class manual_device_exporter_lifecycle_test
    <attributes.test>
    Private Shared Sub stop_when_stopped_and_ref_counting()
        Dim m As New manual_device_exporter(Of Int32)()
        Dim start_events As Int32 = 0
        Dim stop_events As Int32 = 0
        AddHandler m.after_start, Sub()
                                      start_events += 1
                                  End Sub
        AddHandler m.after_stop, Sub()
                                     stop_events += 1
                                 End Sub

        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.is_false(m.stop())
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(stop_events, 0)

        assertion.is_true(m.start())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(start_events, 1)

        assertion.is_false(m.start())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(start_events, 1)

        assertion.is_false(m.stop())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(stop_events, 0)

        assertion.is_true(m.stop())
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(stop_events, 1)

        assertion.is_false(m.stop())
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(stop_events, 1)

        assertion.is_true(m.start())
        assertion.is_true(m.started())
        assertion.is_false(m.stopped())
        assertion.equal(start_events, 2)
        assertion.is_true(m.stop())
        assertion.is_true(m.stopped())
        assertion.equal(stop_events, 2)
    End Sub

    <attributes.test>
    Private Shared Sub concurrent_start_stop_events_alternate()
        Dim m As New manual_device_exporter(Of Int32)()
        Dim state As Int32 = 0
        AddHandler m.after_start, Sub()
                                      assertion.equal(state, 0)
                                      state = 1
                                  End Sub
        AddHandler m.after_stop, Sub()
                                     assertion.equal(state, 1)
                                     state = 0
                                 End Sub
        Const thread_count As Int32 = 4
        Const iterations As Int32 = 500
        Dim threads(thread_count - 1) As Thread
        For i As Int32 = 0 To thread_count - 1
            threads(i) = New Thread(Sub()
                                        For j As Int32 = 0 To iterations - 1
                                            m.start()
                                            m.stop()
                                        Next
                                    End Sub)
            threads(i).Start()
        Next
        For i As Int32 = 0 To thread_count - 1
            threads(i).Join()
        Next
        assertion.is_true(m.stopped())
        assertion.is_false(m.started())
        assertion.equal(state, 0)
    End Sub

    Private Sub New()
    End Sub
End Class
