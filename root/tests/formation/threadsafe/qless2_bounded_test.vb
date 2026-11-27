
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class qless2_bounded_test
    <test>
    Private Shared Sub qless2_bounded_emplace_and_pop()
        Const max_size As UInt32 = 4
        Const total As Int32 = 50000
        Dim q As New qless2(Of Int32)()
        Dim popped As New atomic_int32()
        Dim done As New atomic_bool()
        Dim consumer As New Thread(Sub()
                                       Dim v As Int32 = 0
                                       While Not (+done) OrElse Not q.empty()
                                           If q.pop(v) Then
                                               popped.increment()
                                           End If
                                       End While
                                   End Sub)
        consumer.Start()
        Dim pushed As Int32 = 0
        For i As Int32 = 0 To total - 1
            If q.emplace(i, max_size) Then
                pushed += 1
            End If
        Next
        done.set(True)
        consumer.Join()
        assertion.equal(+popped, pushed)
        assertion.is_true(q.empty())
    End Sub

    <test>
    Private Shared Sub heapless_bounded_emplace_and_pop()
        Const max_size As UInt32 = 4
        Const total As Int32 = 50000
        Dim q As New heapless(Of Int32)()
        Dim popped As New atomic_int32()
        Dim done As New atomic_bool()
        Dim consumer As New Thread(Sub()
                                       Dim v As Int32 = 0
                                       While Not (+done) OrElse Not q.empty()
                                           If q.pop(v) Then
                                               popped.increment()
                                           End If
                                       End While
                                   End Sub)
        consumer.Start()
        Dim pushed As Int32 = 0
        For i As Int32 = 0 To total - 1
            If q.emplace(i, max_size) Then
                pushed += 1
            End If
        Next
        done.set(True)
        consumer.Join()
        assertion.equal(+popped, pushed)
        assertion.is_true(q.empty())
    End Sub
End Class
