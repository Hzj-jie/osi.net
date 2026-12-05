
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils

Public Module _tagparser
    Private ReadOnly attribute_surrounding() As pair(Of String, String)

    Sub New()
        attribute_surrounding = {pair.emplace_of(constants.value_leading_str,
                                                   constants.value_final_str),
                                 pair.emplace_of(constants.value_leading_2_str,
                                                   constants.value_final_2_str)}
    End Sub

    Public Function parse_tag(ByVal line As String,
                              ByRef tag As String,
                              ByRef attributes As vector(Of pair(Of String, String))) As Boolean
        Return parse_tag(line,
                         tag,
                         attributes,
                         Nothing,
                         Nothing,
                         True)
    End Function

    Public Function parse_tag(ByVal line As String,
                              ByRef tag As String,
                              ByRef attributes As vector(Of pair(Of String, String)),
                              ByRef self_close As Boolean,
                              ByRef close_tag As Boolean) As Boolean
        Return parse_tag(line,
                         tag,
                         attributes,
                         self_close,
                         close_tag,
                         True)
    End Function

    Public Function parse_tag(ByVal line As String,
                              ByRef tag As String,
                              ByRef attributes As vector(Of pair(Of String, String)),
                              ByRef self_close As Boolean,
                              ByRef close_tag As Boolean,
                              ByVal remove_attribute_surroundings As Boolean) As Boolean
        If line.null_or_empty() Then
            Return False
        Else
            line = line.Trim()
            If strstartwith(line, constants.tag_leading_str) AndAlso
               strendwith(line, constants.tag_final_str) Then
                line = strmid(line,
                              constants.tag_leading_len,
                              strlen(line) - constants.tag_leading_len - constants.tag_final_len)
                If line.null_or_empty() Then
                    'line = <>
                    Return False
                Else
                    line = line.Trim()
                    If line.null_or_empty() OrElse
                       strstartwith(line, constants.tag_leading_str) OrElse
                       strendwith(line, constants.tag_final_str) Then
                        'line = <    > or line = <<abc ...
                        Return False
                    Else
                        Dim parsed_self_close As Boolean = False
                        Dim parsed_close_tag As Boolean = False
                        If strendwith(line, constants.tag_close_mark_str) Then
                            parsed_self_close = True
                            line = strleft(line, strlen(line) - constants.tag_close_mark_len)
                        ElseIf strstartwith(line, constants.tag_close_mark_str) Then
                            parsed_close_tag = True
                            line = strright(line, strlen(line) - constants.tag_close_mark_len)
                        End If
                        If line.null_or_empty() Then
                            Return False
                        End If
                        line = line.Trim()
                        If line.null_or_empty() OrElse
                           strstartwith(line, constants.tag_close_mark_str) OrElse
                           strendwith(line, constants.tag_close_mark_str) Then
                            'line = <// abc> or <abc //> or </ > or < />
                            Return False
                        Else
                            Dim v As vector(Of String) = Nothing
                            If strsplit(line, attribute_surrounding, v, True, False, False) AndAlso
                               Not v Is Nothing AndAlso
                               Not v.empty() Then
                                Dim parsed_tag As String = v(0)
                                Dim parsed_attrs As New vector(Of pair(Of String, String))()
                                For i As Int32 = 1 To CInt(v.size()) - 1
                                    Dim f As String = Nothing
                                    Dim s As String = Nothing
                                    If strsep(v(CUInt(i)), f, s, constants.attribute_separator_str, False) AndAlso
                                       Not f Is Nothing Then
                                        f = f.Trim()
                                        If Not s Is Nothing Then
                                            s = s.Trim()
                                        End If
                                        If f.null_or_empty() Then
                                            Return False
                                        Else
                                            If remove_attribute_surroundings AndAlso
                                               Not s.null_or_empty() Then
                                                assert(array_size(attribute_surrounding) = 2)
                                                If strlen(s) >= constants.value_leading_len + constants.value_final_len AndAlso
                                                   strstartwith(s, constants.value_leading_str) AndAlso
                                                   strendwith(s, constants.value_final_str) Then
                                                    s = strmid(s,
                                                               constants.value_leading_len,
                                                               strlen(s) -
                                                               constants.value_leading_len -
                                                               constants.value_final_len)
                                                ElseIf strlen(s) >= constants.value_leading_2_len + constants.value_final_2_len AndAlso
                                                       strstartwith(s, constants.value_leading_2_str) AndAlso
                                                       strendwith(s, constants.value_final_2_str) Then
                                                    s = strmid(s,
                                                               constants.value_leading_2_len,
                                                               strlen(s) -
                                                               constants.value_leading_2_len -
                                                               constants.value_final_2_len)
                                                End If
                                            End If
                                            parsed_attrs.emplace_back(pair.emplace_of(f, s))
                                        End If
                                    Else
                                        Return False
                                    End If
                                Next
                                tag = parsed_tag
                                attributes = parsed_attrs
                                self_close = parsed_self_close
                                close_tag = parsed_close_tag
                                Return True
                            Else
                                Return False
                            End If
                        End If
                    End If
                End If
            Else
                Return False
            End If
        End If
    End Function
End Module
