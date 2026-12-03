
Imports System.Runtime.CompilerServices
Imports osi.root.constants

Public Module _lcs
    Private Function lcs(Of T)(ByVal this() As T,
                               ByVal that() As T,
                               ByRef start As UInt32,
                               ByRef len As UInt32,
                               ByVal eq As Func(Of T, T, Boolean)) As Boolean
        assert(Not eq Is Nothing)
        If isemptyarray(this) OrElse isemptyarray(that) Then
            Return False
        Else
            Dim l(,) As UInt32 = Nothing
            ReDim l(1, array_size(that) - 1)
            Dim cl As Int32 = 0
            Dim best_start As UInt32 = 0
            Dim best_len As UInt32 = 0
            For i As UInt32 = 0 To array_size(this) - 1
                cl = (i And uint32_1)
                For j As UInt32 = 0 To array_size(that) - 1
                    If eq(this(i), that(j)) Then
                        l(cl, j) = 1
                        If i > 0 AndAlso j > 0 Then
                            l(cl, j) += l(1 - cl, j - 1)
                        End If

                        If l(cl, j) > best_len Then
                            best_len = l(cl, j)
                            best_start = i + uint32_1 - best_len
                        End If
                    Else
                        l(cl, j) = 0
                    End If
                Next
            Next
            If best_len > 0 Then
                start = best_start
                len = best_len
                Return True
            End If
            Return False
        End If
    End Function

    <Extension()> Public Function lcs(Of T)(ByVal this() As T,
                                            ByVal that() As T,
                                            ByRef start As UInt32,
                                            ByRef len As UInt32) As Boolean
        Return lcs(this,
                   that,
                   start,
                   len,
                   Function(ByVal a As T, ByVal b As T) As Boolean
                       Return equal(a, b)
                   End Function)
    End Function

    <Extension()> Public Function have_common_subsequence(Of T)(ByVal this() As T,
                                                                ByVal that() As T) As Boolean
        Return lcs(this, that, 0, 0)
    End Function

    <Extension()> Public Function lcs(ByVal this As String,
                                      ByVal that As String,
                                      ByRef start As UInt32,
                                      ByRef len As UInt32) As Boolean
        Return lcs(c_str(this), c_str(that), start, len, Function(a, b) a = b)
    End Function

    <Extension()> Public Function have_common_subsequence(ByVal this As String,
                                                          ByVal that As String) As Boolean
        Return lcs(this, that, 0, 0)
    End Function

    <Extension()> Public Function lcs(ByVal this As String,
                                      ByVal that As String,
                                      ByRef s As String) As Boolean
        Dim start As UInt32 = 0
        Dim len As UInt32 = 0
        If lcs(this, that, start, len) Then
            s = this.strmid(start, len)
            Return True
        Else
            Return False
        End If
    End Function

    <Extension()> Public Function lcs(ByVal this As String, ByVal that As String) As String
        Dim s As String = Nothing
        If lcs(this, that, s) Then
            Return s
        Else
            Return Nothing
        End If
    End Function
End Module
