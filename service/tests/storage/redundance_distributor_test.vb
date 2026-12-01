
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.device
Imports osi.service.storage

Public Class redundance_distributor_case3_test
    Inherits redundance_distributor_test

    Public Sub New()
        MyBase.New(New fast_istrkeyvt_case3())
    End Sub
End Class

Public Class redundance_distributor_test
    Inherits istrkeyvt_case

    Private ReadOnly istrkeyvt1_name As String
    Private ReadOnly istrkeyvt2_name As String

    ' TODO: Reduce memory usage of redundance_distributor_test.
    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
        istrkeyvt1_name = guid_str()
        istrkeyvt2_name = guid_str()
    End Sub

    Public Sub New()
        Me.New(New fast_istrkeyvt_case2())
    End Sub

    Private Function register_istrkeyvt(ByVal n As String, ByVal broken As Boolean) As Boolean
        Dim i As istrkeyvt = memory.ctor()
        Return assertion.is_not_null(i) AndAlso
               assertion.is_true(manager.register(n, If(broken, New broken_istrkeyvt(i), i)))
    End Function

    Protected Overrides Function clean_up(ByVal i As istrkeyvt) As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  assertion.is_true(manager.erase(istrkeyvt1_name, [default](Of istrkeyvt).null))
                                  assertion.is_true(manager.erase(istrkeyvt2_name, [default](Of istrkeyvt).null))
                                  ec = MyBase.clean_up(i)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        If register_istrkeyvt(istrkeyvt1_name, False) AndAlso
           register_istrkeyvt(istrkeyvt2_name, True) Then
            Return redundance_distributor.ctor(istrkeyvt1_name, istrkeyvt2_name)
        Else
            Return Nothing
        End If
    End Function
End Class

<test>
Public NotInheritable Class redundance_distributor_list_test
    Private NotInheritable Class failing_list_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt

        Public Sub New(ByVal impl As istrkeyvt)
            Me.impl = impl
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return New event_comb(Function() As Boolean
                                      Return False
                                  End Function)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return impl.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return impl.sizeof(key, result)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    Private NotInheritable Class fixed_sizeof_istrkeyvt
        Implements istrkeyvt

        Private ReadOnly impl As istrkeyvt
        Private ReadOnly size_value As Int64

        Public Sub New(ByVal impl As istrkeyvt, ByVal size_value As Int64)
            Me.impl = impl
            Me.size_value = size_value
        End Sub

        Public Function append(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.append
            Return impl.append(key, value, ts, result)
        End Function

        Public Function capacity(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.capacity
            Return impl.capacity(result)
        End Function

        Public Function delete(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.delete
            Return impl.delete(key, result)
        End Function

        Public Function empty(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.empty
            Return impl.empty(result)
        End Function

        Public Function full(ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.full
            Return impl.full(result)
        End Function

        Public Function heartbeat() As event_comb Implements istrkeyvt.heartbeat
            Return impl.heartbeat()
        End Function

        Public Function keycount(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.keycount
            Return impl.keycount(result)
        End Function

        Public Function list(ByVal result As ref(Of vector(Of String))) As event_comb Implements istrkeyvt.list
            Return impl.list(result)
        End Function

        Public Function modify(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.modify
            Return impl.modify(key, value, ts, result)
        End Function

        Public Function read(ByVal key As String, ByVal result As ref(Of Byte()), ByVal ts As ref(Of Int64)) As event_comb Implements istrkeyvt.read
            Return impl.read(key, result, ts)
        End Function

        Public Function retire() As event_comb Implements istrkeyvt.retire
            Return impl.retire()
        End Function

        Public Function seek(ByVal key As String, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.seek
            Return impl.seek(key, result)
        End Function

        Public Function sizeof(ByVal key As String, ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.sizeof
            Return sync_async(Sub()
                                  result.set(size_value)
                              End Sub)
        End Function

        Public Function [stop]() As event_comb Implements istrkeyvt.stop
            Return impl.stop()
        End Function

        Public Function unique_write(ByVal key As String, ByVal value() As Byte, ByVal ts As Int64, ByVal result As ref(Of Boolean)) As event_comb Implements istrkeyvt.unique_write
            Return impl.unique_write(key, value, ts, result)
        End Function

        Public Function valuesize(ByVal result As ref(Of Int64)) As event_comb Implements istrkeyvt.valuesize
            Return impl.valuesize(result)
        End Function
    End Class

    <test>
    Private Shared Sub list_succeeds_when_node_zero_fails()
        Dim s0 As istrkeyvt = New failing_list_istrkeyvt(memory.ctor())
        Dim s1 As istrkeyvt = memory.ctor()
        Dim s2 As istrkeyvt = memory.ctor()
        Dim ok As New ref(Of Boolean)()
        assertion.is_true(async_sync(s1.modify("k1", {1}, 1, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(s1.modify("k2", {2}, 1, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(s2.modify("k2", {2}, 1, ok)))
        assertion.is_true(+ok)
        assertion.is_true(async_sync(s2.modify("k3", {3}, 1, ok)))
        assertion.is_true(+ok)

        Dim d As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s0, "n0"),
                                  pair.emplace_of(s1, "n1"),
                                  pair.emplace_of(s2, "n2"))))
        Dim keys As New ref(Of vector(Of String))()
        assertion.is_true(async_sync(d.list(keys)))
        assertion.is_not_null(+keys)
        assertion.equal((+keys).size(), CUInt(3))
        Dim s As New unordered_set(Of String)()
        For i As UInt32 = 0 To (+keys).size() - uint32_1
            s.emplace((+keys)(i))
        Next
        assertion.is_true(s.find("k1") <> s.end())
        assertion.is_true(s.find("k2") <> s.end())
        assertion.is_true(s.find("k3") <> s.end())
        assertion.is_true(async_sync(d.stop()))
        sleep(seconds_to_milliseconds(2))
    End Sub

    <test>
    Private Shared Sub create_resolves_via_constructor()
        Dim n1 As String = guid_str()
        Dim n2 As String = guid_str()
        assertion.is_true(manager.register(n1, memory.ctor()))
        assertion.is_true(manager.register(n2, memory.ctor()))
        Try
            For Each args As String In {strcat("--type=redundance-distributor ", n1, " ", n2),
                                        strcat("--type=redundance-distributor --verify-rate=500 ", n1, " ", n2)}
                Dim d As istrkeyvt = Nothing
                assertion.is_true(constructor.resolve(New var(args), d))
                assertion.is_not_null(d)
                Dim ok As New ref(Of Boolean)()
                assertion.is_true(async_sync(d.modify("k", {1, 2, 3}, 10, ok)))
                assertion.is_true(+ok)
                Dim val As New ref(Of Byte())()
                Dim ts As New ref(Of Int64)()
                assertion.is_true(async_sync(d.read("k", val, ts)))
                assertion.array_equal(+val, New Byte() {1, 2, 3})
                assertion.equal(+ts, 10L)
                assertion.is_true(async_sync(d.stop()))
            Next
            sleep(seconds_to_milliseconds(2))
        Finally
            assertion.is_true(manager.erase(n1, [default](Of istrkeyvt).null))
            assertion.is_true(manager.erase(n2, [default](Of istrkeyvt).null))
        End Try
    End Sub

    <test>
    Private Shared Sub sizeof_returns_false_when_all_nodes_return_invalid_size()
        Dim s0 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -2L)
        Dim s1 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -5L)
        Dim d_invalid As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s0, "n0"),
                                  pair.emplace_of(s1, "n1"))))
        Try
            Dim sz As New ref(Of Int64)(99L)
            assertion.is_false(async_sync(d_invalid.sizeof("k", sz)))
            assertion.equal(+sz, 99L)
        Finally
            assertion.is_true(async_sync(d_invalid.stop()))
        End Try

        Dim s2 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -2L)
        Dim s3 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), CLng(npos))
        Dim d_missing As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s2, "n2"),
                                  pair.emplace_of(s3, "n3"))))
        Try
            Dim sz As New ref(Of Int64)(99L)
            assertion.is_true(async_sync(d_missing.sizeof("k", sz)))
            assertion.equal(+sz, CLng(npos))
        Finally
            assertion.is_true(async_sync(d_missing.stop()))
        End Try

        Dim s4 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), -2L)
        Dim s5 As istrkeyvt = New fixed_sizeof_istrkeyvt(memory.ctor(), 5L)
        Dim d_valid As istrkeyvt = redundance_distributor.ctor(
            New istrkeyvt_container(
                vector.emplace_of(pair.emplace_of(s4, "n4"),
                                  pair.emplace_of(s5, "n5"))))
        Try
            Dim sz As New ref(Of Int64)(99L)
            assertion.is_true(async_sync(d_valid.sizeof("k", sz)))
            assertion.equal(+sz, 5L)
        Finally
            assertion.is_true(async_sync(d_valid.stop()))
        End Try
        sleep(seconds_to_milliseconds(2))
    End Sub

    Private Sub New()
    End Sub
End Class
