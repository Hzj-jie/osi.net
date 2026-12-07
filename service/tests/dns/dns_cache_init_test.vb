
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.dns

<test>
<reserved_processors(max_int16)>
Public NotInheritable Class dns_cache_init_test
    <test>
    Private Shared Sub init_and_reset_rebuild_caches()
        Try
            dns_cache.reset()

            Dim he As New ref(Of IPHostEntry)()
            assertion.is_true(async_sync(dns_cache.resolve("localhost", he)))
            assertion.is_false(he.empty())

            Dim cached As New ref(Of IPHostEntry)()
            assertion.is_true(timeslice_sleep_wait_until(
                                  Function() As Boolean
                                      Return async_sync(dns_cache.query_host_to_ip_cache("localhost", cached))
                                  End Function,
                                  seconds_to_milliseconds(5)))
            assertion.is_false(cached.empty())

            dns_cache.init(1024, 1)
            assertion.is_false(async_sync(dns_cache.query_host_to_ip_cache("localhost", cached)))

            he.clear()
            assertion.is_true(async_sync(dns_cache.resolve("localhost", he)))
            assertion.is_false(he.empty())
            sleep(20)
            assertion.is_false(async_sync(dns_cache.query_host_to_ip_cache("localhost", cached)))

            dns_cache.reset()
            he.clear()
            assertion.is_true(async_sync(dns_cache.resolve("localhost", he)))
            assertion.is_false(he.empty())
            assertion.is_true(timeslice_sleep_wait_until(
                                  Function() As Boolean
                                      Return async_sync(dns_cache.query_host_to_ip_cache("localhost", cached))
                                  End Function,
                                  seconds_to_milliseconds(5)))
            sleep(20)
            assertion.is_true(async_sync(dns_cache.query_host_to_ip_cache("localhost", cached)))

            dns_cache.reset_max_size()
            assertion.is_false(async_sync(dns_cache.query_host_to_ip_cache("localhost", cached)))

            he.clear()
            assertion.is_true(async_sync(dns_cache.resolve("localhost", he)))
            assertion.is_true(timeslice_sleep_wait_until(
                                  Function() As Boolean
                                      Return async_sync(dns_cache.query_host_to_ip_cache("localhost", cached))
                                  End Function,
                                  seconds_to_milliseconds(5)))

            dns_cache.reset_retire_ticks()
            assertion.is_false(async_sync(dns_cache.query_host_to_ip_cache("localhost", cached)))
        Finally
            dns_cache.reset()
        End Try
    End Sub

    <test>
    Private Shared Sub failed_or_timed_out_lookup_preserves_caller_ref_and_null_ref_caches()
        Try
            dns_cache.reset()
            Dim sentinel As New IPHostEntry() With {.HostName = "sentinel.local"}
            Dim r As New ref(Of IPHostEntry)(sentinel)

            assertion.is_false(async_sync(dns_cache.resolve("", r)))
            assertion.reference_equal(+r, sentinel)

            assertion.is_false(async_sync(dns_cache.reverse_lookup("", r)))
            assertion.reference_equal(+r, sentinel)

            assertion.is_false(async_sync(dns_cache.resolve(strcat(guid_str(), ".invalid"), r, 0)))
            assertion.reference_equal(+r, sentinel)

            assertion.is_true(async_sync(dns_cache.resolve("localhost", DirectCast(Nothing, ref(Of IPHostEntry)))))
            Dim cached As New ref(Of IPHostEntry)()
            assertion.is_true(sleep_wait_until(
                                  Function() As Boolean
                                      Return async_sync(dns_cache.query_host_to_ip_cache("localhost", cached))
                                  End Function,
                                  1,
                                  seconds_to_milliseconds(5)))
            assertion.is_false(cached.empty())
        Finally
            dns_cache.reset()
        End Try
    End Sub

    Private NotInheritable Class blocking_dns_cache
        Implements osi.service.cache.icache2(Of String, IPHostEntry)

        Public ReadOnly started As New osi.root.event.signal_event()
        Public ReadOnly gate As New osi.root.event.signal_event()
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function clear() As event_comb Implements osi.service.cache.icache2(Of String, IPHostEntry).clear
            Return event_comb.succeeded()
        End Function

        Public Function empty() As event_comb Implements osi.service.cache.icache2(Of String, IPHostEntry).empty
            Return event_comb.succeeded()
        End Function

        Public Function [erase](ByVal key As String) As event_comb Implements osi.service.cache.icache2(Of String, IPHostEntry).erase
            Return event_comb.succeeded()
        End Function

        Public Function [get](ByVal key As String, ByVal value As ref(Of IPHostEntry)) As event_comb _
                             Implements osi.service.cache.icache2(Of String, IPHostEntry).get
            Dim ie As New event_comb(Function() As Boolean
                                         started.mark()
                                         Return waitfor(gate) AndAlso goto_next()
                                     End Function,
                                     Function() As Boolean
                                         Return False
                                     End Function)
            inner_ec.set(ie)
            Return ie
        End Function

        Public Function have(ByVal key As String) As event_comb Implements osi.service.cache.icache2(Of String, IPHostEntry).have
            Return event_comb.failed()
        End Function

        Public Function [set](ByVal key As String, ByVal value As IPHostEntry) As event_comb _
                             Implements osi.service.cache.icache2(Of String, IPHostEntry).set
            Return event_comb.succeeded()
        End Function

        Public Function size(ByVal value As ref(Of Int64)) As event_comb _
                            Implements osi.service.cache.icache2(Of String, IPHostEntry).size
            Return event_comb.failed()
        End Function
    End Class

    <test>
    Private Shared Sub cancel_and_timeout_forward_and_preserve_sentinels()
        Dim h2ip_f As System.Reflection.FieldInfo =
            GetType(dns_cache).GetField("h2ip", System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
        Dim ip2h_f As System.Reflection.FieldInfo =
            GetType(dns_cache).GetField("ip2h", System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
        assert(Not h2ip_f Is Nothing AndAlso Not ip2h_f Is Nothing)
        Try
            For Each use_timeout As Boolean In New Boolean() {False, True}
                Dim verify As Action(Of Func(Of event_comb), Action) =
                    Sub(ByVal invoke As Func(Of event_comb), ByVal assert_sentinel As Action)
                        Dim stub As New blocking_dns_cache()
                        h2ip_f.SetValue(Nothing, stub)
                        ip2h_f.SetValue(Nothing, stub)
                        Dim ec As event_comb = invoke()
                        Try
                            assert_begin(ec)
                            assertion.is_true(stub.started.wait(2000))
                            assertion.is_true(sleep_wait_until(Function() (+stub.inner_ec).pending(), 1, 2000))
                            If use_timeout Then
                                ec.cancellation_control.timeout(30)
                            Else
                                ec.cancel()
                            End If
                            assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000))
                            assertion.is_false(ec.end_result())
                            assertion.is_true(sleep_wait_until(Function() (+stub.inner_ec).end(), 1, 2000))
                            assertion.is_false((+stub.inner_ec).end_result())
                            assert_sentinel()
                        Finally
                            stub.gate.mark()
                            If Not (+stub.inner_ec) Is Nothing Then
                                sleep_wait_until(Function() (+stub.inner_ec).end(), 1, 2000)
                            End If
                        End Try
                    End Sub

                Dim sentinel_he As New IPHostEntry() With {.HostName = "sentinel.local"}
                Dim he_ref As New ref(Of IPHostEntry)(sentinel_he)
                verify(Function() dns_cache.resolve("slow.local", he_ref, 60000),
                       Sub() assertion.reference_equal(+he_ref, sentinel_he))

                Dim sentinel_ip As IPAddress = IPAddress.Parse("10.0.0.1")
                Dim ip_ref As New ref(Of IPAddress)(sentinel_ip)
                verify(Function() dns_cache.resolve("slow.local", ip_ref, 60000),
                       Sub() assertion.reference_equal(+ip_ref, sentinel_ip))

                Dim str_ref As New ref(Of String)("sentinel-ip")
                verify(Function() dns_cache.resolve("slow.local", str_ref, 60000),
                       Sub() assertion.equal(+str_ref, "sentinel-ip"))

                he_ref.set(sentinel_he)
                verify(Function() dns_cache.reverse_lookup("127.0.0.1", he_ref, 60000),
                       Sub() assertion.reference_equal(+he_ref, sentinel_he))

                str_ref.set("sentinel-host")
                verify(Function() dns_cache.reverse_lookup("127.0.0.1", str_ref, 60000),
                       Sub() assertion.equal(+str_ref, "sentinel-host"))
            Next

            dns_cache.reset()
            Dim timeout_sentinel As New IPHostEntry() With {.HostName = "keep.local"}
            Dim timeout_ref As New ref(Of IPHostEntry)(timeout_sentinel)
            assertion.is_false(async_sync(dns_cache.resolve(strcat(guid_str(), ".invalid"), timeout_ref, 10)))
            assertion.reference_equal(+timeout_ref, timeout_sentinel)
        Finally
            dns_cache.reset()
        End Try
        sleep_wait_until(Function() osi.root.utils.queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    <test>
    Private Shared Sub default_init_rejects_zero_and_invalid_cache_size()
        Dim default_init As System.Reflection.MethodInfo =
            GetType(dns_cache).GetMethod("default_init",
                                         System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
        Dim rebuild_caches As System.Reflection.MethodInfo =
            GetType(dns_cache).GetMethod("rebuild_caches",
                                         System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
        Dim max_size_f As System.Reflection.FieldInfo =
            GetType(dns_cache).GetField("max_size",
                                        System.Reflection.BindingFlags.Static Or System.Reflection.BindingFlags.NonPublic)
        assert(Not default_init Is Nothing AndAlso Not rebuild_caches Is Nothing AndAlso Not max_size_f Is Nothing)
        Try
            Using New osi.root.envs.scoped_environments("dns_cache_size", "64")
                default_init.Invoke(Nothing, Nothing)
                assertion.equal(CULng(max_size_f.GetValue(Nothing)), 64UL)
                rebuild_caches.Invoke(Nothing, Nothing)
            End Using

            Using New osi.root.envs.scoped_environments("dns_cache_size", "0")
                default_init.Invoke(Nothing, Nothing)
                assertion.equal(CULng(max_size_f.GetValue(Nothing)), 1024UL)
                rebuild_caches.Invoke(Nothing, Nothing)
            End Using

            Using New osi.root.envs.scoped_environments("dns_cache_size", "bogus")
                default_init.Invoke(Nothing, Nothing)
                assertion.equal(CULng(max_size_f.GetValue(Nothing)), 1024UL)
                rebuild_caches.Invoke(Nothing, Nothing)
            End Using
        Finally
            dns_cache.reset()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
