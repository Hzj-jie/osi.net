
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.device
Imports osi.service.storage

Public NotInheritable Class balance_distributor_test
    Inherits istrkeyvt_case

    Private Const strkeyvt_count As Int32 = 4
    Private ReadOnly istrkeyvt_name_base As String

    Public Sub New()
        MyBase.New(New istrkeyvt_case(Of _2, _2, _8, _1024, _1024, _false)())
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
                                      Return eva(p, New balance_distributor(names, 50)) AndAlso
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
Public NotInheritable Class balance_distributor_behavior_test
    <test>
    Private Shared Sub missing_key_read_sizeof_and_unlimited_capacity()
        Dim n0 As String = guid_str()
        Dim n1 As String = guid_str()
        Dim s0 As istrkeyvt = adapt(New memory())
        Dim s1 As istrkeyvt = adapt(New memory())
        assertion.is_true(manager.register(n0, s0))
        assertion.is_true(manager.register(n1, s1))
        Dim bd As New balance_distributor(New String() {n0, n1}, 20)
        Try
            Dim read_val As New ref(Of Byte())(New Byte() {1, 2})
            Dim read_ts As New ref(Of Int64)(12345)
            assertion.is_true(async_sync(bd.read("missing", read_val, read_ts)))
            assertion.is_null(+read_val)
            assertion.equal(+read_ts, CLng(npos))

            Dim sz As New ref(Of Int64)(999)
            assertion.is_true(async_sync(bd.sizeof("missing", sz)))
            assertion.equal(+sz, CLng(npos))

            ' Write immediately after construction before background update_capacity completes.
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(bd.unique_write("k1", New Byte() {10, 20}, 777, ok)))
            assertion.is_true(+ok)

            assertion.is_true(async_sync(bd.read("k1", read_val, read_ts)))
            assertion.array_equal(+read_val, New Byte() {10, 20})
            assertion.equal(+read_ts, 777L)
            assertion.is_true(async_sync(bd.sizeof("k1", sz)))
            assertion.equal(+sz, 2L)

            ' Allow update_capacity to observe npos (unlimited) capacity and ensure writes still succeed.
            sleep(80)
            assertion.is_true(async_sync(bd.unique_write("k2", New Byte() {30}, 888, ok)))
            assertion.is_true(+ok)
        Finally
            assertion.is_true(async_sync(bd.stop()))
            assertion.is_true(manager.erase(n0, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub prefers_higher_capacity_shard()
        Dim n0 As String = guid_str()
        Dim n1 As String = guid_str()
        Dim s0 As istrkeyvt = adapt(New memory(10))
        Dim s1 As istrkeyvt = adapt(New memory(1000))
        assertion.is_true(manager.register(n0, s0))
        assertion.is_true(manager.register(n1, s1))
        Dim bd As New balance_distributor(New String() {n0, n1}, 20)
        Try
            sleep(80)
            Dim ok As New ref(Of Boolean)()
            assertion.is_true(async_sync(bd.unique_write("hi", New Byte() {1, 2, 3}, 100, ok)))
            assertion.is_true(+ok)

            Dim exists0 As New ref(Of Boolean)()
            Dim exists1 As New ref(Of Boolean)()
            assertion.is_true(async_sync(s0.seek("hi", exists0)))
            assertion.is_true(async_sync(s1.seek("hi", exists1)))
            assertion.is_false(+exists0)
            assertion.is_true(+exists1)
        Finally
            assertion.is_true(async_sync(bd.stop()))
            assertion.is_true(manager.erase(n0, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub failing_backend_seek_propagates_failure_across_ops()
        Dim n0 As String = guid_str()
        Dim n1 As String = guid_str()
        Dim s0 As istrkeyvt = adapt(New memory())
        Dim s1_inner As istrkeyvt = adapt(New memory())
        Dim seed_ok As New ref(Of Boolean)()
        assertion.is_true(async_sync(s1_inner.modify("k_existing", New Byte() {7, 8}, 100, seed_ok)))
        assertion.is_true(+seed_ok)
        Dim s1 As istrkeyvt = New disable_istrkeyvt(False, False, False, False, False, False, False, False,
                                                    False, False, False, True, False, False, False, False,
                                                    s1_inner)
        assertion.is_true(manager.register(n0, s0))
        assertion.is_true(manager.register(n1, s1))
        Dim bd As New balance_distributor(New String() {n0, n1}, 20)
        Try
            For Each k As String In {"k_existing", "k_missing"}
                Dim val As New ref(Of Byte())()
                Dim ts As New ref(Of Int64)()
                assertion.is_false(async_sync(bd.read(k, val, ts)), k)

                Dim exists As New ref(Of Boolean)()
                assertion.is_false(async_sync(bd.seek(k, exists)), k)

                Dim sz As New ref(Of Int64)()
                assertion.is_false(async_sync(bd.sizeof(k, sz)), k)

                Dim ok As New ref(Of Boolean)()
                assertion.is_false(async_sync(bd.modify(k, New Byte() {1, 2}, 200, ok)), k)
                assertion.is_false(async_sync(bd.append(k, New Byte() {3, 4}, 201, ok)), k)
                assertion.is_false(async_sync(bd.unique_write(k, New Byte() {5, 6}, 202, ok)), k)
            Next

            Dim dup As New ref(Of Boolean)()
            assertion.is_true(async_sync(s0.seek("k_existing", dup)))
            assertion.is_false(+dup)
            assertion.is_true(async_sync(s0.seek("k_missing", dup)))
            assertion.is_false(+dup)
        Finally
            assertion.is_true(async_sync(bd.stop()))
            assertion.is_true(manager.erase(n0, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub single_backend_supports_crud_and_metadata()
        Dim bd As New balance_distributor(
            New istrkeyvt_container(vector.emplace_of(pair.emplace_of(memory.ctor(100), "s0"))),
            20)
        Try
            Dim cap As New ref(Of Int64)()
            assertion.is_true(async_sync(bd.capacity(cap)))
            assertion.equal(+cap, 100L)

            Dim flag As New ref(Of Boolean)()
            assertion.is_true(async_sync(bd.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.full(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(bd.heartbeat()))

            Dim n As New ref(Of Int64)()
            assertion.is_true(async_sync(bd.keycount(n)))
            assertion.equal(+n, 0L)
            assertion.is_true(async_sync(bd.valuesize(n)))
            assertion.equal(+n, 0L)

            assertion.is_true(async_sync(bd.modify("k1", {1, 2, 3}, 100L, flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.empty(flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(bd.seek("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.keycount(n)))
            assertion.equal(+n, 1L)
            assertion.is_true(async_sync(bd.valuesize(n)))
            assertion.more(+n, 0L)
            assertion.is_true(async_sync(bd.sizeof("k1", n)))
            assertion.equal(+n, 3L)

            Dim keys As New ref(Of vector(Of String))()
            assertion.is_true(async_sync(bd.list(keys)))
            assertion.equal((+keys).size(), uint32_1)
            assertion.equal((+keys)(0), "k1")

            Dim val As New ref(Of Byte())()
            Dim ts As New ref(Of Int64)()
            assertion.is_true(async_sync(bd.read("k1", val, ts)))
            assertion.array_equal(+val, New Byte() {1, 2, 3})
            assertion.equal(+ts, 100L)

            assertion.is_true(async_sync(bd.delete("k1", flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.seek("k1", flag)))
            assertion.is_false(+flag)
            assertion.is_true(async_sync(bd.empty(flag)))
            assertion.is_true(+flag)
            assertion.is_true(async_sync(bd.retire()))
        Finally
            assertion.is_true(async_sync(bd.stop()))
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
