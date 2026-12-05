
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.IO
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.utils

Public Module _resource
    Private NotInheritable Class resource_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    <Extension()> Public Function sync_export(ByVal b() As Byte,
                                              ByVal file_name As String,
                                              Optional ByVal overwrite As Boolean = False) As Boolean
        Return async_sync(b.export(file_name, overwrite))
    End Function

    <Extension()> Public Function sync_export_exec(ByVal b() As Byte,
                                                   ByVal file_name As String,
                                                   Optional ByVal overwrite As Boolean = False) As Boolean
        Return async_sync(b.export_exec(file_name, overwrite))
    End Function

    <Extension()> Public Function export(ByVal b() As Byte,
                                         ByVal file_name As String,
                                         Optional ByVal overwrite As Boolean = False) As event_comb
        Dim w As FileStream = Nothing
        Dim ec As event_comb = Nothing
        Dim w_closed As New ref(Of singleentry)()
        Dim close_w_once As Action = Sub()
                                         If Not w Is Nothing AndAlso w_closed.p.mark_in_use() Then
                                             Try
                                                 w.Close()
                                                 w.Dispose()
                                             Catch
                                             End Try
                                         End If
                                     End Sub
        Return New resource_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If isemptyarray(b) Then
                        Return False
                    End If
                    Try
                        Directory.GetParent(file_name).Create()
                    Catch
                    End Try
                    Try
                        w = New FileStream(file_name,
                                           If(overwrite, FileMode.Create, FileMode.CreateNew),
                                           FileAccess.Write,
                                           FileShare.Read,
                                           4096,
                                           True)
                    Catch ex As Exception
                        raise_error(error_type.warning,
                                    "failed to export resource to local file ",
                                    file_name,
                                    ", ex ",
                                    ex.Message())
                        Return False
                    End Try
                    ec = w.send(b, 0, array_size(b), close_when_finish:=False, close_when_fail:=False)
                    If Not waitfor(ec) Then
                        close_w_once()
                        Return False
                    End If
                    Return goto_next()
                End Function,
                Function() As Boolean
                    Dim ok As Boolean = ec.end_result()
                    If ok AndAlso w_closed.p.mark_in_use() Then
                        Try
                            w.Flush()
                        Catch ex As Exception
                            raise_error(error_type.warning,
                                        "failed to flush exported resource file ",
                                        file_name,
                                        ", ex ",
                                        ex.Message())
                            ok = False
                        Finally
                            Try
                                w.Close()
                                w.Dispose()
                            Catch
                            End Try
                        End Try
                    Else
                        close_w_once()
                    End If
                    Return ok AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_w_once()
            End Sub)
    End Function

    <Extension()> Public Function export_exec(ByVal b() As Byte,
                                             ByVal file_name As String,
                                             Optional ByVal overwrite As Boolean = False) As event_comb
        Dim ec As event_comb = Nothing
        Return New resource_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    ec = export(b, file_name, overwrite)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    ' TODO: Integrate native chmod_exe on Linux in modern .NET
                    Return ec.end_result() AndAlso
                           (os.is_windows OrElse chmod_exe(file_name)) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function
End Module
