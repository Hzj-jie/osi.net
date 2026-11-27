
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.service.cache
Imports osi.root.connector
Imports osi.root.procedure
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

    <test>
    Private Shared Sub size_propagates_shard_failure()
        Dim c As New hash_cache2(Of Int32, Int32)(Function() New failing_size_cache())
        Dim s As New ref(Of Int64)()
        assertion.is_false(async_sync(c.size(s)))
    End Sub
End Class
