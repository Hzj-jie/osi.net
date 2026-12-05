
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument
Imports osi.service.selector
Imports osi.service.device
Imports osi.service.udp

<test>
Public NotInheritable Class udp_connector_sources_test
    <test>
    Private Shared Sub sources_populates_wildcard_endpoints_when_host_unset()
        Dim c As New connector(powerpoint.creator.[New]().
                               with_local_port(rnd_port()).
                               with_remote_port(12345).create())
        Dim r As New vector(Of IPEndPoint)()
        r.emplace_back(New IPEndPoint(IPAddress.Loopback, 1))
        assertion.is_true(async_sync(c.sources(r)))
        assertion.equal(r.size(), 2UI)
        assertion.is_true(r(0).Equals(New IPEndPoint(IPAddress.Any, 12345)))
        assertion.is_true(r(1).Equals(New IPEndPoint(IPAddress.IPv6Any, 12345)))
    End Sub

    <test>
    Private Shared Sub with_remote_endpoint_sets_address_family()
        Dim v6_loopback As powerpoint = powerpoint.creator.[New]().
                                            with_remote_endpoint(New IPEndPoint(IPAddress.IPv6Loopback, 12345)).
                                            create()
        assertion.is_false(v6_loopback.ipv4)
        assertion.equal(v6_loopback.address_family, Net.Sockets.AddressFamily.InterNetworkV6)

        Dim v6_any As powerpoint = powerpoint.creator.[New]().
                                       with_local_port(rnd_port()).
                                       with_remote_endpoint(New IPEndPoint(IPAddress.IPv6Any, 12345)).
                                       create()
        assertion.is_false(v6_any.ipv4)
        assertion.equal(v6_any.address_family, Net.Sockets.AddressFamily.InterNetworkV6)

        Dim v4_after_v6 As powerpoint = powerpoint.creator.[New]().
                                            with_ipv6().
                                            with_remote_endpoint(New IPEndPoint(IPAddress.Loopback, 12345)).
                                            create()
        assertion.is_true(v4_after_v6.ipv4)
        assertion.equal(v4_after_v6.address_family, Net.Sockets.AddressFamily.InterNetwork)

        Dim reset_null As powerpoint = powerpoint.creator.[New]().
                                           with_local_port(rnd_port()).
                                           with_ipv6().
                                           with_remote_endpoint(Nothing).
                                           create()
        assertion.is_true(reset_null.ipv4)
        assertion.equal(reset_null.address_family, Net.Sockets.AddressFamily.InterNetwork)
    End Sub

    <test>
    Private Shared Sub connection_device_identity_matches_udp_client()
        Using u As New Net.Sockets.UdpClient(New IPEndPoint(IPAddress.Loopback, 0))
            Dim dev As idevice(Of Net.Sockets.UdpClient) = connection.[New](u)
            Try
                assertion.more(strlen(u.identity()), 1UI)
                assertion.equal(dev.identity(), u.identity())
            Finally
                dev.close()
            End Try
        End Using
    End Sub

    <test>
    Private Shared Sub connect_with_empty_host_succeeds_and_attaches_powerpoint()
        Dim pp As powerpoint = powerpoint.creator.[New]().
            with_local_port(rnd_port()).create()
        Dim c As New connector(pp)
        Dim r As New ref(Of delegator)()
        assertion.is_true(async_sync(c.connect(r)))
        If assertion.is_false(r.empty()) Then
            Dim d As delegator = +r
            Try
                assertion.reference_equal(d.p, pp)
                assertion.is_false(d.active())
                assertion.is_false(d.fixed_sources())
                assertion.is_true(d.alive())
            Finally
                d.dispose()
            End Try
        End If
    End Sub

    <test>
    Private Shared Sub connect_rejects_address_family_mismatch_without_throwing()
        Dim c_v6_to_v4 As New connector(powerpoint.creator.[New]().
                                            with_host_or_ip("127.0.0.1").
                                            with_remote_port(12345).
                                            with_ipv6().create())
        Dim r1 As New ref(Of delegator)()
        assertion.is_false(async_sync(c_v6_to_v4.connect(r1)))
        assertion.is_true(r1.empty())

        Dim c_v4_to_v6 As New connector(powerpoint.creator.[New]().
                                            with_host_or_ip("::1").
                                            with_remote_port(12345).
                                            with_ipv4().create())
        Dim r2 As New ref(Of delegator)()
        assertion.is_false(async_sync(c_v4_to_v6.connect(r2)))
        assertion.is_true(r2.empty())
    End Sub

    <test>
    Private Shared Sub connect_fails_cleanly_when_local_port_in_use()
        Dim port As UInt16 = rnd_port()
        Using holder As New Net.Sockets.UdpClient(port, Net.Sockets.AddressFamily.InterNetwork)
            Dim c_empty As New connector(powerpoint.creator.[New]().
                                             with_local_port(port).
                                             with_ipv4().create())
            Dim r1 As New ref(Of delegator)()
            assertion.is_false(async_sync(c_empty.connect(r1)))
            assertion.is_true(r1.empty())

            Dim c_host As New connector(powerpoint.creator.[New]().
                                            with_host_or_ip("127.0.0.1").
                                            with_local_port(port).
                                            with_ipv4().create())
            Dim r2 As New ref(Of delegator)()
            assertion.is_false(async_sync(c_host.connect(r2)))
            assertion.is_true(r2.empty())
        End Using
    End Sub

    <test>
    Private Shared Sub creator_from_var_preserves_output_on_invalid_var()
        Dim sentinel As powerpoint.creator = powerpoint.creator.[New]().with_local_port(rnd_port())
        Dim o As powerpoint.creator = sentinel
        assertion.is_false(powerpoint.creator.from_var(New var(""), o))
        assertion.reference_equal(o, sentinel)
        assertion.is_false(powerpoint.creator.from_var(Nothing, o))
        assertion.reference_equal(o, sentinel)

        Dim port As UInt16 = rnd_port()
        assertion.is_true(powerpoint.creator.from_var(New var(strcat("--local-port=", port)), o))
        assertion.not_reference_equal(o, sentinel)
        assertion.is_true(o.valid())
    End Sub

    <test>
    Private Shared Sub new_rejects_null_powerpoint_and_preserves_output()
        Using sentinel As New UdpClient()
            Dim c As UdpClient = sentinel
            assertion.is_false(connector.[New](DirectCast(Nothing, powerpoint), c))
            assertion.reference_equal(c, sentinel)
            assertion.is_false(connector.[New](DirectCast(Nothing, powerpoint), 0US, c))
            assertion.reference_equal(c, sentinel)
        End Using
    End Sub

    <test>
    Private Shared Sub sources_rejects_null_and_preserves_vector_on_dns_failure()
        Dim wildcard As New connector(powerpoint.creator.[New]().
                                          with_local_port(rnd_port()).
                                          with_remote_port(12345).create())
        assertion.is_false(async_sync(wildcard.sources(Nothing)))

        Dim unresolvable As New connector(powerpoint.creator.[New]().
                                              with_host_or_ip(strcat(guid_str(), ".invalid")).
                                              with_remote_port(12345).
                                              with_response_timeout_ms(100).create())
        assertion.is_false(async_sync(unresolvable.sources(Nothing)))

        Dim sentinel As New IPEndPoint(IPAddress.Loopback, 4321)
        Dim r As New vector(Of IPEndPoint)()
        r.emplace_back(sentinel)
        assertion.is_false(async_sync(unresolvable.sources(r)))
        assertion.equal(r.size(), 1UI)
        assertion.is_true(r(0).Equals(sentinel))
    End Sub

    <test>
    Private Shared Sub async_methods_forward_cancel_and_timeout_and_preserve_sentinels()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim c As New connector(powerpoint.creator.[New]().
                                       with_host_or_ip(strcat(guid_str(), ".invalid")).
                                       with_local_port(rnd_port()).
                                       with_remote_port(rnd_port()).
                                       with_response_timeout_ms(5000).
                                       create())
            Dim sentinel_ep As New IPEndPoint(IPAddress.Loopback, 4321)
            Dim vec As New vector(Of IPEndPoint)()
            vec.emplace_back(sentinel_ep)
            Dim sentinel_ma As New listener.multiple_accepter(const_array.elements(sentinel_ep))
            Dim ma_ref As New ref(Of listener.multiple_accepter)(sentinel_ma)
            Dim ud_ref As New ref(Of udp_dev)()
            Dim del_ref As New ref(Of delegator)()
            Dim ecs() As event_comb = {c.sources(vec), c.multiple_accepter(ma_ref), c.udp_dev(ud_ref), c.connect(del_ref)}
            Try
                For Each ec As event_comb In ecs
                    Using assertion.timelimited_operation(0, 3000)
                        assert_begin(ec)
                        If use_timeout Then
                            ec.cancellation_control.timeout(10)
                        Else
                            ec.cancel()
                        End If
                        assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                        assertion.is_false(ec.end_result())
                    End Using
                Next
                assertion.equal(vec.size(), 1UI)
                assertion.is_true(vec(0).Equals(sentinel_ep))
                assertion.reference_equal(+ma_ref, sentinel_ma)
                assertion.is_true(ud_ref.empty())
                assertion.is_true(del_ref.empty())
            Finally
                If Not del_ref.empty() Then
                    Call (+del_ref).dispose()
                End If
            End Try
        Next
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub
End Class

Public NotInheritable Class udp_connector_test
    Inherits repeat_event_comb_case_wrapper

    Public Sub New()
        MyBase.New(New udp_connector_case(), 100)
    End Sub

    Private NotInheritable Class udp_connector_case
        Inherits event_comb_case

        Private ReadOnly c As New connector(powerpoint.creator.[New]().
                                                               with_host_or_ip("www.example.org").
                                                               with_remote_port(10000).
                                                               with_ipv6().create())

        Public Overrides Function create() As event_comb
            Dim r As ref(Of delegator) = Nothing
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      Dim d As idevice(Of async_getter(Of delegator)) = Nothing
                                      If assertion.is_true(c.create(d)) AndAlso
                                         assertion.is_not_null(d) AndAlso
                                         assertion.is_not_null(d.get()) Then
                                          r = New ref(Of delegator)()
                                          ec = d.get().get(r)
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      End If
                                      Return goto_end()
                                  End Function,
                                  Function() As Boolean
                                      If assertion.is_true(ec.end_result()) AndAlso
                                         assertion.is_false(r.empty()) Then
                                          assertion.is_true((+r).active())
                                          assertion.is_true((+r).fixed_sources())
                                          assertion.is_not_null((+r).p)
                                      End If
                                      Return goto_end()
                                  End Function)
        End Function
    End Class
End Class
