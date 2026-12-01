
Imports System.Threading
Imports osi.root.formation
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.template
Imports osi.root.connector
Imports lock_t = osi.root.lock.slimlock.monitorlock

Public Class count_event
    Inherits count_event(Of action_event(Of _true))

    Public Sub New(ByVal init_value As UInt32)
        MyBase.New(init_value)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub
End Class

Public Class weak_count_event
    Inherits count_event(Of weak_reference_event(Of _true))

    Public Sub New(ByVal init_value As UInt32)
        MyBase.New(init_value)
    End Sub

    Public Sub New()
        MyBase.New()
    End Sub
End Class

Public Class count_event(Of EVENT_TYPE As {action_event(Of _true), New})
    Implements attachable_event
    Private e As EVENT_TYPE
    Private ReadOnly raising As vector(Of EVENT_TYPE)
    Private l As lock_t
    Private s As UInt32

    Public Sub New(ByVal init_value As UInt32)
        e = New EVENT_TYPE()
        raising = New vector(Of EVENT_TYPE)()
        s = init_value
    End Sub

    Public Sub New()
        Me.New(uint32_0)
    End Sub

    Public Function attach(ByVal v As iaction) As Boolean Implements attachable_event.attach
        If v Is Nothing OrElse Not v.valid() Then
            Return False
        Else
            Dim attached As Boolean = False
            l.wait()
            If unlocked_marked() AndAlso raising.empty() Then
                attached = False
            Else
                attached = True
                assert(e.attach(v))
            End If
            l.release()
            If Not attached Then
                v.run()
            End If
            Return True
        End If
    End Function

    Private Function unlocked_marked() As Boolean
        Return s = uint32_0
    End Function

    Private Sub unlocked_remove_raising(ByVal to_raise As EVENT_TYPE)
        For i As Int32 = CInt(raising.size()) - 1 To 0 Step -1
            If Object.ReferenceEquals(raising(CUInt(i)), to_raise) Then
                raising.erase(CUInt(i))
                Return
            End If
        Next
        assert(False)
    End Sub

    Public Function marked() As Boolean Implements attachable_event.marked
        l.wait()
        Dim r As Boolean = unlocked_marked()
        l.release()
        Return r
    End Function

    Public Function attached() As Boolean
        l.wait()
        Dim r As Boolean = e.attached()
        If Not r Then
            For i As Int32 = 0 To CInt(raising.size()) - 1
                If raising(CUInt(i)).attached() Then
                    r = True
                    Exit For
                End If
            Next
        End If
        l.release()
        Return r
    End Function

    Public Function attached_count() As Int32
        l.wait()
        Dim r As Int32 = CInt(e.attached_count())
        For i As Int32 = 0 To CInt(raising.size()) - 1
            r += CInt(raising(CUInt(i)).attached_count())
        Next
        l.release()
        Return r
    End Function

    Public Function increment() As UInt32
        Dim r As UInt32 = uint32_0
        l.wait()
        s += uint32_1
        r = s
        l.release()
        Return r
    End Function

    Public Sub set_if_zero(ByVal v As UInt32)
        l.wait()
        If unlocked_marked() Then
            s = v
        End If
        l.release()
    End Sub

    Public Function try_decrement(Optional ByRef decremented_value As UInt32 = uint32_0) As Boolean
        Dim r As Boolean = False
        Dim to_raise As EVENT_TYPE = Nothing
        l.wait()
        If unlocked_marked() Then
            r = False
        Else
            r = True
            If s = uint32_1 Then
                s = uint32_0
                If e.attached() Then
                    to_raise = e
                    e = New EVENT_TYPE()
                    raising.emplace_back(to_raise)
                End If
            Else
                s -= uint32_1
            End If
        End If
        decremented_value = s
        l.release()

        Try
            While Not to_raise Is Nothing
                to_raise.raise()
                l.wait()
                unlocked_remove_raising(to_raise)
                If unlocked_marked() AndAlso e.attached() Then
                    to_raise = e
                    e = New EVENT_TYPE()
                    raising.emplace_back(to_raise)
                Else
                    to_raise = Nothing
                End If
                l.release()
            End While
        Finally
            If Not to_raise Is Nothing Then
                l.wait()
                unlocked_remove_raising(to_raise)
                l.release()
            End If
        End Try
        Return r
    End Function

    Public Function decrement() As UInt32
        Dim r As UInt32 = uint32_0
        assert(try_decrement(r))
        Return r
    End Function

    Public Sub clear()
        l.wait()
        e.clear()
        For i As Int32 = 0 To CInt(raising.size()) - 1
            raising(CUInt(i)).clear()
        Next
        l.release()
    End Sub

    Public Function wait(Optional ByVal ms As Int64 = npos) As Boolean
        Dim ms32 As Int32 = 0
        If ms > max_int32 OrElse (ms < 0 AndAlso ms <> npos) Then
            ms32 = Timeout.Infinite
        Else
            ms32 = CInt(ms)
        End If
        Dim are As New ref_ptr(Of AutoResetEvent)(New AutoResetEvent(False), ref:=2)
        assert(attach(Sub()
                          assert((+are).Set())
                          are.unref()
                      End Sub))
        Dim r As Boolean = (+are).WaitOne(ms32)
        are.unref()
        Return r
    End Function
End Class
