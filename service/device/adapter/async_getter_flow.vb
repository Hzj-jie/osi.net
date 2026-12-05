
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.selector
Imports osi.service.transmitter

' Consumers should use async_device_creator_device_creator_adatper, instead of using this class directly.
<type_attribute()>
Public Class async_getter_flow
    Inherits async_getter_adapter(Of flow)
    Implements flow

    Private Sub New(ByVal p As pair(Of async_getter(Of flow), type_attribute))
        MyBase.New(p)
    End Sub

    Public Shared Shadows Function [New](Of T, FT As flow) _
                                        (ByVal i As async_getter(Of T),
                                         ByVal c As Func(Of T, FT)) As async_getter_flow
        Return New async_getter_flow(async_getter_adapter(Of flow).convert(i, c))
    End Function

    Public Shared Shadows Function [New](Of T)(ByVal i As async_getter(Of T),
                                               ByVal c As Func(Of T, flow)) As async_getter_flow
        Return New async_getter_flow(async_getter_adapter(Of flow).convert(i, c))
    End Function

    Public Shared Shadows Function [New](ByVal i As async_getter(Of flow)) As async_getter_flow
        Return New async_getter_flow(async_getter_adapter(Of flow).convert(i))
    End Function

    Public Function send(ByVal buff() As Byte,
                         ByVal offset As UInt32,
                         ByVal count As UInt32,
                         ByVal sent As ref(Of UInt32)) As event_comb Implements flow_injector.send
        Return _do(Function(ByVal x As flow, ByVal r As ref(Of UInt32)) x.send(buff, offset, count, r), sent)
    End Function

    Public Function receive(ByVal buff() As Byte,
                            ByVal offset As UInt32,
                            ByVal count As UInt32,
                            ByVal result As ref(Of UInt32)) As event_comb Implements flow_pump.receive
        Return _do(Function(ByVal x As flow, ByVal r As ref(Of UInt32)) x.receive(buff, offset, count, r), result)
    End Function

    Public Function sense(ByVal pending As ref(Of Boolean),
                          ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
        Return _do(Function(ByVal x As flow, ByVal r As ref(Of Boolean)) x.sense(r, timeout_ms), pending)
    End Function
End Class
