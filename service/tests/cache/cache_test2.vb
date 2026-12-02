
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
