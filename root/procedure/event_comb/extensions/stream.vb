
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.IO
Imports osi.root.connector
Imports osi.root.lock
Imports osi.root.utils

Public Module _stream
    Private NotInheritable Class stream_io_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Private Sub dispose_on_suspend(ByVal ec As event_comb,
                                   ByVal s As Stream,
                                   ByVal close_when_finish As Boolean,
                                   ByVal close_when_fail As Boolean,
                                   ByVal disposed As ref(Of singleentry))
        If Not ec Is Nothing Then
            ec.cancel()
        End If
        If (close_when_finish OrElse close_when_fail) AndAlso
           Not s Is Nothing AndAlso
           disposed.p.mark_in_use() Then
            Try
                disposable.dispose(s)
            Catch
            End Try
        End If
    End Sub

    Private Sub dispose_on_finish(ByVal s As Stream,
                                  ByVal ok As Boolean,
                                  ByVal close_when_finish As Boolean,
                                  ByVal close_when_fail As Boolean,
                                  ByVal disposed As ref(Of singleentry))
        If close_when_finish Then
            If disposed.p.mark_in_use() Then
                disposable.dispose(s)
            End If
        ElseIf close_when_fail AndAlso Not ok Then
            'last failure shows error
            If disposed.p.mark_in_use() Then
                Try
                    disposable.dispose(s)
                Catch
                End Try
            End If
        End If
    End Sub

    <Extension()> Public Function send(ByVal s As Stream,
                                       ByVal buff() As Byte,
                                       ByVal offset As UInt32,
                                       ByVal count As UInt32,
                                       Optional ByVal rate_sec As UInt32 = 0,
                                       Optional ByVal close_when_finish As Boolean = False,
                                       Optional ByVal close_when_fail As Boolean = True) As event_comb
        Dim ec As event_comb = Nothing
        Dim disposed As New ref(Of singleentry)()
        Return New stream_io_event_comb(
            {Function() As Boolean
                 If Not s.can_write() Then
                     Return False
                 End If
                 If buff Is Nothing OrElse
                    offset > array_size(buff) OrElse
                    count > array_size(buff) - offset Then
                     Return False
                 End If
                 ec = New event_comb_async_operation(
                              Function(ac As AsyncCallback) As IAsyncResult
                                  Return s.BeginWrite(buff,
                                                      CInt(offset),
                                                      CInt(count),
                                                      ac,
                                                      Nothing)
                              End Function,
                              Sub(ar As IAsyncResult)
                                  s.EndWrite(ar)
                              End Sub)
                 Return waitfor(ec, rate_to_ms(rate_sec, count)) AndAlso
                        goto_next()
             End Function,
             Function() As Boolean
                 Dim ok As Boolean = ec.end_result()
                 dispose_on_finish(s, ok, close_when_finish, close_when_fail, disposed)
                 Return ok AndAlso
                        goto_end()
             End Function},
            Sub() dispose_on_suspend(ec, s, close_when_finish, close_when_fail, disposed))
    End Function

    <Extension()> Public Function receive(ByVal s As Stream,
                                          ByVal buff() As Byte,
                                          ByVal offset As UInt32,
                                          ByVal count As UInt32,
                                          ByVal result As ref(Of UInt32),
                                          Optional ByVal rate_sec As UInt32 = 0,
                                          Optional ByVal close_when_finish As Boolean = False,
                                          Optional ByVal close_when_fail As Boolean = True) As event_comb
        Dim ec As event_comb = Nothing
        Dim r As ref(Of UInt32) = Nothing
        Dim disposed As New ref(Of singleentry)()
        Return New stream_io_event_comb(
            {Function() As Boolean
                 If Not s.can_read() Then
                     Return False
                 End If
                 If buff Is Nothing OrElse
                    offset > array_size(buff) OrElse
                    count > array_size(buff) - offset Then
                     Return False
                 End If
                 r = New ref(Of UInt32)()
                 ec = event_comb_async_operation.ctor(
                          Function(ac As AsyncCallback) As IAsyncResult
                              Return s.BeginRead(buff,
                                                 CInt(offset),
                                                 CInt(count),
                                                 ac,
                                                 Nothing)
                          End Function,
                          Function(ar As IAsyncResult) As UInt32
                              Return CUInt(s.EndRead(ar))
                          End Function,
                          r)
                 Return waitfor(ec, rate_to_ms(rate_sec, count)) AndAlso
                        goto_next()
             End Function,
             Function() As Boolean
                 Dim ok As Boolean = ec.end_result()
                 dispose_on_finish(s, ok, close_when_finish, close_when_fail, disposed)
                 Return ok AndAlso
                        eva(result, +r) AndAlso
                        goto_end()
             End Function},
            Sub() dispose_on_suspend(ec, s, close_when_finish, close_when_fail, disposed))
    End Function
End Module
