
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils

Partial Public NotInheritable Class promise
    Partial Private Class thenable
        Private Enum status_t
            pending
            resolving
            fulfilled
            rejected
        End Enum

        Private status As status_t
        Private [next] As const_pair(Of Action(Of Object), Action(Of Object))
        Private result As Object
        Private reason As Object

        Private Shared Sub trace_start()
            counter.instance_count_counter(Of promise).alloc()
        End Sub

        Private Shared Sub trace_stop()
            counter.instance_count_counter(Of promise).dealloc()
        End Sub

        Public Sub New()
            trace_start()
        End Sub

        Private Sub resolve(ByVal result As Object, ByVal expected As status_t)
            Dim p As promise = Nothing
            Dim is_promise As Boolean = (Not result Is Nothing AndAlso direct_cast(result, p))
            If is_promise AndAlso Object.ReferenceEquals(p.t, Me) Then
                reject("cannot resolve promise with itself", expected)
                Return
            End If
            Dim cb As Action(Of Object) = Nothing
            SyncLock Me
                If status <> expected Then
                    Return
                End If
                If is_promise Then
                    status = status_t.resolving
                Else
                    status = status_t.fulfilled
                    Me.result = result
                    If Not [next] Is Nothing Then
                        cb = [next].first
                    End If
                End If
            End SyncLock
            If is_promise Then
                If p.then(AddressOf resolve_adopted, AddressOf reject_adopted) Is Nothing Then
                    reject_adopted("promise already consumed")
                End If
                Return
            End If
            trace_stop()
            If Not cb Is Nothing Then
                cb(result)
            End If
        End Sub

        Private Sub resolve_adopted(ByVal result As Object)
            resolve(result, status_t.resolving)
        End Sub

        Private Sub reject(ByVal reason As Object, ByVal expected As status_t)
            Dim cb As Action(Of Object) = Nothing
            SyncLock Me
                If status <> expected Then
                    Return
                End If
                status = status_t.rejected
                Me.reason = reason
                If Not [next] Is Nothing Then
                    cb = [next].second
                End If
            End SyncLock
            trace_stop()
            If Not cb Is Nothing Then
                cb(reason)
            End If
        End Sub

        Private Sub reject_adopted(ByVal reason As Object)
            reject(reason, status_t.resolving)
        End Sub

        Public Sub resolve(ByVal result As Object)
            resolve(result, status_t.pending)
        End Sub

        Public Sub reject(ByVal reason As Object)
            reject(reason, status_t.pending)
        End Sub

        Public Sub [then](ByVal on_resolve As Action(Of Object), ByVal on_reject As Action(Of Object))
            assert(Not on_resolve Is Nothing)
            assert(Not on_reject Is Nothing)
            Dim cb As Action(Of Object) = Nothing
            Dim arg As Object = Nothing
            SyncLock Me
                assert([next] Is Nothing)
                [next] = const_pair.emplace_of(on_resolve, on_reject)
                Select Case status
                    Case status_t.pending, status_t.resolving
                    Case status_t.fulfilled
                        cb = on_resolve
                        arg = result
                    Case status_t.rejected
                        cb = on_reject
                        arg = reason
                    Case Else
                        assert(False)
                End Select
            End SyncLock
            If Not cb Is Nothing Then
                cb(arg)
            End If
        End Sub
    End Class

    Private NotInheritable Class auto
        Inherits thenable

        Public Sub New(ByVal executor As Action(Of Action(Of Object), Action(Of Object)))
            MyBase.New()
            assert(Not executor Is Nothing)
            Try
                executor(AddressOf resolve, AddressOf reject)
            Catch ex As Exception
                log_unhandled_exception(ex)
                reject(ex)
            End Try
        End Sub
    End Class
End Class
