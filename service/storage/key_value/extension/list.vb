
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

Public Module _list
    Private NotInheritable Class list_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    <Extension()> Public Function push_back(ByVal this As istrkeyvt,
                                            ByVal key As String,
                                            ByVal value() As Byte,
                                            ByVal ts As Int64,
                                            ByVal result As ref(Of Boolean)) As event_comb
        If this Is Nothing Then
            Return Nothing
        End If
        Return this.append(key, chunk.from_bytes(value), ts, result)
    End Function

    <Extension()> Public Function push_back(ByVal this As istrkeyvt,
                                            ByVal key As String,
                                            ByVal value As String,
                                            ByVal ts As Int64,
                                            ByVal result As ref(Of Boolean)) As event_comb
        Return push_back(this, key, str_bytes(value), ts, result)
    End Function

    <Extension()> Public Function push_back(ByVal this As istrkeyvt,
                                            ByVal key As String,
                                            ByVal value() As Byte,
                                            ByVal result As ref(Of Boolean)) As event_comb
        Return push_back(this, key, value, now_as_timestamp(), result)
    End Function

    <Extension()> Public Function push_back(ByVal this As istrkeyvt,
                                            ByVal key As String,
                                            ByVal value As String,
                                            ByVal result As ref(Of Boolean)) As event_comb
        Return push_back(this, key, str_bytes(value), result)
    End Function

    Private Function read(ByVal d As Func(Of ref(Of Byte()), event_comb),
                          ByVal result As ref(Of vector(Of Byte())),
                          Optional ByVal on_success As Action = Nothing) As event_comb
        assert(Not d Is Nothing)
        Dim ec As event_comb = Nothing
        Dim p As ref(Of Byte()) = Nothing
        Return New list_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    p = New ref(Of Byte())()
                    ec = d(p)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If ec.end_result() AndAlso eva(result, chunks.parse_or_null(+p)) Then
                        If Not on_success Is Nothing Then
                            on_success()
                        End If
                        Return goto_end()
                    End If
                    Return False
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    <Extension()> Public Function read(ByVal this As istrkeyvt,
                                       ByVal key As String,
                                       ByVal result As ref(Of vector(Of Byte())),
                                       ByVal ts As ref(Of Int64)) As event_comb
        If this Is Nothing Then
            Return Nothing
        End If
        Dim local_ts As New ref(Of Int64)()
        Return read(Function(p As ref(Of Byte())) As event_comb
                        Return this.read(key, p, local_ts)
                    End Function,
                    result,
                    Sub()
                        eva(ts, +local_ts)
                    End Sub)
    End Function

    <Extension()> Public Function read(ByVal this As istrkeyvt,
                                       ByVal key As String,
                                       ByVal result As ref(Of vector(Of Byte()))) As event_comb
        If this Is Nothing Then
            Return Nothing
        End If
        Return read(Function(p As ref(Of Byte())) As event_comb
                        Return this.read(key, p)
                    End Function,
                    result)
    End Function

    Private Function read(ByVal d As Func(Of ref(Of vector(Of Byte())), event_comb),
                          ByVal result As ref(Of vector(Of String)),
                          Optional ByVal on_success As Action = Nothing) As event_comb
        assert(Not d Is Nothing)
        Dim ec As event_comb = Nothing
        Dim r As ref(Of vector(Of Byte())) = Nothing
        Return New list_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    r = New ref(Of vector(Of Byte()))()
                    ec = d(r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end_result() Then
                        Return False
                    End If
                    If (+r) Is Nothing Then
                        eva(result, DirectCast(Nothing, vector(Of String)))
                        If Not on_success Is Nothing Then
                            on_success()
                        End If
                        Return goto_end()
                    End If
                    Dim vs As New vector(Of String)()
                    Dim i As UInt32 = 0
                    While i < (+r).size()
                        Dim s As String = Nothing
                        If Not bytes_serializer.from_bytes(If((+r)(i), default_array(Of Byte).empty), s) Then
                            Return False
                        End If
                        vs.emplace_back(s)
                        i += uint32_1
                    End While
                    eva(result, vs)
                    If Not on_success Is Nothing Then
                        on_success()
                    End If
                    Return goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    <Extension()> Public Function read(ByVal this As istrkeyvt,
                                       ByVal key As String,
                                       ByVal result As ref(Of vector(Of String)),
                                       ByVal ts As ref(Of Int64)) As event_comb
        Dim local_ts As New ref(Of Int64)()
        Return read(Function(r As ref(Of vector(Of Byte()))) As event_comb
                        Return read(this, key, r, local_ts)
                    End Function,
                    result,
                    Sub()
                        eva(ts, +local_ts)
                    End Sub)
    End Function

    <Extension()> Public Function read(ByVal this As istrkeyvt,
                                       ByVal key As String,
                                       ByVal result As ref(Of vector(Of String))) As event_comb
        Return read(Function(r As ref(Of vector(Of Byte()))) As event_comb
                        Return read(this, key, r)
                    End Function,
                    result)
    End Function

    <Extension()> Public Function contains(ByVal i As istrkeyvt,
                                           ByVal key As String,
                                           ByVal v() As Byte,
                                           ByVal r As ref(Of Boolean)) As event_comb
        Dim ec As event_comb = Nothing
        Dim p As ref(Of Byte()) = Nothing
        Return New list_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If i Is Nothing Then
                        Return False
                    End If
                    p = New ref(Of Byte())()
                    ec = i.read(key, p)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(r, chunks.contains(+p, v)) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    <Extension()> Public Function contains(ByVal i As istrkeyvt,
                                           ByVal key As String,
                                           ByVal v As String,
                                           ByVal r As ref(Of Boolean)) As event_comb
        Return contains(i, key, str_bytes(v), r)
    End Function

    <Extension()> Public Function unique_push_back(ByVal i As istrkeyvt,
                                                   ByVal key As String,
                                                   ByVal value() As Byte,
                                                   ByVal r As ref(Of Boolean)) As event_comb
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Boolean) = Nothing
        Return New list_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    local_r = New ref(Of Boolean)()
                    ec = contains(i, key, value, local_r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end_result() Then
                        Return False
                    End If
                    If (+local_r) Then
                        Return eva(r, False) AndAlso
                               goto_end()
                    End If
                    ec = push_back(i, key, value, local_r)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(r, +local_r) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    <Extension()> Public Function unique_push_back(ByVal i As istrkeyvt,
                                                   ByVal key As String,
                                                   ByVal value As String,
                                                   ByVal r As ref(Of Boolean)) As event_comb
        Return unique_push_back(i, key, str_bytes(value), r)
    End Function
End Module
