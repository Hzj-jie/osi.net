
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils

Partial Public Class redundance_distributor
    Implements iredundance_distributor

    Public Function expired() As ref(Of singleentry) Implements iredundance_distributor.expired
        Return exp
    End Function

    Public Function modify(ByVal key As String,
                           ByVal value() As Byte,
                           ByVal ts As Int64,
                           ByVal excluded_nodes() As Boolean) As event_comb _
                          Implements iredundance_distributor.modify
        assert(array_size(excluded_nodes) = container.size())
        Dim ecs As vector(Of event_comb) = Nothing
        Dim rs As vector(Of ref(Of Boolean)) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    ecs = New vector(Of event_comb)()
                    rs = New vector(Of ref(Of Boolean))()
                    For i As Int32 = 0 To CInt(container.size()) - 1
                        If Not excluded_nodes(i) Then
                            Dim ec As event_comb = Nothing
                            Dim r As New ref(Of Boolean)()
                            ec = container(i).modify(key, value, ts, r)
                            ecs.emplace_back(ec)
                            rs.emplace_back(r)
                        End If
                    Next
                    If ecs.empty() Then
                        Return goto_end()
                    Else
                        Return waitfor(+ecs) AndAlso
                               goto_next()
                    End If
                End Function,
                Function() As Boolean
                    assert(ecs.size() = rs.size())
                    Dim i As UInt32 = uint32_0
                    While i < ecs.size()
                        If Not ecs(i).end_result() OrElse Not (+(rs(i))) Then
                            Return False
                        End If
                        i += uint32_1
                    End While
                    Return goto_end()
                End Function},
            Sub()
                If Not ecs Is Nothing Then
                    Dim i As UInt32 = uint32_0
                    While i < ecs.size()
                        If Not ecs(i) Is Nothing AndAlso Not ecs(i).end() Then
                            ecs(i).cancel()
                        End If
                        i += uint32_1
                    End While
                End If
            End Sub)
    End Function

    Public Function read(ByVal key As String,
                         ByVal result As ref(Of Byte()),
                         ByVal ts As ref(Of Int64),
                         ByVal nodes_result As ref(Of Boolean())) As event_comb _
                        Implements iredundance_distributor.read
        Dim bs() As ref(Of Byte()) = Nothing
        Dim tss() As ref(Of Int64) = Nothing
        Dim ecs() As event_comb = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    ReDim bs(CInt(container.size()) - 1)
                    ReDim tss(CInt(container.size()) - 1)
                    ReDim ecs(CInt(container.size()) - 1)
                    For i As Int32 = 0 To CInt(container.size()) - 1
                        bs(i) = New ref(Of Byte())()
                        tss(i) = New ref(Of Int64)()
                        ecs(i) = container(i).read(key, bs(i), tss(i))
                    Next
                    Return waitfor(ecs) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Dim nr() As Boolean = Nothing
                    Dim br() As Byte = Nothing
                    Dim bt As Int64 = 0
                    Return compare(ecs, bs, tss, nr, br, bt) AndAlso
                           eva(result, br) AndAlso
                           eva(ts, bt) AndAlso
                           eva(nodes_result, nr) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ecs Is Nothing Then
                    For i As Int32 = 0 To array_size_i(ecs) - 1
                        If Not ecs(i) Is Nothing AndAlso Not ecs(i).end() Then
                            ecs(i).cancel()
                        End If
                    Next
                End If
            End Sub)
    End Function

    Public Function wrappered() As key_locked_istrkeyvt Implements iredundance_distributor.wrappered
        Return wrap
    End Function
End Class
