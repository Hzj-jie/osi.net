
Imports System.IO
Imports osi.root.procedure
Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.lock

Public Class localfile_datawatcher
    Inherits trigger_datawatcher
    Implements IDisposable

    Private ReadOnly watcher As FileSystemWatcher
    Private disposed As singleentry

    Private Sub New(ByVal filename As String)
        MyBase.New()
        assert(Not filename.null_or_empty())
        assert(Path.IsPathRooted(filename))
        Try
            watcher = New FileSystemWatcher(Path.GetDirectoryName(filename), Path.GetFileName(filename))
            watcher.NotifyFilter() = NotifyFilters.Attributes Or
                                     NotifyFilters.CreationTime Or
                                     NotifyFilters.FileName Or
                                     NotifyFilters.LastWrite Or
                                     NotifyFilters.Size
            AddHandler watcher.Changed, AddressOf changed
            AddHandler watcher.Created, AddressOf changed
            AddHandler watcher.Deleted, AddressOf changed
            AddHandler watcher.Renamed, AddressOf renamed
            AddHandler watcher.Error, AddressOf [error]
            watcher.EnableRaisingEvents() = True
            If File.Exists(filename) Then
                trigger()
            End If
        Catch ex As Exception
            assert(False, ex.Message())
        End Try
    End Sub

    Public Shared Function generate(ByVal file As String) As localfile_datawatcher
        Return New localfile_datawatcher(assert_fullpath(file))
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        If Not disposed.mark_in_use() Then
            Return
        End If
        If Not watcher Is Nothing Then
            watcher.EnableRaisingEvents() = False
            RemoveHandler watcher.Changed, AddressOf changed
            RemoveHandler watcher.Created, AddressOf changed
            RemoveHandler watcher.Deleted, AddressOf changed
            RemoveHandler watcher.Renamed, AddressOf renamed
            RemoveHandler watcher.Error, AddressOf [error]
            watcher.Dispose()
        End If
        GC.SuppressFinalize(Me)
    End Sub

    Protected Overrides Sub Finalize()
        Dispose()
        MyBase.Finalize()
    End Sub

    Private Sub changed(ByVal source As Object, ByVal e As FileSystemEventArgs)
        If Not disposed.in_use() Then
            trigger()
        End If
    End Sub

    Private Sub renamed(ByVal source As Object, ByVal e As RenamedEventArgs)
        If Not disposed.in_use() Then
            trigger()
        End If
    End Sub

    Private Sub [error](ByVal source As Object, ByVal e As ErrorEventArgs)
        If disposed.in_use() Then
            Return
        End If
        Try
            watcher.EnableRaisingEvents() = False
            watcher.EnableRaisingEvents() = True
        Catch ex As ObjectDisposedException
        End Try
    End Sub
End Class
