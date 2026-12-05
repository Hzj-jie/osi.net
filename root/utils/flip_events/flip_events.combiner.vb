
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.event
Imports osi.root.formation

Partial Public NotInheritable Class flip_events
    Public NotInheritable Class combiner_flip_event
        Inherits flip_event

        Private ReadOnly f As ref_counted_flip_event
        Private ReadOnly sync As New Object()
        Private ReadOnly children As New vector(Of flip_event)()
        Private Shadows is_cancelled As Boolean

        Public Sub New(ByVal e As events)
            MyBase.New(e)
            Me.f = New ref_counted_flip_event(events.of(AddressOf raise_to_high, AddressOf raise_to_low))
            AddHandler Me.cancelled, AddressOf on_cancelled
        End Sub

        Private Sub on_cancelled()
            Dim old As New vector(Of flip_event)()
            SyncLock sync
                is_cancelled = True
                children.swap(old)
            End SyncLock
            Me.f.cancel()
            For i As Int32 = 0 To CInt(old.size()) - 1
                old(CUInt(i)).cancel()
            Next
        End Sub

        Public Function attach(Of T As flip_event)(ByVal f As flip_event.[New](Of T)) As T
            assert(Not f Is Nothing)
            Dim r As T = f(events.of(AddressOf Me.f.ref, AddressOf Me.f.unref))
            assert(Not r Is Nothing)
            Dim should_cancel As Boolean = False
            SyncLock sync
                If is_cancelled Then
                    should_cancel = True
                Else
                    children.emplace_back(r)
                End If
            End SyncLock
            If should_cancel Then
                r.cancel()
            End If
            Return r
        End Function
    End Class
End Class
