
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.utils
Imports osi.service.argument

Public NotInheritable Class wrapper(Of T)
    Private Shared ReadOnly wt As unique_strong_map(Of String,
                                                       collectionless(Of _do_val_val_ref(Of var, T, T, Boolean)))
    Private Shared ReadOnly w As collectionless(Of _do_val_val_ref(Of var, T, T, Boolean))
    Private Shared ReadOnly l As Object

    Shared Sub New()
        wt = New unique_strong_map(Of String, collectionless(Of _do_val_val_ref(Of var, T, T, Boolean)))()
        w = New collectionless(Of _do_val_val_ref(Of var, T, T, Boolean))()
        l = New Object()
    End Sub

    Public Shared Function register(ByVal v As _do_val_val_ref(Of var, T, T, Boolean),
                                    Optional ByRef index As UInt32 = Nothing) As Boolean
        If v Is Nothing Then
            Return False
        Else
            SyncLock l
                index = w.emplace(v)
            End SyncLock
            Return True
        End If
    End Function

    Public Shared Function register(ByVal type As String,
                                    ByVal v As _do_val_val_ref(Of var, T, T, Boolean),
                                    Optional ByRef index As UInt32 = Nothing) As Boolean
        If type.null_or_empty() OrElse
           v Is Nothing Then
            Return False
        Else
            SyncLock l
                index = wt.generate(Of collectionless(Of _do_val_val_ref(Of var, T, T, Boolean)))(type).emplace(v)
            End SyncLock
            Return True
        End If
    End Function

    Public Shared Function [erase](ByVal type As String, ByVal index As UInt32) As Boolean
        SyncLock l
            Dim x As collectionless(Of _do_val_val_ref(Of var, T, T, Boolean)) = Nothing
            If Not wt.get(type, x) OrElse Not x.has(index) Then
                Return False
            End If
            x.erase(index)
            If x.empty() Then
                assert(wt.erase(type))
            End If
            Return True
        End SyncLock
    End Function

    Public Shared Function [erase](ByVal type As String) As Boolean
        SyncLock l
            Return wt.erase(type)
        End SyncLock
    End Function

    Public Shared Function [erase](ByVal index As UInt32) As Boolean
        SyncLock l
            If Not w.has(index) Then
                Return False
            End If
            w.erase(index)
            Return True
        End SyncLock
    End Function

    Public Shared Function [erase]() As Boolean
        SyncLock l
            If w.empty() Then
                Return False
            Else
                w.clear()
                Return True
            End If
        End SyncLock
    End Function

    Public Shared Function empty() As Boolean
        SyncLock l
            Return w.empty() AndAlso
                   wt.empty()
        End SyncLock
    End Function

    Public Shared Sub clear()
        SyncLock l
            w.clear()
            wt.clear()
        End SyncLock
    End Sub

    Private Shared Function snapshot(ByVal vs As collectionless(Of _do_val_val_ref(Of var, T, T, Boolean))) _
                                    As vector(Of _do_val_val_ref(Of var, T, T, Boolean))
        assert(Not vs Is Nothing)
        Dim r As New vector(Of _do_val_val_ref(Of var, T, T, Boolean))()
        Dim j As UInt32 = uint32_0
        While j < vs.pool_size()
            Dim x As [optional](Of _do_val_val_ref(Of var, T, T, Boolean)) = vs.optional(j)
            If x Then
                r.emplace_back(+x)
            End If
            j += uint32_1
        End While
        Return r
    End Function

    Private Shared Function wrap(ByVal vs As vector(Of _do_val_val_ref(Of var, T, T, Boolean)),
                                 ByVal v As var,
                                 ByVal i As T,
                                 ByRef o As T) As Boolean
        assert(Not vs Is Nothing)
        o = i
        Dim j As UInt32 = uint32_0
        While j < vs.size()
            If Not vs(j)(v, i, o) Then
                Return False
            End If
            i = o
            j += uint32_1
        End While
        Return True
    End Function

    Public Shared Function wrap(ByVal v As var, ByVal i As T, ByRef o As T) As Boolean
        If v Is Nothing Then
            Return False
        End If
        Dim ss As vector(Of String) = Nothing
        If ss.split_from(v("wrapper")) Then
            assert(Not ss.null_or_empty())
            Dim j As UInt32 = uint32_0
            While j < ss.size()
                Dim snapped As vector(Of _do_val_val_ref(Of var, T, T, Boolean)) = Nothing
                SyncLock l
                    Dim vs As collectionless(Of _do_val_val_ref(Of var, T, T, Boolean)) = Nothing
                    If wt.get(ss(j), vs) Then
                        snapped = snapshot(vs)
                    End If
                End SyncLock
                If Not snapped Is Nothing AndAlso wrap(snapped, v, i, o) Then
                    i = o
                Else
                    Return False
                End If
                j += uint32_1
            End While
        End If
        Dim global_snapped As vector(Of _do_val_val_ref(Of var, T, T, Boolean)) = Nothing
        SyncLock l
            If Not w.empty() Then
                global_snapped = snapshot(w)
            End If
        End SyncLock
        If global_snapped Is Nothing Then
            o = i
            Return True
        End If
        Return wrap(global_snapped, v, i, o)
    End Function

    Private Sub New()
    End Sub
End Class
