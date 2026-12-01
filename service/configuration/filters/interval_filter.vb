
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.service.configuration.constants.interval_filter
Imports cons = osi.service.configuration.constants.interval_filter

Public Class interval_filter(Of T)
    Inherits cast_compare_validation(Of T, s)
    Implements ifilter

    Public Structure s
        Public ReadOnly min As T
        Public ReadOnly max As T
        Public ReadOnly include_min As Boolean
        Public ReadOnly include_max As Boolean

        Public Sub New(ByVal min As T,
                       ByVal max As T,
                       ByVal include_min As Boolean,
                       ByVal include_max As Boolean)
            Me.min = min
            Me.max = max
            Me.include_min = include_min
            Me.include_max = include_max
        End Sub
    End Structure

    Shared Sub New()
        assert(strlen(cons.include_min) = 1)
        assert(strlen(cons.include_max) = 1)
        assert(strlen(cons.exclude_min) = 1)
        assert(strlen(cons.exclude_max) = 1)
    End Sub

    Public Sub New(ByVal s As String)
        MyBase.New(s)
    End Sub

    Public Function match(ByVal i As String) As Boolean Implements ifilter.match
        Dim o As T = Nothing
        Return validate() AndAlso cast(i, o) AndAlso
               If(store().include_min, less_or_equal(store().min, o), less(store().min, o)) AndAlso
               If(store().include_max, less_or_equal(o, store().max), less(o, store().max))
    End Function

    Protected NotOverridable Overrides Function parse(ByVal s As String, ByRef o As s) As Boolean
        If s.null_or_whitespace() Then
            Return False
        End If

        Dim include_min As Boolean = False
        Dim include_max As Boolean = False
        Dim inner As String = s.Trim()
        If inner.Chars(0) = cons.include_min OrElse inner.Chars(0) = cons.exclude_min Then
            include_min = (inner.Chars(0) = cons.include_min)
            inner = inner.Substring(1)
        End If
        If Not inner.null_or_empty() AndAlso
           (inner.Chars(inner.Length() - 1) = cons.include_max OrElse
            inner.Chars(inner.Length() - 1) = cons.exclude_max) Then
            include_max = (inner.Chars(inner.Length() - 1) = cons.include_max)
            inner = inner.Substring(0, inner.Length() - 1)
        End If
        inner = inner.Trim()
        If inner.null_or_empty() Then
            Return False
        End If

        Dim min_s As String = Nothing
        Dim max_s As String = Nothing
        Dim comma_idx As Int32 = inner.IndexOf(character.comma)
        If comma_idx <> npos Then
            If inner.IndexOf(character.comma, comma_idx + 1) <> npos Then
                Return False
            End If
            min_s = inner.Substring(0, comma_idx).Trim()
            max_s = inner.Substring(comma_idx + 1).Trim()
        Else
            Dim sep_idx As Int32 = inner.IndexOf(character.minus_sign, 1)
            If sep_idx = npos Then
                Return False
            End If
            min_s = inner.Substring(0, sep_idx).Trim()
            max_s = inner.Substring(sep_idx + 1).Trim()
            If max_s.null_or_empty() OrElse max_s.IndexOf(character.minus_sign, 1) <> npos Then
                Return False
            End If
        End If

        If min_s.null_or_empty() OrElse max_s.null_or_empty() Then
            Return False
        End If
        Dim min As T = Nothing
        Dim max As T = Nothing
        If cast(min_s, min) AndAlso cast(max_s, max) Then
            o = New s(min, max, include_min, include_max)
            Return True
        End If
        Return False
    End Function
End Class
