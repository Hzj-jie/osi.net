
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.device
Imports osi.service.storage

Public NotInheritable Class hash_distributor_test
    Inherits istrkeyvt_case

    Private Const strkeyvt_count As Int32 = 16
    Private ReadOnly istrkeyvt_name_base As String

    Public Sub New()
        MyBase.New()
        istrkeyvt_name_base = guid_str()
    End Sub

    Private Function istrkeyvt_name(ByVal i As Int32) As String
        Return strcat(istrkeyvt_name_base, i)
    End Function

    Protected Overrides Function create_istrkeyvt(ByVal p As ref(Of istrkeyvt)) As event_comb
        Dim ecs() As event_comb = Nothing
        Dim fs() As ref(Of istrkeyvt) = Nothing
        Return New event_comb(Function() As Boolean
                                  ReDim ecs(strkeyvt_count - 1)
                                  ReDim fs(strkeyvt_count - 1)
                                  For i As Int32 = 0 To strkeyvt_count - 1
                                      fs(i) = New ref(Of istrkeyvt)()
                                      ecs(i) = fces.memory_fces(fs(i))
                                  Next
                                  Return waitfor(ecs) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If assertion.is_true(ecs.end_result()) Then
                                      Dim names() As String = Nothing
                                      ReDim names(strkeyvt_count - 1)
                                      For i As Int32 = 0 To strkeyvt_count - 1
                                          names(i) = istrkeyvt_name(i)
                                          assertion.is_true(manager.register(names(i), +(fs(i))))
                                      Next
                                      Return eva(p, New hash_distributor(names)) AndAlso
                                             goto_end()
                                  Else
                                      Return False
                                  End If
                              End Function)
    End Function

    Protected Overrides Function clean_up() As event_comb
        Return sync_async(Sub()
                              For i As Int32 = 0 To strkeyvt_count - 1
                                  assertion.is_true(manager.erase(istrkeyvt_name(i), [default](Of istrkeyvt).null))
                              Next
                          End Sub)
    End Function
End Class

<test>
Public NotInheritable Class hash_distributor_capacity_test
    <test>
    Private Shared Sub capacity_saturates_at_max_int64_and_sums_bounded_shards()
        Dim unbounded As New hash_distributor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(memory.ctor(), "u1"),
                                  pair.emplace_of(memory.ctor(), "u2"))))
        Dim cap As New ref(Of Int64)()
        assertion.is_true(async_sync(unbounded.capacity(cap)))
        assertion.equal(+cap, max_int64)
        assertion.is_true(async_sync(unbounded.stop()))

        Dim bounded As New hash_distributor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(memory.ctor(100), "b1"),
                                  pair.emplace_of(memory.ctor(250), "b2"))))
        cap.clear()
        assertion.is_true(async_sync(bounded.capacity(cap)))
        assertion.equal(+cap, 350L)
        assertion.is_true(async_sync(bounded.stop()))
    End Sub

    <test>
    Private Shared Sub resolve_over_existing_non_hash_istrkeyvt()
        Dim name As String = guid_str()
        assertion.is_true(manager.register(name, memory.ctor()))
        Try
            Dim resolved As istrkeyvt = memory.ctor()
            assertion.is_true(constructor.resolve(New var(strcat("--type=hash-distributor ", name)), resolved))
            assertion.is_not_null(resolved)
            assertion.is_true(TypeOf resolved Is hash_distributor)
            assertion.is_true(async_sync(resolved.stop()))
        Finally
            assertion.is_true(manager.erase(name, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub single_backend_supports_crud_and_metadata()
        Dim d As New hash_distributor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(memory.ctor(100), "s0"))))
        Try
            Dim cap As New ref(Of Int64)()
            assertion.is_true(async_sync(d.capacity(cap)))
            assertion.equal(+cap, 100L)

            Dim flag As New ref(Of Boolean)()
            assertion.is_true(async_sync(d.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.full(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(d.heartbeat()))

            Dim n As New ref(Of Int64)()
            assertion.is_true(async_sync(d.keycount(n)))
            assertion.equal(+n, 0L)
            assertion.is_true(async_sync(d.valuesize(n)))
            assertion.equal(+n, 0L)

            assertion.is_true(async_sync(d.modify("k1", {1, 2, 3}, 100L, flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.empty(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(d.seek("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.keycount(n)))
            assertion.equal(+n, 1L)
            assertion.is_true(async_sync(d.valuesize(n)))
            assertion.more(+n, 0L)
            assertion.is_true(async_sync(d.sizeof("k1", n)))
            assertion.equal(+n, 3L)

            Dim keys As New ref(Of vector(Of String))()
            assertion.is_true(async_sync(d.list(keys)))
            assertion.equal((+keys).size(), uint32_1)
            assertion.equal((+keys)(0), "k1")

            Dim val As New ref(Of Byte())()
            Dim ts As New ref(Of Int64)()
            assertion.is_true(async_sync(d.read("k1", val, ts)))
            assertion.array_equal(+val, New Byte() {1, 2, 3})
            assertion.equal(+ts, 100L)

            assertion.is_true(async_sync(d.delete("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.seek("k1", flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(d.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(d.retire()))
        Finally
            assertion.is_true(async_sync(d.stop()))
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
