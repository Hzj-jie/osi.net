
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils

Partial Public Class rlexer
    Public Class matching_group_creator
        Private Sub New()
        End Sub

        Public Shared Function create(ByVal i As String, ByRef o As matching_group) As Boolean
            Dim pos As UInt32 = uint32_0
            Dim r As matching_group = Nothing
            If create(i, pos, r) AndAlso pos = strlen(i) Then
                o = r
                Return True
            End If
            Return False
        End Function

        'the input string i should be pre-processed, i.e. all the characters have been escaped.
        Public Shared Function create(ByVal i As String, ByRef pos As UInt32, ByRef o As matching_group) As Boolean
            If strlen(i) <= pos Then
                Return False
            Else
                If i(pos) = characters.matching_group_start Then
                    Dim p As UInt32 = pos + uint32_1
                    Dim e As Int32 = strindexof(i, characters.matching_group_end, p, uint32_1)
                    If e = npos Then
                        Return False
                    Else
                        assert(e >= p)
                        Dim r As matching_group = Nothing
                        If (e <> p + uint32_1 OrElse i(p) <> characters.any_matching) AndAlso
                           Not string_matching_group.create_as_multi_matches(i, p, CUInt(e) - p, r) Then
                            Return False
                        Else
                            If r Is Nothing Then
                                r = New any_character_matching_group()
                            End If
                            p = CUInt(e) + uint32_1
                            While p < strlen(i)
                                If i(p) = characters.multi_matching Then
                                    r = New multi_matching_group(r)
                                    p += uint32_1
                                ElseIf i(p) = characters.any_matching Then
                                    r = New any_matching_group(r)
                                    p += uint32_1
                                ElseIf i(p) = characters.optional_matching Then
                                    r = New optional_matching_group(r)
                                    p += uint32_1
                                ElseIf i(p) = characters.reverse_matching Then
                                    r = New reverse_matching_group(r)
                                    p += uint32_1
                                ElseIf i(p) = characters.unmatched_matching Then
                                    r = New unmatched_matching_group(r)
                                    p += uint32_1
                                Else
                                    Exit While
                                End If
                            End While
                            pos = p
                            o = r
                            Return True
                        End If
                    End If
                Else
                    Dim e As Int32 = strindexof(i, characters.matching_group_start, pos, uint32_1)
                    If e = npos Then
                        e = strlen(i)
                    End If
                    o = New string_matching_group(strmid(i, pos, CUInt(e) - pos))
                    pos = e
                    Return True
                End If
            End If
        End Function
    End Class

End Class
