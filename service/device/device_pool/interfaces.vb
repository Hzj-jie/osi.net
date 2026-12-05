
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.utils
Imports osi.service.selector
Imports osi.service.transmitter

' Non-generic interface for device_manager
Public Interface idevice_pool
    Event closing()
    Function max_count() As UInt32
    Function identity() As String
    Function total_count() As UInt32
    Function free_count() As UInt32
    Function expired() As Boolean
    Sub close()
End Interface

Public Interface idevice_pool(Of T)
    Inherits idevice_pool
    Function [get](ByRef c As idevice(Of T)) As Boolean
    Function release(ByVal c As idevice(Of T)) As Boolean
    'device<T> has closed state, which helps to make sure each instance would be exactly closed once
    'Function [get](ByRef c As T) As Boolean
    'Function release(ByVal c As T) As Boolean
    Event new_device_inserted(ByVal d As idevice(Of T))
    'Event new_device_inserted(ByVal d As T)
    Event new_device_created(ByVal d As idevice(Of T))
    'Event new_device_created(ByVal d As T)
    Event device_removed(ByVal d As idevice(Of T))
    'Event device_removed(ByVal d As T)
End Interface

Public Module _device_pool
    Private NotInheritable Class device_pool_get_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    <Extension()> Public Function limited_max_count(ByVal d As idevice_pool) As Boolean
        assert(Not d Is Nothing)
        Return d.max_count() > 0
    End Function

    <Extension()> Public Function empty(ByVal d As idevice_pool) As Boolean
        assert(Not d Is Nothing)
        Return d.free_count() = 0
    End Function

    <Extension()> Public Function [get](Of T)(ByVal d As idevice_pool(Of T),
                                              ByVal r As ref(Of idevice(Of T)),
                                              ByVal timeout_ms As Int64) As event_comb
        Dim p As pending_io_punishment = Nothing
        Dim ec As event_comb = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Return New device_pool_get_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() OrElse d Is Nothing OrElse r Is Nothing OrElse d.expired() Then
                        Return False
                    Else
                        p = New pending_io_punishment(timeout_ms)
                        Return goto_next()
                    End If
                End Function,
                Function() As Boolean
                    If cancelled.p.in_use() OrElse d.expired() OrElse Not ec.end_result_or_null() Then
                        Return False
                    End If
                    Dim x As idevice(Of T) = Nothing
                    If d.[get](x) Then
                        Return eva(r, x) AndAlso
                               goto_end()
                    Else
                        ec = p(False)
                        Return waitfor(ec)
                    End If
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing AndAlso Not ec.end() Then
                    ec.cancel()
                End If
            End Sub)
    End Function
End Module
