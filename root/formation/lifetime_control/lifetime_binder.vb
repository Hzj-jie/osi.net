
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector

Public Class lifetime_binder(Of T As Class)
    Public Shared ReadOnly instance As lifetime_binder(Of T) = New lifetime_binder(Of T)()
    Private ReadOnly s As object_unique_ref_set(Of T)

    Protected Sub New()
        s = New object_unique_ref_set(Of T)()
    End Sub

    Public Sub insert(ByVal i As T)
        assert(Not i Is Nothing)
        assert(s.insert(i))
    End Sub

    Public Sub [erase](ByVal i As T)
        assert(Not i Is Nothing)
        assert(s.erase(i))
    End Sub

    Public Sub clear()
        Dim items As vector(Of ref(Of T)) = s.drain()
        For i As Int32 = 0 To CInt(items.size()) - 1
            disposable.dispose(+items(CUInt(i)))
        Next
    End Sub

    Protected NotOverridable Overrides Sub Finalize()
        clear()
        MyBase.Finalize()
    End Sub
End Class

Public Class lifetime_binder
    Inherits lifetime_binder(Of Object)
End Class
