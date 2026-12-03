
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.service.dataprovider

Friend NotInheritable Class config_streamreader_dataloader
    Inherits streamreader_dataloader(Of config)

    Private ReadOnly c As characters
    Private ReadOnly base_fs As filter_selector
    Private ReadOnly static_variants As vector(Of pair(Of String, String))

    Public Sub New(ByVal c As characters,
                   ByVal fs As filter_selector,
                   ByVal static_variants As vector(Of pair(Of String, String)))
        assert(Not c Is Nothing)
        assert(Not fs Is Nothing)
        Me.c = c
        Me.base_fs = fs
        Me.static_variants = static_variants
    End Sub

    Private NotInheritable Class session
        Public ReadOnly fs As filter_selector
        Public ReadOnly rc As raw_config
        Public rs As raw_section
        Public ignore_section As Boolean

        Public Sub New(ByVal fs As filter_selector)
            assert(Not fs Is Nothing)
            Me.fs = fs
            rc = New raw_config()
        End Sub
    End Class

    Private Function split_filter_value(ByVal f As String,
                                        ByVal r As vector(Of pair(Of String, String))) As Boolean
        assert(Not f.null_or_empty())
        assert(Not r Is Nothing)
        Dim v As String = Nothing
        If strsep(f, f, v, c.filter_key_value_separator, False) AndAlso
           Not f.null_or_empty() AndAlso
           Not v.null_or_empty() Then
            r.push_back(pair.of(f, v))
            Return True
        End If
        Return False
    End Function

    Private Function split_filters(ByVal f As String,
                                   ByRef r As vector(Of pair(Of String, String))) As Boolean
        If Not f.null_or_empty() Then
            Dim ss() As String = If(c.filter_separator.null_or_empty(),
                                    New String() {f},
                                    f.Split(New String() {c.filter_separator}, StringSplitOptions.None))
            assert(array_size(ss) > 0)
            r = New vector(Of pair(Of String, String))()
            For i As Int32 = 0 To array_size_i(ss) - 1
                If Not ss(i).null_or_empty() AndAlso
                   Not split_filter_value(ss(i), r) Then
                    Return False
                End If
            Next
        End If
        Return True
    End Function

    Private Function split_key(ByRef k As String,
                               ByRef sf As vector(Of pair(Of String, String)),
                               ByRef df As vector(Of pair(Of String, String))) As Boolean
        Dim sfs As String = Nothing
        Dim dfs As String = Nothing
        strsep(k, sfs, k, c.static_filter_mark, False)
        strsep(k, k, dfs, c.dynamic_filter_mark, False)
        If k.null_or_empty() Then
            Return False
        End If

        Return split_filters(sfs, sf) AndAlso
               split_filters(dfs, df)
    End Function

    Private Sub load_line(ByVal l As String, ByVal s As session)
        If l.null_or_empty() Then
            Return
        End If
        If l.strstartwith(c.remark, False) Then
            Return
        End If
        Dim v As String = Nothing
        Dim is_section_line As Boolean = strlen(l) >= strlen(c.section_left) + strlen(c.section_right) AndAlso
                                         strstartwith(l, c.section_left, False) AndAlso
                                         strendwith(l, c.section_right, False)
        If is_section_line Then
            l = strmid(l,
                       strlen(c.section_left),
                       strlen(l) - strlen(c.section_left) - strlen(c.section_right))
            If l.null_or_empty() Then
                raise_error(error_type.warning,
                            "a line with only section begin and section end, ignore")
                Return
            End If
            l = l.Trim()
            If l.null_or_empty() Then
                raise_error(error_type.warning,
                            "a line with only section begin, section end and blanks, ignore")
                Return
            End If
        Else
            If s.ignore_section Then
                Return
            End If
            If strsep(l, l, v, c.key_value_separator, False) Then
                If l.null_or_empty() Then
                    If v.null_or_empty() Then
                        raise_error(error_type.warning,
                                    "a line with only key value separator, ignore")
                        Return
                    Else
                        l = v
                        v = ""
                    End If
                End If
            Else
                assert(Not l.null_or_empty())
                v = ""
            End If
        End If

        assert(Not l.null_or_empty())
        Dim sf As vector(Of pair(Of String, String)) = Nothing
        Dim df As vector(Of pair(Of String, String)) = Nothing
        If Not split_key(l, sf, df) Then
            raise_error(error_type.warning,
                        "cannot split static filters and dynamic filters from key ",
                        l,
                        ", ignore")
            Return
        End If

        If is_section_line Then
            inject_section(s)
            If static_filter.match(s.fs, sf, static_variants) Then
                s.rs = New raw_section(l, df)
                s.ignore_section = False
            Else
                s.ignore_section = True
            End If
        Else
            If static_filter.match(s.fs, sf, static_variants) Then
                If s.rs Is Nothing Then
                    If Not df Is Nothing Then
                        raise_error(error_type.warning,
                                    "dynamic filter does not work with filter selector configuration, ignore")
                        Return
                    End If
                    s.fs.set(l, v)
                Else
                    s.rs.insert(l, v, df)
                End If
            End If
        End If
    End Sub

    Private Shared Sub inject_section(ByVal s As session)
        assert(Not s Is Nothing)
        If Not s.rs Is Nothing AndAlso Not s.rs.empty() Then
            s.rc.insert(s.rs.name(), New section(s.fs, s.rs), s.rs.raw_filters())
        End If
        s.rs = Nothing
    End Sub

    Protected Overrides Function load(ByVal s As StreamReader, ByRef result As config) As Boolean
        Dim sec As session = New session(copy(base_fs))
        Dim l As String = s.ReadLine()
        While Not l Is Nothing
            l = l.Trim()
            load_line(l, sec)
            l = s.ReadLine()
        End While
        inject_section(sec)
        result = New config(sec.fs, sec.rc)
        Return True
    End Function
End Class
