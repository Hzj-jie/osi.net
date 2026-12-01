
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.lock.slimlock

Public Module _autolock
    Private NotInheritable Class ref_autolock(Of T As {islimlock, Class})
        Implements IDisposable

        Private ReadOnly i As T
        Private disposed As singleentry

        Public Sub New(ByRef i As T)
            assert(Not i Is Nothing)
            Me.i = i
            Me.i.wait()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If disposed.mark_in_use() Then
                Me.i.release()
            End If
        End Sub
    End Class

    Private NotInheritable Class wrapper_autolock(Of T As {islimlock, Structure})
        Implements IDisposable

        Private ReadOnly i As ref(Of T)
        Private disposed As singleentry

        Public Sub New(ByRef i As ref(Of T))
            assert(Not i Is Nothing)
            Me.i = i
            Me.i.p.wait()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If disposed.mark_in_use() Then
                Me.i.p.release()
            End If
        End Sub
    End Class

    Public Function make_autolock(Of T As {islimlock, Class})(ByRef i As T) As IDisposable
        Return New ref_autolock(Of T)(i)
    End Function

    Public Function make_autolock(Of T As {islimlock, Structure})(ByRef i As ref(Of T)) As IDisposable
        Return New wrapper_autolock(Of T)(i)
    End Function
End Module
