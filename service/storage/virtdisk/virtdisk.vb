
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.transmitter

Partial Public Class virtdisk
    Implements IDisposable
    Private Const default_buff_size As Int32 = 4096
    Private ReadOnly s As stream_flow_adapter
    Private ReadOnly fn As String
    Private ReadOnly c As capinfo
    Private ReadOnly l As ref(Of event_comb_lock)
    Private closed As singleentry

    Private Sub New(ByVal s As Stream)
        l = New ref(Of event_comb_lock)()
        'do not assert, since the valid will help to make sure it's safe
        Me.s = New stream_flow_adapter(s)
        AddHandler Me.s.dispose_exception,
                   Sub(ex As Exception)
                       raise_error(error_type.warning,
                                   "failed to close underlying stream ",
                                   file_name(),
                                   ", ex ",
                                   ex.Message())
                   End Sub
    End Sub

    Private Shared Function create_file_stream(ByVal filename As String, ByVal buff_size As Int32) As Stream
        If buff_size <= 0 Then
            buff_size = default_buff_size
        End If
        create_directory(filename)
        Try
            Return New FileStream(filename,
                                  FileMode.OpenOrCreate,
                                  FileAccess.ReadWrite,
                                  FileShare.Read,
                                  buff_size,
                                  FileOptions.Asynchronous Or FileOptions.RandomAccess)
        Catch ex As Exception
            raise_error(error_type.warning,
                        "failed to open file ",
                        filename,
                        " for virtdisk, ex ",
                        ex.Message(),
                        ", the virtdisk object will stay in invalid status.")
            Return Nothing
        End Try
    End Function

    Public Sub New(ByVal filename As String, Optional ByVal buff_size As Int32 = npos)
        Me.New(create_file_stream(filename, buff_size))
        copy(fn, filename)
        c = New capinfo(s.stream())
    End Sub

    ' See memory_virtdisk().
    Private Sub New(ByVal s As MemoryStream)
        Me.New(DirectCast(s, Stream))
        fn = "NOT-TRACED"
        c = New capinfo(s)
    End Sub

    ' Test only.
    Public Shared Function memory_virtdisk() As virtdisk
        Return New virtdisk(New MemoryStream())
    End Function

    Private Shared Sub create_directory(ByVal filename As String)
        Dim dir As String = Nothing
        Try
            dir = Path.GetDirectoryName(filename)
            Directory.CreateDirectory(dir)
        Catch ex As Exception
            raise_error(error_type.warning,
                        "failed to create directory ",
                        dir,
                        " for virtdisk file ",
                        filename,
                        ", ex ",
                        ex.Message())
        End Try
    End Sub

    Private Function stream() As Stream
        assert(Not s Is Nothing)
        Return s.stream()
    End Function

    Private Function pos(ByVal p As UInt64) As Boolean
        assert(p <= max_int64)
        Try
            stream().Position() = CLng(p)
            Return True
        Catch ex As IOException
            'do not support windows 98 or earlier, so use fill function before
            raise_error(error_type.warning, "failed to set position of the stream, ex ", ex.details())
            Return False
        Catch ex As ObjectDisposedException
            Return False
        Catch
            'other exception should be caught by valid check
            Return assert(False)
        End Try
    End Function

    Public Function file_name() As String
        Return fn
    End Function

    Public Function capacity() As UInt64
        Return (+c)
    End Function

    Public Function valid() As Boolean
        Return Not stream() Is Nothing AndAlso
               Not closed.in_use() AndAlso
               stream().CanRead() AndAlso
               stream().CanWrite() AndAlso
               stream().CanSeek()
    End Function

    Private Function try_stream_length(ByRef o As UInt64) As Boolean
        If Not valid() Then
            Return False
        End If
        Try
            Dim r As Int64 = stream().Length()
            If r < 0 Then
                Return False
            End If
            o = CULng(r)
            Return True
        Catch ex As ObjectDisposedException
            Return False
        End Try
    End Function

    ' Return 0 if this instance is not valid.
    Public Function size() As UInt64
        Dim r As UInt64 = 0
        If try_stream_length(r) Then
            Return r
        End If
        Return 0
    End Function

    Public Function read(ByVal start As UInt64,
                         ByVal len As UInt32,
                         ByVal buff() As Byte,
                         Optional ByVal offset As UInt32 = 0) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not valid() Then
                                      Return False
                                  ElseIf len = 0 Then
                                      'for perf concern, do not set position if not needed
                                      Return goto_end()
                                  Else
                                      Dim current_size As UInt64 = size()
                                      If offset > array_size(buff) OrElse
                                         len > array_size(buff) - offset OrElse
                                         start > current_size OrElse
                                         len > current_size - start Then
                                          Return False
                                      End If
                                      Return waitfor(l) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  If valid() Then
                                      Dim current_size As UInt64 = size()
                                      If start <= current_size AndAlso
                                         len <= current_size - start AndAlso
                                         pos(start) Then
                                          ec = s.receive(buff, offset, len)
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      End If
                                  End If
                                  l.release()
                                  Return False
                              End Function,
                              Function() As Boolean
                                  l.release()
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function read(ByVal start As UInt64,
                         ByVal buff() As Byte,
                         Optional ByVal offset As UInt32 = 0) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not valid() OrElse
                                     offset >= array_size(buff) Then
                                      Return False
                                  Else
                                      ec = read(start, array_size(buff) - offset, buff, offset)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function read(ByVal start As UInt64,
                         ByVal len As UInt32,
                         ByVal output As ref(Of Byte())) As event_comb
        Dim r() As Byte = Nothing
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not valid() Then
                                      Return False
                                  ElseIf len = 0 Then
                                      ReDim r(-1)
                                      Return eva(output, r) AndAlso
                                             goto_end()
                                  Else
                                      Dim current_size As UInt64 = size()
                                      If start > current_size OrElse
                                         len > current_size - start OrElse
                                         len > max_int32 Then
                                          Return False
                                      End If
                                      ReDim r(CInt(len) - 1)
                                      ec = read(start, len, r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(output, r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    'looks like this function is the only one which is not thread-safe
    Private Function len(ByVal l As UInt64) As Boolean
        assert(l <= max_int64)
        If valid() Then
            Try
                stream().SetLength(CLng(l))
                If stream().Length() = CLng(l) Then
                    Return True
                End If
            Catch ex As Exception
                raise_error(error_type.warning,
                            "failed to set the length of virtdisk to ", l, ", ex ",
                            ex.Message())
                Return False
            End Try
            raise_error(error_type.warning,
                        "failed to set the length of virtdisk to ", l, ", undefined error")
            Return False
        Else
            Return False
        End If
    End Function

    'make sure the stream has at least such length
    Public Function fill(ByVal l As UInt64) As event_comb
        Return Me.l.locked(Function() As Boolean
                               Return unlocked_fill(l)
                           End Function)
    End Function

    Private Function unlocked_fill(ByVal l As UInt64) As Boolean
        Dim cur As UInt64 = 0
        Return l <= CULng(max_int64) AndAlso try_stream_length(cur) AndAlso (cur >= l OrElse len(l))
    End Function

    'drop the following data after l as the position, so l is the new length of the stream
    'return false if underlying stream is not accessable or the length of the stream is shorter than l
    Public Function drop(ByVal l As UInt64) As event_comb
        Return Me.l.locked(Function() As Boolean
                               Return unlocked_drop(l)
                           End Function)
    End Function

    Private Function unlocked_drop(ByVal l As UInt64) As Boolean
        Dim cur As UInt64 = 0
        Return try_stream_length(cur) AndAlso (cur >= l AndAlso len(l))
    End Function

    ' clear entire virtdisk, i.e. drop(0)
    Public Function clear() As event_comb
        Return drop(0)
    End Function

    Public Function shrink_to_fit() As event_comb
        Return l.locked(Function() As Boolean
                            Return unlocked_shrink_to_fit()
                        End Function)
    End Function

    Private Function unlocked_shrink_to_fit() As Boolean
        Dim cur As UInt64 = 0
        If Not try_stream_length(cur) Then
            Return False
        End If
        Dim ms As MemoryStream = Nothing
        If direct_cast(stream(), ms) Then
            assert(cur <= max_int32)
            Try
                ms.Capacity() = CInt(cur)
                Return True
            Catch ex As ObjectDisposedException
                Return False
            End Try
        End If
        Return False
    End Function

    Public Function write(ByVal start As UInt64,
                          ByVal count As UInt32,
                          ByVal buff() As Byte,
                          Optional ByVal offset As UInt32 = 0) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If Not valid() Then
                                      Return False
                                  ElseIf count = 0 Then
                                      'for perf concern, do not set position if not needed
                                      Return goto_end()
                                  ElseIf offset > array_size(buff) OrElse
                                         count > array_size(buff) - offset OrElse
                                         start > CULng(max_int64) OrElse
                                         count > CULng(max_int64) - start Then
                                      Return False
                                  Else
                                      Return waitfor(l) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  If unlocked_fill(start + count) AndAlso
                                     pos(start) Then
                                      ec = s.send(buff, offset, count)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      l.release()
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  l.release()
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function write(ByVal start As UInt64,
                          ByVal buff() As Byte,
                          Optional ByVal offset As UInt32 = 0) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  If offset >= array_size(buff) Then
                                      Return False
                                  Else
                                      ec = write(start, array_size(buff) - offset, buff, offset)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Sub flush()
        If valid() Then
            Try
                stream().Flush()
            Catch ex As Exception
                raise_error(error_type.warning,
                            "failed to flush data into the underlying stream ",
                            file_name(),
                            ", ex ",
                            ex.details())
            End Try
        End If
    End Sub

    Public Sub close()
        Dispose()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If closed.mark_in_use() Then
            s.Dispose()
            GC.SuppressFinalize(Me)
        End If
    End Sub

    Protected NotOverridable Overrides Sub Finalize()
        Dispose()
        MyBase.Finalize()
    End Sub
End Class
