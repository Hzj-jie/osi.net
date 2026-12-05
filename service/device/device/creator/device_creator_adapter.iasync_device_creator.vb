
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.service.selector

Partial Public Class device_creator_adapter(Of IT, OT)
    Private Class for_iasync_device_creator
        Implements idevice_creator(Of OT)

        Private ReadOnly i As iasync_device_creator(Of IT)
        Private ReadOnly c As Func(Of IT, OT)
        Private ReadOnly c2 As Func(Of async_getter(Of OT), OT)

        Public Sub New(ByVal i As iasync_device_creator(Of IT),
                       ByVal c As Func(Of IT, OT),
                       ByVal c2 As Func(Of async_getter(Of OT), OT))
            assert(Not i Is Nothing)
            assert(Not c Is Nothing)
            Me.i = i
            Me.c = c
            Me.c2 = c2
        End Sub

        Public Function create(ByRef o As idevice(Of OT)) As Boolean Implements idevice_creator(Of OT).create
            Dim it As idevice(Of async_getter(Of IT)) = Nothing
            If Not i.create(it) OrElse it Is Nothing Then
                Return False
            End If
            Dim local_o As idevice(Of OT) = Nothing
            Dim adapted As Boolean = False
            Try
                If Not it.get() Is Nothing Then
                    adapted = async_device_device_converter.adapt(
                                  device_adapter.[New](Of async_getter(Of IT), async_getter(Of OT)) _
                                                      (it, Function(x As async_getter(Of IT)) As async_getter(Of OT)
                                                               Return async_getter_adapter.[New](x, c)
                                                           End Function),
                                  local_o,
                                  c2)
                End If
            Catch
                it.close()
                Throw
            End Try
            If Not adapted Then
                it.close()
                Return False
            End If
            o = local_o
            Return True
        End Function
    End Class
End Class
