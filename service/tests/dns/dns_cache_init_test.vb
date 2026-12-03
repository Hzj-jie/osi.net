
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

    Private Sub New()
    End Sub
End Class
