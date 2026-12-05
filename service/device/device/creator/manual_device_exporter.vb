
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.service.selector

Public NotInheritable Class manual_device_exporter(Of T)
    Inherits device_exporter(Of T)
    Implements imanual_device_exporter(Of T)

    Private ReadOnly l As Object
    Private ReadOnly sc As atomic_int

    Public Sub New()
        Me.New(Nothing)
    End Sub

    Public Sub New(ByVal id As String)
        MyBase.New(id)
        l = New Object()
        sc = New atomic_int()
    End Sub

    Public Overrides Function start() As Boolean
        SyncLock l
            If sc.increment() = 1 Then
                Return assert(MyBase.start())
            Else
                Return False
            End If
        End SyncLock
    End Function

    Public Overrides Function started() As Boolean
        Return sc.get() > 0
    End Function

    Public Overrides Function [stop]() As Boolean
        SyncLock l
            If sc.get() = 0 Then
                Return False
            End If
            If sc.decrement() = 0 Then
                Return assert(MyBase.[stop]())
            Else
                Return False
            End If
        End SyncLock
    End Function

    Public Overrides Function stopped() As Boolean
        Return sc.get() = 0
    End Function

    Public Function inject(ByVal d As idevice(Of T)) As Boolean Implements imanual_device_exporter(Of T).inject
        Return device_exported(d)
    End Function

    Private NotInheritable Class inject_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Public Function inject(ByVal d As idevice(Of async_getter(Of T))) As event_comb _
                          Implements imanual_device_exporter(Of T).inject
        Dim ec As event_comb = Nothing
        Dim p As ref(Of T) = Nothing
        Dim closed As New ref(Of singleentry)()
        Dim close_d As Action = Sub()
                                    If Not d Is Nothing AndAlso closed.p.mark_in_use() Then
                                        d.close()
                                    End If
                                End Sub
        Return New inject_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim a As async_getter(Of T) = Nothing
                    If d Is Nothing Then
                        Return False
                    Else
                        a = d.get()
                        If a Is Nothing Then
                            close_d()
                            Return False
                        Else
                            p = New ref(Of T)()
                            Try
                                ec = a.get(p)
                            Catch
                                close_d()
                                Throw
                            End Try
                            If waitfor(ec) Then
                                Return goto_next()
                            End If
                            close_d()
                            Return False
                        End If
                    End If
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso Not p.empty() Then
                        Return inject(device_adapter.[New](d, +p)) AndAlso
                               goto_end()
                    Else
                        close_d()
                        Return False
                    End If
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_d()
            End Sub)
    End Function
End Class
