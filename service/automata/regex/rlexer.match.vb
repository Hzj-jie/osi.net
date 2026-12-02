
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation

Partial Public NotInheritable Class rlexer
    'parse the input into a list of words
    Public Function match(ByVal i As String,
                          ByVal start As UInt32,
                          ByVal [end] As UInt32,
                          ByRef o As vector(Of typed_word)) As Boolean
        If start > [end] OrElse strlen(i) < [end] Then
            Return False
        End If
        If start = [end] Then
            Return True
        End If
        If rs.empty() Then
            Return False
        End If
        Dim res As vector(Of typed_word) = If(o Is Nothing, New vector(Of typed_word)(), o)
        Dim saved_size As UInt32 = res.size()
        Dim j As UInt32 = start
        While j < [end]
            Dim matches As New vector(Of pair(Of UInt32, UInt32))()
            For k As UInt32 = 0 To rs.size() - uint32_1
                assert(Not rs(k) Is Nothing)
                If word_choice = match_choice.greedy Then
                    Dim new_pos As UInt32 = 0
                    If rs(k).longest_match(i, j, [end], new_pos) Then
                        assert(new_pos > j AndAlso new_pos <= [end])
                        matches.emplace_back(pair.emplace_of(k, new_pos))
                    End If
                Else
                    Dim v As vector(Of UInt32) = Nothing
                    If rs(k).match(i, j, v) AndAlso assert(Not v.null_or_empty()) Then
                        For l As UInt32 = 0 To v.size() - uint32_1
                            If v(l) > j AndAlso v(l) <= [end] Then
                                matches.emplace_back(pair.emplace_of(k, v(l)))
                                If word_choice = match_choice.first_defined OrElse v(l) = [end] Then
                                    Exit For
                                End If
                            End If
                        Next
                    End If
                End If
                If Not matches.empty() AndAlso
                   (type_choice = match_choice.first_defined OrElse matches.back().second = [end]) Then
                    Exit For
                End If
            Next
            If matches.empty() Then
                res.resize(saved_size)
                Return False
            End If
            If matches.back().second = [end] Then
                res.emplace_back(New typed_word(i,
                                                j,
                                                matches.back().second,
                                                matches.back().first))
                o = res
                Return True
            End If
            If matches.size() = uint32_1 Then
                res.emplace_back(New typed_word(i, j, matches(0).second, matches(0).first))
                j = matches(0).second
            ElseIf type_choice = match_choice.multipath OrElse type_choice = match_choice.first_defined Then
                Dim branch_size As UInt32 = res.size()
                For k As UInt32 = 0 To matches.size() - uint32_1
                    res.emplace_back(New typed_word(i, j, matches(k).second, matches(k).first))
                    If match(i, matches(k).second, [end], res) Then
                        o = res
                        Return True
                    End If
                    res.resize(branch_size)
                Next
                res.resize(saved_size)
                Return False
            Else
                assert(type_choice = match_choice.greedy)
                Dim max_id As UInt32 = 0
                For k As UInt32 = uint32_1 To matches.size() - uint32_1
                    If matches(k).second > matches(max_id).second Then
                        max_id = k
                    End If
                Next
                If word_choice = match_choice.multipath Then
                    Dim winning_type As UInt32 = matches(max_id).first
                    Dim candidates As New vector(Of UInt32)()
                    For k As UInt32 = 0 To matches.size() - uint32_1
                        If matches(k).first = winning_type AndAlso candidates.find(matches(k).second) = npos Then
                            candidates.emplace_back(matches(k).second)
                        End If
                    Next
                    If candidates.size() > uint32_1 Then
                        Dim ordered() As UInt32 = candidates.stream().to_array()
                        System.Array.Sort(ordered)
                        Dim branch_size As UInt32 = res.size()
                        For k As Int32 = ordered.Length() - 1 To 0 Step -1
                            res.emplace_back(New typed_word(i, j, ordered(k), winning_type))
                            If match(i, ordered(k), [end], res) Then
                                o = res
                                Return True
                            End If
                            res.resize(branch_size)
                        Next
                        res.resize(saved_size)
                        Return False
                    End If
                End If
                res.emplace_back(New typed_word(i, j, matches(max_id).second, matches(max_id).first))
                j = matches(max_id).second
            End If
        End While
        If j = [end] Then
            o = res
            Return True
        End If
        res.resize(saved_size)
        Return False
    End Function

    Public Function match(ByVal i As String,
                          ByVal start As UInt32,
                          ByRef o As vector(Of typed_word)) As Boolean
        Return match(i, start, strlen(i), o)
    End Function

    Public Function match(ByVal i As String, ByRef o As vector(Of typed_word)) As Boolean
        Return match(i, uint32_0, o)
    End Function
End Class
