
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.commander
Imports osi.service.device
Imports osi.service.http
Imports osi.service.storage
Imports osi.service.transmitter
Imports http = osi.service.http
Imports questioner = osi.service.commander.questioner

' TODO: This test is flaky.
Public Class remote_istrkeyvt_test
    Inherits istrkeyvt_case

    Private Shared ReadOnly ls As link_status
    Private http_port As UInt16
    Private s As server
    Private istrkeyvt_name As String
    Private dispatcher As istrkeyvt_dispatcher

    Shared Sub New()
        ls = New link_status(timeout_ms:=npos,
                             rate_sec:=0,
                             max_content_length:=0)
    End Sub

    Public Sub New()
        Me.New(New default_istrkeyvt_case())
    End Sub

    Protected Sub New(ByVal i As iistrkeyvt_case)
        MyBase.New(i)
    End Sub

    Public Overrides Function reserved_processors() As Int16
        Return max(MyBase.reserved_processors(), CShort(2))
    End Function

    Private Function register_local_istrkeyvt() As Boolean
        Dim l As istrkeyvt = memory.ctor()
        Return assertion.is_not_null(l) AndAlso
               assertion.is_true(manager.register(istrkeyvt_name, l))
    End Function

    Protected Overrides Function create_istrkeyvt() As istrkeyvt
        s = New server()
        http_port = rnd_port()
        dispatcher = New istrkeyvt_dispatcher(New dispatcher())
        istrkeyvt_name = guid_str()
        If Not assertion.is_true(s.add_port(http_port)) OrElse
           Not assertion.is_true(s.start()) Then
            'the server cannot start, so cannot go on with the following test
            assertion.is_true(dispatcher.ignore())
            dispatcher = Nothing
            s = Nothing
            http_port = 0
            istrkeyvt_name = Nothing
            Return Nothing
        End If
        If Not assertion.is_true(http.responder.respond(s, ++dispatcher, ls)) OrElse
           Not register_local_istrkeyvt() Then
            'the local istrkeyvt cannot work, so cannot go on with the following test
            assertion.is_true(dispatcher.ignore())
            s.stop(CUInt(seconds_to_milliseconds(30)))
            dispatcher = Nothing
            s = Nothing
            http_port = 0
            istrkeyvt_name = Nothing
            Return Nothing
        End If
        Return istrkeyvt_questioner.ctor(istrkeyvt_name,
                                         New questioner(client_post_dev.herald_device_pool(IPAddress.Loopback,
                                                                                           http_port,
                                                                                           ls,
                                                                                           ls)))
    End Function

    Protected Overrides Function clean_up() As event_comb
        Dim ec As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  assertion.is_true(dispatcher.ignore())
                                  s.stop(CUInt(seconds_to_milliseconds(30)))
                                  assertion.is_true(manager.erase(istrkeyvt_name, [default](Of istrkeyvt).null))
                                  dispatcher = Nothing
                                  s = Nothing
                                  http_port = 0
                                  istrkeyvt_name = Nothing
                                  ec = MyBase.clean_up()
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ec.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function
End Class

Public Class remote_istrkeyvt_perf_test
    Inherits remote_istrkeyvt_test

    Public Sub New()
        MyBase.New(New default_istrkeyvt_perf_case())
    End Sub
End Class

<test>
Public NotInheritable Class istrkeyvt_questioner_list_test
    <type_attribute()>
    Private NotInheritable Class static_response_herald
        Implements herald

        Shared Sub New()
            type_attribute.of(Of static_response_herald)().set(
                trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Public response As command

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            Return event_comb.succeeded()
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  eva(pending, True)
                              End Sub)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            Return sync_async(Sub()
                                  eva(o, response)
                              End Sub)
        End Function
    End Class

    <type_attribute()>
    Private NotInheritable Class wire_dispatch_herald
        Implements herald

        Shared Sub New()
            type_attribute.of(Of wire_dispatch_herald)().set(
                trait.[New]().with_transmit_mode(trait.mode_t.duplex))
        End Sub

        Private ReadOnly d As dispatcher
        Public raw_response As command
        Private wire_response As command

        Public Sub New(ByVal d As dispatcher)
            assert(Not d Is Nothing)
            Me.d = d
        End Sub

        Public Function send(ByVal i As command) As event_comb Implements T_injector(Of command).send
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      raw_response = New command()
                                      ec = d.execute(i, raw_response)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      If Not ec.end_result() Then
                                          Return False
                                      End If
                                      Dim decoded As command = Nothing
                                      If Not bytes_serializer.from_bytes(bytes_serializer.to_bytes(raw_response),
                                                                         decoded) Then
                                          Return False
                                      End If
                                      wire_response = decoded
                                      Return goto_end()
                                  End Function)
        End Function

        Public Function sense(ByVal pending As ref(Of Boolean),
                              ByVal timeout_ms As Int64) As event_comb Implements sensor.sense
            Return sync_async(Sub()
                                  eva(pending, True)
                              End Sub)
        End Function

        Public Function receive(ByVal o As ref(Of command)) As event_comb Implements T_pump(Of command).receive
            Return sync_async(Sub()
                                  eva(o, wire_response)
                              End Sub)
        End Function
    End Class

    <test>
    Private Shared Sub list_handles_absent_valid_and_corrupted_keys()
        Dim h As New static_response_herald()
        Dim q As istrkeyvt = istrkeyvt_questioner.ctor("test-target", New questioner(h))
        Dim keys As New ref(Of vector(Of String))()

        h.response = command.[New](osi.service.commander.constants.response.success)
        assertion.is_true(async_sync(q.list(keys)))
        assertion.is_not_null(+keys)
        assertion.is_true((+keys).empty())

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.keys,
            vector.emplace_of("a", "b"))
        keys.clear()
        assertion.is_true(async_sync(q.list(keys)))
        assertion.is_not_null(+keys)
        assertion.equal((+keys).size(), CUInt(2))
        assertion.equal((+keys)(0), "a")
        assertion.equal((+keys)(1), "b")

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.keys,
            New Byte() {&HFF, &HFF, &HFF})
        keys.clear()
        assertion.is_false(async_sync(q.list(keys)))
    End Sub

    <test>
    Private Shared Sub list_handles_empty_and_null_wire_keys()
        Dim h As New static_response_herald()
        Dim q As istrkeyvt = istrkeyvt_questioner.ctor("test-target", New questioner(h))
        Dim keys As New ref(Of vector(Of String))()

        Dim empty_vec_cmd As command = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.keys,
            New vector(Of String)())
        assertion.is_true(bytes_serializer.from_bytes(bytes_serializer.to_bytes(empty_vec_cmd), h.response))
        assertion.is_true(h.response.has_parameter(osi.service.storage.constants.remote.parameter.keys))
        assertion.is_true(async_sync(q.list(keys)))
        assertion.is_not_null(+keys)
        assertion.is_true((+keys).empty())

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.keys,
            DirectCast(Nothing, Byte()))
        keys.clear()
        assertion.is_true(async_sync(q.list(keys)))
        assertion.is_not_null(+keys)
        assertion.is_true((+keys).empty())

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.keys,
            New Byte(-1) {})
        keys.clear()
        assertion.is_true(async_sync(q.list(keys)))
        assertion.is_not_null(+keys)
        assertion.is_true((+keys).empty())
    End Sub

    <test>
    Private Shared Sub list_empty_store_round_trips_through_dispatcher_and_wire()
        Dim name As String = guid_str()
        Dim d As New dispatcher()
        Dim disp As New istrkeyvt_dispatcher(d)
        assertion.is_true(manager.register(name, memory.ctor()))
        Try
            Dim h As New wire_dispatch_herald(d)
            Dim q As istrkeyvt = istrkeyvt_questioner.ctor(name, New questioner(h))
            Dim keys As New ref(Of vector(Of String))()
            assertion.is_true(async_sync(q.list(keys)))
            assertion.is_not_null(h.raw_response)
            assertion.is_false(h.raw_response.has_parameter(osi.service.storage.constants.remote.parameter.keys))
            assertion.is_not_null(+keys)
            assertion.is_true((+keys).empty())
        Finally
            assertion.is_true(disp.ignore())
            assertion.is_true(manager.erase(name, [default](Of istrkeyvt).null))
        End Try
    End Sub

    Private NotInheritable Class list_only_istrkeyvt_case
        Implements iistrkeyvt_case

        Public Function create(ByVal i As istrkeyvt) As event_comb Implements iistrkeyvt_case.create
            Dim keys As New ref(Of vector(Of String))()
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      ec = i.list(keys)
                                      Return waitfor(ec) AndAlso goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return assertion.is_true(ec.end_result()) AndAlso
                                             assertion.is_not_null(+keys) AndAlso
                                             assertion.is_true((+keys).empty()) AndAlso
                                             goto_end()
                                  End Function)
        End Function

        Public Function reserved_processors() As Int16 Implements iistrkeyvt_case.reserved_processors
            Return 1
        End Function
    End Class

    Private NotInheritable Class reentrant_remote_istrkeyvt_test
        Inherits remote_istrkeyvt_test

        Public Sub New()
            MyBase.New(New list_only_istrkeyvt_case())
        End Sub
    End Class

    <test>
    Private Shared Sub remote_istrkeyvt_test_is_reentrant_across_runs()
        Dim t As New reentrant_remote_istrkeyvt_test()
        assertion.is_true(async_sync(t.create()))
        assertion.is_true(async_sync(t.create()))
    End Sub

    <test>
    Private Shared Sub read_preserves_caller_refs_on_missing_or_corrupt_timestamp()
        Dim h As New static_response_herald()
        Dim q As istrkeyvt = istrkeyvt_questioner.ctor("test-target", New questioner(h))
        Dim sentinel_buf() As Byte = {9, 8, 7}
        Dim result As New ref(Of Byte())(sentinel_buf)
        Dim ts As New ref(Of Int64)(12345L)

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.buff,
            New Byte() {1, 2, 3})
        assertion.is_false(async_sync(q.read("k", result, ts)))
        assertion.reference_equal(+result, sentinel_buf)
        assertion.equal(+ts, 12345L)

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.buff,
            New Byte() {1, 2, 3}).attach(
            osi.service.storage.constants.remote.parameter.timestamp,
            New Byte() {1, 2})
        assertion.is_false(async_sync(q.read("k", result, ts)))
        assertion.reference_equal(+result, sentinel_buf)
        assertion.equal(+ts, 12345L)

        h.response = command.[New](osi.service.commander.constants.response.success).attach(
            osi.service.storage.constants.remote.parameter.buff,
            New Byte() {4, 5}).attach(
            osi.service.storage.constants.remote.parameter.timestamp,
            999L)
        assertion.is_true(async_sync(q.read("k", Nothing, Nothing)))
        assertion.is_true(async_sync(q.read("k", result, ts)))
        assertion.array_equal(+result, New Byte() {4, 5})
        assertion.equal(+ts, 999L)
    End Sub

    Private Sub New()
    End Sub
End Class
