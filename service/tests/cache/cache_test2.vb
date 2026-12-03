
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.service.cache
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

Public Class cache_test2
    Inherits repeat_case_wrapper

    Private Shared ReadOnly round As Int64

    Shared Sub New()
        round = 1024 * 8 * If(isdebugbuild(), 1, 8)
    End Sub

    Public Sub New(ByVal s1 As islimcache2(Of Int32, Int32))
        MyBase.New(New cache_case2(s1), round)
    End Sub
End Class

<test>
Public NotInheritable Class hash_cache2_size_test
    Private NotInheritable Class failing_size_cache
        Implements icache2(Of Int32, Int32)

        Public Function clear() As event_comb Implements icache2(Of Int32, Int32).clear
            Return event_comb.succeeded()
        End Function

        Public Function empty() As event_comb Implements icache2(Of Int32, Int32).empty
            Return event_comb.succeeded()
        End Function

        Public Function [erase](ByVal key As Int32) As event_comb Implements icache2(Of Int32, Int32).erase
            Return event_comb.succeeded()
        End Function

        Public Function [get](ByVal key As Int32, ByVal value As ref(Of Int32)) As event_comb _
                             Implements icache2(Of Int32, Int32).get
            Return event_comb.failed()
        End Function

        Public Function have(ByVal key As Int32) As event_comb Implements icache2(Of Int32, Int32).have
            Return event_comb.failed()
        End Function

        Public Function [set](ByVal key As Int32, ByVal value As Int32) As event_comb _
                             Implements icache2(Of Int32, Int32).set
            Return event_comb.succeeded()
        End Function

        Public Function size(ByVal value As ref(Of Int64)) As event_comb Implements icache2(Of Int32, Int32).size
            Return event_comb.failed()
        End Function
    End Class

    Private NotInheritable Class fixed_size_cache
        Implements icache2(Of Int32, Int32)

        Private ReadOnly sz As Int64
        Public calls As Int32

        Public Sub New(ByVal sz As Int64)
            Me.sz = sz
        End Sub

        Public Function clear() As event_comb Implements icache2(Of Int32, Int32).clear
            Return event_comb.succeeded()
        End Function

        Public Function empty() As event_comb Implements icache2(Of Int32, Int32).empty
            Return event_comb.succeeded()
        End Function

        Public Function [erase](ByVal key As Int32) As event_comb Implements icache2(Of Int32, Int32).erase
            Return event_comb.succeeded()
        End Function

        Public Function [get](ByVal key As Int32, ByVal value As ref(Of Int32)) As event_comb _
                             Implements icache2(Of Int32, Int32).get
            Return event_comb.failed()
        End Function

        Public Function have(ByVal key As Int32) As event_comb Implements icache2(Of Int32, Int32).have
            Return event_comb.failed()
        End Function

        Public Function [set](ByVal key As Int32, ByVal value As Int32) As event_comb _
                             Implements icache2(Of Int32, Int32).set
            Return event_comb.succeeded()
        End Function

        Public Function size(ByVal value As ref(Of Int64)) As event_comb Implements icache2(Of Int32, Int32).size
            calls += 1
            Return sync_async(Sub()
                                  eva(value, sz)
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub size_propagates_shard_failure()
        Dim c As New hash_cache2(Of Int32, Int32)(Function() New failing_size_cache())
        Dim s As New ref(Of Int64)()
        assertion.is_false(async_sync(c.size(s)))
    End Sub

    <test>
    Private Shared Sub size_rejects_null_and_sums_shards()
        Dim next_sz As Int64 = 0
        Dim expected As Int64 = 0
        Dim shards As New vector(Of fixed_size_cache)()
        Dim c As New hash_cache2(Of Int32, Int32)(Function() As icache2(Of Int32, Int32)
                                                      next_sz += 1
                                                      expected += next_sz
                                                      Dim shard As New fixed_size_cache(next_sz)
                                                      shards.emplace_back(shard)
                                                      Return shard
                                                  End Function)
        assertion.more(expected, 0L)
        assertion.is_false(async_sync(c.size(Nothing)))
        For i As UInt32 = 0 To shards.size() - 1UI
            assertion.equal(shards(i).calls, 0)
        Next

        Dim s As New ref(Of Int64)()
        assertion.is_true(async_sync(c.size(s)))
        assertion.equal(+s, expected)
    End Sub
End Class

<test>
Public NotInheritable Class icache_adapter_test
    <test>
    Private Shared Sub icache_icache2_adapter_contract_and_round_trip()
        Dim c As icache2(Of Int32, String) =
            New icache_icache2_adapter(Of Int32, String)(unordered_map_cache(Of Int32, String)())
        assertion.is_true(async_sync(c.empty()))
        assertion.is_false(async_sync(c.size(Nothing)))
        Dim sz As New ref(Of Int64)(-1)
        assertion.is_true(async_sync(c.size(sz)))
        assertion.equal(+sz, 0L)

        assertion.is_true(async_sync(c.set(1, "one")))
        assertion.is_false(async_sync(c.empty()))
        assertion.is_true(async_sync(c.have(1)))
        assertion.is_false(async_sync(c.have(2)))
        assertion.is_true(async_sync(c.size(sz)))
        assertion.equal(+sz, 1L)

        assertion.is_false(async_sync(c.get(1, Nothing)))
        Dim v As New ref(Of String)()
        assertion.is_true(async_sync(c.get(1, v)))
        assertion.equal(+v, "one")

        v.set("stale")
        assertion.is_false(async_sync(c.get(2, v)))
        assertion.is_true(v.empty())
        assertion.is_null(+v)

        assertion.is_true(async_sync(c.erase(1)))
        assertion.is_false(async_sync(c.erase(1)))
        assertion.is_true(async_sync(c.empty()))

        assertion.is_true(async_sync(c.set(3, "three")))
        assertion.is_true(async_sync(c.clear()))
        assertion.is_true(async_sync(c.empty()))
        assertion.is_true(async_sync(c.size(sz)))
        assertion.equal(+sz, 0L)

        Dim ci As icache2(Of Int32, Int32) =
            New icache_icache2_adapter(Of Int32, Int32)(unordered_map_cache(Of Int32, Int32)())
        assertion.is_true(async_sync(ci.set(1, 42)))
        assertion.is_false(async_sync(ci.get(1, Nothing)))
        Dim vi As New ref(Of Int32)(99)
        assertion.is_false(async_sync(ci.get(2, vi)))
        assertion.equal(+vi, 0)
        assertion.is_true(async_sync(ci.get(1, vi)))
        assertion.equal(+vi, 42)
    End Sub

    <test>
    Private Shared Sub icache2_icache_adapter_round_trip()
        Dim c As icache(Of Int32, String) =
            New icache2_icache_adapter(Of Int32, String)(unordered_map_cache2(Of Int32, String)())
        assertion.is_true(c.empty())
        assertion.equal(c.size(), 0L)
        assertion.is_null(c.get(1))

        c.set(1, "one")
        assertion.is_false(c.empty())
        assertion.equal(c.size(), 1L)
        assertion.is_true(c.have(1))
        assertion.is_false(c.have(2))
        assertion.equal(c.get(1), "one")

        Dim v As String = Nothing
        assertion.is_true(c.get(1, v))
        assertion.equal(v, "one")
        assertion.is_false(c.get(2, v))

        assertion.is_true(c.erase(1))
        assertion.is_false(c.erase(1))
        assertion.is_true(c.empty())

        c.set(2, "two")
        c.clear()
        assertion.is_true(c.empty())
        assertion.equal(c.size(), 0L)
    End Sub

    Private Sub New()
    End Sub
End Class
