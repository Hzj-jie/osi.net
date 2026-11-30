
Option Strict On

Imports osi.root.connector

Public Class device_manager(Of T)
    Inherits manager(Of idevice(Of T))

    Private Sub New()
    End Sub

    Public Shared Function retire(ByVal key As String, Optional ByRef o As idevice(Of T) = Nothing) As Boolean
        If [erase](key, o) AndAlso assert(Not o Is Nothing) Then
            o.close()
            Return True
        Else
            Return False
        End If
    End Function

    Public Shared Function retire(Of OT As idevice(Of T))(ByVal key As String, ByRef o As OT) As Boolean
        If [erase](Of OT)(key, o) Then
            assert(Not o Is Nothing)
            o.close()
            Return True
        Else
            Return False
        End If
    End Function
End Class
