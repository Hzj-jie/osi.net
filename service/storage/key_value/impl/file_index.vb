
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.constants.filesystem
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.argument
Imports osi.service.selector
Imports constructor = osi.service.device.constructor

<global_init(global_init_level.server_services)>
Public NotInheritable Class file_index
    Private Const ts_prefix As Byte = 0
    Private Const fn_prefix As Byte = 1
    Private Const buff_size As Int32 = 16 * 1024
    Private Const index_file As String = "$.fii"
    Private Const content_file As String = "$.fic"
    Private ReadOnly index As ikeyvalue
    Private ReadOnly owned_fces As fces
    Private ReadOnly dr As data_dir
    Private ReadOnly ci As capinfo

    Private Sub New(ByVal index As ikeyvalue, ByVal data_dir As String, ByVal owned_fces As fces)
        assert(Not index Is Nothing)
        Me.index = index
        Me.owned_fces = owned_fces
        Me.dr = New data_dir(data_dir)
        Me.ci = New capinfo(data_dir)
    End Sub

    Public Sub New(ByVal index As ikeyvalue, ByVal data_dir As String)
        Me.New(index, data_dir, Nothing)
    End Sub

    Friend Sub close()
        If Not owned_fces Is Nothing Then
            owned_fces.close()
        End If
    End Sub

    Private Shared Function gnew_owned(ByVal index As fces, ByVal data_dir As String) As file_index
        Return New file_index(adapter.ikeyvalue2_ikeyvalue(index), data_dir, index)
    End Function

    Public Shared Function gnew(Of T)(ByVal index As ikeyvalue2(Of T),
                                      ByVal data_dir As String) As file_index
        Return New file_index(adapter.ikeyvalue2_ikeyvalue(index), data_dir)
    End Function

    Public Shared Function ctor(ByVal index As ikeyvalue, ByVal data_dir As String) As istrkeyvt
        Return adapt(New file_index(index, data_dir))
    End Function

    Public Shared Function ctor(Of T)(ByVal index As ikeyvalue2(Of T),
                                      ByVal data_dir As String) As istrkeyvt
        Return adapt(gnew(index, data_dir))
    End Function

    Public Shared Function ctor(ByVal r As ref(Of file_index),
                                ByVal data_dir As String,
                                Optional ByVal buff_size As Int32 = npos,
                                Optional ByVal max_key_count As Int64 = npos) As event_comb
        Dim ec As event_comb = Nothing
        Dim f As ref(Of fces) = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Dim owned As New ref(Of singleentry)()
        Dim close_f As Action = Sub()
                                    If Not f Is Nothing AndAlso
                                       Not (+f) Is Nothing AndAlso
                                       owned.p.mark_in_use() Then
                                        f.get().close()
                                    End If
                                End Sub
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() OrElse data_dir.null_or_empty() Then
                        Return False
                    End If
                    f = New ref(Of fces)()
                    ec = fces.ctor(f,
                                   IO.Path.Combine(data_dir, index_file),
                                   IO.Path.Combine(data_dir, content_file),
                                   buff_size,
                                   max_key_count)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not cancelled.p.in_use() AndAlso ec.end_result() AndAlso owned.p.mark_in_use() Then
                        Return eva(r, gnew_owned(+f, data_dir)) AndAlso
                               goto_end()
                    End If
                    close_f()
                    Return False
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_f()
            End Sub)
    End Function

    Public Shared Function ctor(ByVal r As ref(Of istrkeyvt),
                                ByVal data_dir As String,
                                Optional ByVal buff_size As Int32 = npos,
                                Optional ByVal max_key_count As Int64 = npos) As event_comb
        Dim ec As event_comb = Nothing
        Dim p As ref(Of file_index) = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Dim owned As New ref(Of singleentry)()
        Dim close_p As Action = Sub()
                                    If Not p Is Nothing AndAlso
                                       Not (+p) Is Nothing AndAlso
                                       owned.p.mark_in_use() Then
                                        p.get().close()
                                    End If
                                End Sub
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() OrElse data_dir.null_or_empty() Then
                        Return False
                    End If
                    p = New ref(Of file_index)()
                    ec = ctor(p, data_dir, buff_size, max_key_count)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not cancelled.p.in_use() AndAlso ec.end_result() AndAlso owned.p.mark_in_use() Then
                        Return eva(r, adapt(+p)) AndAlso
                               goto_end()
                    End If
                    close_p()
                    Return False
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_p()
            End Sub)
    End Function

    Private Shared Function filename_key(ByVal key() As Byte) As Byte()
        Return merge_key(key, fn_prefix)
    End Function

    Private Shared Function timestamp_key(ByVal key() As Byte) As Byte()
        Return merge_key(key, ts_prefix)
    End Function

    Private Shared Function is_timestamp_key(ByVal key() As Byte, ByRef original() As Byte) As Boolean
        Return is_merged_key(key, ts_prefix, original)
    End Function

    Private Function new_filename(ByVal r As ref(Of String)) As event_comb
        Dim ec As event_comb = Nothing
        Dim s As String = Nothing
        Dim ex As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  ex = New ref(Of Boolean)()
                                  Return goto_next()
                              End Function,
                              Function() As Boolean
                                  s = strcat(guid_str(), extension_prefix, nowadays.milliseconds())
                                  ec = file_exists(dr.fullpath(s), ex)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      If Not (+ex) Then
                                          Return eva(r, s) AndAlso
                                                 goto_end()
                                      Else
                                          Return goto_prev()
                                      End If
                                  Else
                                      Return False
                                  End If
                              End Function)
    End Function

    Public Class atom
        Private ReadOnly filename As String
        Public ReadOnly ts_key() As Byte
        Public ReadOnly fn_key() As Byte
        Public ReadOnly timestamp As Int64
        Private ReadOnly fi As file_index

        Private Sub New(ByVal fi As file_index,
                        ByVal filename As String,
                        ByVal ts_key() As Byte,
                        ByVal fn_key() As Byte,
                        ByVal ts As Int64)
            assert(Not fi Is Nothing)
            Me.fi = fi
            Me.filename = filename
            Me.ts_key = ts_key
            Me.fn_key = fn_key
            Me.timestamp = ts
        End Sub

        Public Function full_file_path() As String
            Return fi.dr.fullpath(filename)
        End Function

        Public Shared Function ctor(ByVal fi As file_index,
                                    ByVal key() As Byte,
                                    ByVal o As ref(Of atom),
                                    ByVal found As ref(Of Boolean)) As event_comb
            assert(Not fi Is Nothing)
            Dim ec As event_comb = Nothing
            Dim b As ref(Of Byte()) = Nothing
            Dim ts_key() As Byte = Nothing
            Dim fn_key() As Byte = Nothing
            Dim ts As Int64 = 0
            Dim fn As String = Nothing
            Return New event_comb(Function() As Boolean
                                      b = New ref(Of Byte())()
                                      ts_key = timestamp_key(key)
                                      ec = fi.index.read(ts_key, b)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      If Not ec.end_result() Then
                                          Return False
                                      End If
                                      If Not to_timestamp(+b, ts) Then
                                          Return eva(o, DirectCast(Nothing, atom)) AndAlso
                                                 eva(found, False) AndAlso
                                                 goto_end()
                                      End If
                                      b.clear()
                                      fn_key = filename_key(key)
                                      ec = fi.index.read(fn_key, b)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      If Not ec.end_result() Then
                                          Return False
                                      End If
                                      fn = bytes_str(+b)
                                      If fn.null_or_empty() Then
                                          Return eva(o, DirectCast(Nothing, atom)) AndAlso
                                                 eva(found, False) AndAlso
                                                 goto_end()
                                      End If
                                      Return eva(o, New atom(fi, fn, ts_key, fn_key, ts)) AndAlso
                                             eva(found, True) AndAlso
                                             goto_end()
                                  End Function)
        End Function

        Public Shared Function ctor(ByVal fi As file_index,
                                    ByVal key() As Byte,
                                    ByVal o As ref(Of atom)) As event_comb
            Dim ec As event_comb = Nothing
            Dim a As ref(Of atom) = Nothing
            Dim found As ref(Of Boolean) = Nothing
            Return New event_comb(Function() As Boolean
                                      a = New ref(Of atom)()
                                      found = New ref(Of Boolean)()
                                      ec = ctor(fi, key, a, found)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return ec.end_result() AndAlso
                                             (+found) AndAlso
                                             eva(o, +a) AndAlso
                                             goto_end()
                                  End Function)
        End Function
    End Class

    Public Shared Function create(ByVal v As var, ByVal o As ref(Of file_index)) As event_comb
        Const buff_size As String = "buff-size"
        Const max_key_count As String = "max-key-count"
        Dim ec As event_comb = Nothing
        Dim local_o As ref(Of file_index) = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Dim owned As New ref(Of singleentry)()
        Dim close_o As Action = Sub()
                                    If Not local_o Is Nothing AndAlso
                                       Not (+local_o) Is Nothing AndAlso
                                       owned.p.mark_in_use() Then
                                        local_o.get().close()
                                    End If
                                End Sub
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() OrElse v Is Nothing OrElse v.other_values().empty() Then
                        Return False
                    Else
                        v.bind(buff_size,
                               max_key_count)
                        Dim bs As Int32 = 0
                        Dim mkc As Int64 = 0
                        bs = v.value(buff_size).to(Of Int32)(npos)
                        mkc = v.value(max_key_count).to(Of Int64)(npos)
                        local_o = New ref(Of file_index)()
                        ec = ctor(local_o,
                                  v.other_values()(0),
                                  bs,
                                  mkc)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    If Not cancelled.p.in_use() AndAlso ec.end_result() AndAlso owned.p.mark_in_use() Then
                        Return eva(o, +local_o) AndAlso
                               goto_end()
                    End If
                    close_o()
                    Return False
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_o()
            End Sub)
    End Function

    Public Shared Function create(ByVal v As var, ByVal o As ref(Of istrkeyvt)) As event_comb
        Dim ec As event_comb = Nothing
        Dim p As ref(Of file_index) = Nothing
        Dim cancelled As New ref(Of singleentry)()
        Dim owned As New ref(Of singleentry)()
        Dim close_p As Action = Sub()
                                    If Not p Is Nothing AndAlso
                                       Not (+p) Is Nothing AndAlso
                                       owned.p.mark_in_use() Then
                                        p.get().close()
                                    End If
                                End Sub
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If cancelled.p.in_use() Then
                        Return False
                    End If
                    p = New ref(Of file_index)()
                    ec = create(v, p)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not cancelled.p.in_use() AndAlso ec.end_result() AndAlso owned.p.mark_in_use() Then
                        Return assert(Not +p Is Nothing) AndAlso
                               eva(o, adapt(+p)) AndAlso
                               goto_end()
                    End If
                    close_p()
                    Return False
                End Function},
            Sub()
                cancelled.p.mark_in_use()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_p()
            End Sub)
    End Function

    Public Shared Function create_as_file_index(ByVal v As var) As async_getter(Of file_index)
        Return async_preparer.[New](Function(p As ref(Of file_index)) As event_comb
                                        Return create(v, p)
                                    End Function)
    End Function

    Public Shared Function create_as_istrkeyvt(ByVal v As var) As async_getter(Of istrkeyvt)
        Return async_preparer.[New](Function(p As ref(Of istrkeyvt)) As event_comb
                                        Return create(v, p)
                                    End Function)
    End Function

    Private Shared Sub init()
        assert(ts_prefix <> fn_prefix)
        assert(constructor.register("file-index", AddressOf create_as_istrkeyvt))
    End Sub
End Class
