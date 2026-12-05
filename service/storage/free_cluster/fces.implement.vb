
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports store_t = osi.root.formation.unordered_map(Of osi.root.connector.array_ref(Of Byte),
                                                      osi.root.formation.pair(Of System.Int64, System.Int64))

Partial Public NotInheritable Class fces
    Implements ikeyvalue2(Of store_t.iterator)

    Public Function append_existing(ByVal it As store_t.iterator,
                                    ByVal value() As Byte,
                                    ByVal result As ref(Of Boolean)) As event_comb _
                                   Implements ikeyvalue2(Of store_t.iterator).append_existing
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  Dim cid As Int64 = 0
                                  If find_cluster_id(it, Nothing, cid) Then
                                      local_r = New ref(Of Boolean)()
                                      ec = content.append(cid, value, local_r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         eva(result, +local_r) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function capacity(ByVal result As ref(Of Int64)) As event_comb _
                            Implements ikeyvalue2(Of store_t.iterator).capacity
        Return sync_async(Function() As Int64
                              Dim r As UInt64 = content.capacity()
                              If r > max_int64 Then
                                  Return max_int64
                              Else
                                  Return CLng(r)
                              End If
                          End Function,
                          result,
                          +result)
    End Function

    Public Function delete_existing(ByVal it As store_t.iterator,
                                    ByVal result As ref(Of Boolean)) As event_comb _
                                   Implements ikeyvalue2(Of store_t.iterator).delete_existing
        Dim ec1 As event_comb = Nothing
        Dim ec2 As event_comb = Nothing
        Dim r1 As ref(Of Boolean) = Nothing
        Dim r2 As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  Dim iid As Int64 = 0
                                  Dim cid As Int64 = 0
                                  If find_cluster_id(it, iid, cid) Then
                                      r1 = New ref(Of Boolean)()
                                      r2 = New ref(Of Boolean)()
                                      ec1 = index.delete(iid, r1)
                                      ec2 = content.delete(cid, r2)
                                      Return waitfor(ec1, ec2) AndAlso
                                             goto_next()
                                  End If
                                  Return False
                              End Function,
                              Function() As Boolean
                                  If ec1.end_result() AndAlso (+r1) Then
                                      assert(it <> m.end())
                                      m.erase(it)
                                  End If
                                  Return ec1.end_result() AndAlso
                                         ec2.end_result() AndAlso
                                         eva(result, (+r1) AndAlso (+r2)) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function empty(ByVal result As ref(Of Boolean)) As event_comb _
                         Implements ikeyvalue2(Of store_t.iterator).empty
        Return sync_async(Function() As Boolean
                              Return m.empty()
                          End Function,
                          result,
                          +result)
    End Function

    Public Function full(ByVal result As ref(Of Boolean)) As event_comb _
                        Implements ikeyvalue2(Of store_t.iterator).full
        Return sync_async(Function() As Boolean
                              Return m.size() >= max_key_count
                          End Function,
                          result,
                          +result)
    End Function

    Public Function heartbeat() As event_comb Implements ikeyvalue2(Of store_t.iterator).heartbeat
        Return open()
    End Function

    Public Function keycount(ByVal result As ref(Of Int64)) As event_comb _
                            Implements ikeyvalue2(Of store_t.iterator).keycount
        Return sync_async(Function() As Int64
                              Return m.size()
                          End Function,
                          result,
                          +result)
    End Function

    Public Function list(ByVal result As ref(Of vector(Of Byte()))) As event_comb _
                        Implements ikeyvalue2(Of store_t.iterator).list
        Return sync_async(Function() As vector(Of Byte())
                              Dim r As New vector(Of Byte())()
                              Dim it As store_t.iterator = m.begin()
                              While it <> m.end()
                                  r.push_back(copy(+((+it).first)))
                                  it += 1
                              End While
                              Return r
                          End Function,
                          result,
                          +result)
    End Function

    Public Function read_existing(ByVal it As store_t.iterator,
                                  ByVal value As ref(Of Byte())) As event_comb _
                                 Implements ikeyvalue2(Of store_t.iterator).read_existing
        Dim ec As event_comb = Nothing
        Dim local_v As ref(Of Byte()) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim cid As Int64 = 0
                    If find_cluster_id(it, Nothing, cid) Then
                        local_v = New ref(Of Byte())()
                        ec = content.read(cid, local_v)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(value, +local_v) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function retire() As event_comb Implements ikeyvalue2(Of store_t.iterator).retire
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  m.clear()
                                  ec = index.retire()
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      ec = content.retire()
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function seek(ByVal key() As Byte,
                         ByVal it As ref(Of store_t.iterator),
                         ByVal result As ref(Of Boolean)) As event_comb _
                        Implements ikeyvalue2(Of store_t.iterator).seek
        Return New event_comb(Function() As Boolean
                                  Dim t As store_t.iterator = Nothing
                                  Return eva(result, find_cluster_id(key, t, Nothing, Nothing)) AndAlso
                                         eva(it, t) AndAlso
                                         goto_end()
                              End Function)
    End Function

    Public Function sizeof_existing(ByVal it As store_t.iterator,
                                    ByVal result As ref(Of Int64)) As event_comb _
                                   Implements ikeyvalue2(Of store_t.iterator).sizeof_existing
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of Int64) = Nothing
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim cid As Int64 = 0
                    If find_cluster_id(it, Nothing, cid) Then
                        local_r = New ref(Of Int64)()
                        ec = content.sizeof(cid, local_r)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    Else
                        Return False
                    End If
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           eva(result, +local_r) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Friend Sub close()
        index.close()
        content.close()
    End Sub

    Public Function [stop]() As event_comb Implements ikeyvalue2(Of store_t.iterator).stop
        Return sync_async(AddressOf close)
    End Function

    Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb _
                             Implements ikeyvalue2(Of store_t.iterator).valuesize
        Dim ec As event_comb = Nothing
        Dim p As New ref(Of UInt64)()
        Return New storage_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    ec = content.valuesize(p)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           +p <= max_int64 AndAlso
                           eva(result, CLng(+p)) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Function write_new(ByVal key() As Byte,
                              ByVal value() As Byte,
                              ByVal result As ref(Of Boolean)) As event_comb _
                             Implements ikeyvalue2(Of store_t.iterator).write_new
        Dim ec1 As event_comb = Nothing
        Dim ec2 As event_comb = Nothing
        Dim iid As ref(Of Int64) = Nothing
        Dim cid As ref(Of Int64) = Nothing
        Dim r1 As ref(Of Boolean) = Nothing
        Dim r2 As ref(Of Boolean) = Nothing
        Return New event_comb(Function() As Boolean
                                  If isemptyarray(key) Then
                                      Return False
                                  ElseIf m.size() >= max_key_count Then
                                      Return eva(result, False) AndAlso
                                             goto_end()
                                  Else
                                      iid = New ref(Of Int64)()
                                      cid = New ref(Of Int64)()
                                      ec1 = index.alloc(array_size(key) + sizeof_int64, iid)
                                      ec2 = content.alloc(array_size(value), cid)
                                      Return waitfor(ec1, ec2) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  Dim kb() As Byte = Nothing
                                  If ec1.end_result() AndAlso
                                     ec2.end_result() AndAlso
                                     generate_index(key, +cid, kb) Then
                                      r1 = New ref(Of Boolean)()
                                      r2 = New ref(Of Boolean)()
                                      ec1 = index.append(+iid, kb, r1)
                                      ec2 = content.append(+cid, value, r2)
                                      Return waitfor(ec1, ec2) AndAlso
                                             goto_next()
                                  Else
                                      Dim d1 As event_comb = If(ec1.end_result(), index.delete(+iid, Nothing), Nothing)
                                      Dim d2 As event_comb = If(ec2.end_result(), content.delete(+cid, Nothing), Nothing)
                                      If d1 Is Nothing AndAlso d2 Is Nothing Then
                                          Return False
                                      End If
                                      Return If(d1 Is Nothing,
                                                waitfor(d2),
                                                If(d2 Is Nothing, waitfor(d1), waitfor(d1, d2))) AndAlso
                                             goto_last()
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec1.end_result() AndAlso
                                     ec2.end_result() AndAlso
                                     (+r1) AndAlso
                                     (+r2) Then
                                      inject_index(key, +iid, +cid)
                                      Return eva(result, True) AndAlso
                                             goto_end()
                                  Else
                                      ec1 = index.delete(+iid, Nothing)
                                      ec2 = content.delete(+cid, Nothing)
                                      Return waitfor(ec1, ec2) AndAlso
                                             goto_next()
                                  End If
                              End Function,
                              Function() As Boolean
                                  Return False
                              End Function)
    End Function
End Class
