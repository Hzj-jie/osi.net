
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector

Public Module _unordered_set
    <Extension()> Public Function stream(Of T)(ByVal this As unordered_set(Of T)) As stream(Of T)
        Return New stream(Of T).container(Of unordered_set(Of T))(this)
    End Function

    <Extension()> Public Function null_or_empty(Of T)(ByVal this As unordered_set(Of T)) As Boolean
        Return this Is Nothing OrElse this.empty()
    End Function
End Module

Public NotInheritable Class unordered_set
    Public Shared Function [of](Of T)(ByVal ParamArray vs() As T) As unordered_set(Of T)
        Dim r As New unordered_set(Of T)()
        For i As Int32 = 0 To array_size_i(vs) - 1
            r.insert(vs(i))
        Next
        Return r
    End Function

    Public Shared Function emplace_of(Of T)(ByVal ParamArray vs() As T) As unordered_set(Of T)
        Dim r As New unordered_set(Of T)()
        For i As Int32 = 0 To array_size_i(vs) - 1
            r.emplace(vs(i))
        Next
        Return r
    End Function

    Private Sub New()
    End Sub
End Class
