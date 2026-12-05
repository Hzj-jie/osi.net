
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils

Public NotInheritable Class connectivity
    Public Enum result_t
        fail = 0                       ' No internet access
        partial_dns_resolvable = 1     ' Some golden_hosts can be resolved, but none of them can be accessed
        dns_resolvable = 2             ' All golden_hosts can be resolved, but none of them can be accessed
        partial_accessible = 3         ' Some or all golden_hosts can be resolved, but only some of them can be accessed
        accessible = 4                 ' All golden_hosts can be resolved and accessed
    End Enum

    Public Shared ReadOnly golden_hosts As const_array(Of String)
    Private Shared ReadOnly sync As New Object()
    Private Shared l_result As result_t
    Private Shared l_ms As Int64

    Shared Sub New()
        ' Except for the example hosts, other six are top six sites analyzed by alexa @ http://www.alexa.com/topsites.
        ' Latest updated on July, 23rd, 2016 09:58 (AM).
        golden_hosts = const_array.elements("example.org",
                                            "example.com",
                                            "example.net",
                                            "www.example.org",
                                            "www.example.com",
                                            "www.example.net",
                                            "www.google.com",
                                            "www.youtube.com",
                                            "www.facebook.com",
                                            "www.baidu.com",
                                            "www.yahoo.com",
                                            "www.wikipedia.org")

        ServicePointManager.Expect100Continue() = True
#If Not NET8_0_OR_GREATER Then
        Dim ssl3_val As SecurityProtocolType = SecurityProtocolType.Ssl3
#Else
        Dim ssl3_val As SecurityProtocolType = direct_cast(Of SecurityProtocolType)(48)
#End If
        For Each i As SecurityProtocolType In {SecurityProtocolType.Tls,
                                               ssl3_val,
                                               direct_cast(Of SecurityProtocolType)(768),     ' tls11
                                               direct_cast(Of SecurityProtocolType)(3072),    ' tls12
                                               direct_cast(Of SecurityProtocolType)(12288)}   ' tls13
            Try
                ServicePointManager.SecurityProtocol() = ServicePointManager.SecurityProtocol() Or i
            Catch ex As NotSupportedException
                raise_error(error_type.warning, "Unsupported security protocol ", i, ", ex ", ex)
            End Try
        Next
    End Sub

    Private NotInheritable Class connectivity_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Public Shared Function check_if_needed(ByVal result As ref(Of result_t),
                                           Optional last_result_expiration_ms As Int64 =
                                               constants.default_connectivity_expiration_time_ms) As event_comb
        Dim ec As event_comb = Nothing
        Return New connectivity_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim cached_result As result_t = result_t.fail
                    Dim cached_ms As Int64 = 0
                    SyncLock sync
                        cached_result = l_result
                        cached_ms = l_ms
                    End SyncLock
                    If nowadays.milliseconds() - cached_ms >= last_result_expiration_ms Then
                        ec = check(result)
                        Return waitfor(ec) AndAlso
                               goto_next()
                    End If
                    Return eva(result, cached_result) AndAlso
                           goto_end()
                End Function,
                Function() As Boolean
                    Return ec.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Shared Function check(ByVal result As ref(Of result_t)) As event_comb
        Dim ec As event_comb = Nothing
        Dim local_r As ref(Of result_t) = Nothing
        Return New connectivity_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    local_r = New ref(Of result_t)()
                    ec = check(local_r, golden_hosts)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end_result() Then
                        Return False
                    End If
                    SyncLock sync
                        l_result = +local_r
                        l_ms = nowadays.milliseconds()
                    End SyncLock
                    Return eva(result, +local_r) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Public Shared Function check(ByVal result As ref(Of result_t),
                                 ByVal hosts As const_array(Of String)) As event_comb
        Dim r() As ref(Of Boolean) = Nothing
        Dim a() As ref(Of Boolean) = Nothing
        Dim ecs() As event_comb = Nothing
        Return New connectivity_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    If hosts.null_or_empty() Then
                        Return eva(result, result_t.fail) AndAlso
                               goto_end()
                    End If
                    ReDim r(CInt(hosts.size()) - 1)
                    ReDim a(CInt(hosts.size()) - 1)
                    ReDim ecs(CInt(hosts.size()) - 1)
                    For i As Int32 = 0 To CInt(hosts.size()) - 1
                        r(i).renew()
                        a(i).renew()
                        ecs(i) = check_host(hosts(CUInt(i)), r(i), a(i))
                    Next
                    Return waitfor(ecs) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Dim r_at As Boolean = False
                    Dim r_af As Boolean = False
                    Dim a_at As Boolean = False
                    Dim a_af As Boolean = False
                    analyze(r, r_at, r_af)
                    analyze(a, a_at, a_af)
                    Dim res As result_t = result_t.fail
                    If r_at Then
                        If a_at Then
                            res = result_t.accessible
                        ElseIf a_af Then
                            res = result_t.dns_resolvable
                        Else
                            res = result_t.partial_accessible
                        End If
                    ElseIf r_af Then
                        assert(a_af)
                        res = result_t.fail
                    Else
                        assert(Not a_at)
                        If a_af Then
                            res = result_t.partial_dns_resolvable
                        Else
                            res = result_t.partial_accessible
                        End If
                    End If
                    Return eva(result, res) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ecs Is Nothing Then
                    For i As Int32 = 0 To array_size_i(ecs) - 1
                        If Not ecs(i) Is Nothing Then
                            ecs(i).cancel()
                        End If
                    Next
                End If
            End Sub)
    End Function

    Private Shared Sub analyze(ByVal r() As ref(Of Boolean), ByRef at As Boolean, ByRef af As Boolean)
        at = True
        af = True
        For i As Int32 = 0 To array_size_i(r) - 1
            If +r(i) Then
                af = False
                If Not at Then
                    Return
                End If
            Else
                at = False
                If Not af Then
                    Return
                End If
            End If
        Next
    End Sub

    Private Shared Function check_host(ByVal host As String,
                                       ByVal dns_resolve_result As ref(Of Boolean),
                                       ByVal access_result As ref(Of Boolean)) As event_comb
        assert(Not dns_resolve_result Is Nothing)
        assert(Not access_result Is Nothing)
        Dim ec As event_comb = Nothing
        Dim resp As ref(Of Net.WebResponse) = Nothing
        Dim resp_closed As New ref(Of singleentry)()
        Dim close_resp As Action = Sub()
                                       If Not resp Is Nothing AndAlso
                                          Not (+resp) Is Nothing AndAlso
                                          resp_closed.p.mark_in_use() Then
                                           resp.get().Close()
                                       End If
                                   End Sub
        Return New connectivity_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    dns_resolve_result.set(False)
                    access_result.set(False)
                    If host.null_or_empty() Then
                        Return goto_end()
                    End If
                    ec = get_host_entry(host, Nothing)
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end_result() Then
                        raise_error(error_type.warning, "Failed to resolve DNS of ", host)
                        Return goto_end()
                    End If
                    dns_resolve_result.set(True)
                    Dim url_host As String = host
                    Dim addr As Net.IPAddress = Nothing
                    If Not url_host.StartsWith("[", StringComparison.Ordinal) AndAlso
                       Net.IPAddress.TryParse(url_host, addr) AndAlso
                       addr.AddressFamily() = Net.Sockets.AddressFamily.InterNetworkV6 Then
                        url_host = strcat("[", url_host, "]")
                    End If
                    Dim req As Net.WebRequest = Nothing
                    Try
#Disable Warning SYSLIB0014
                        req = Net.WebRequest.Create(strcat("http://", url_host))
#Enable Warning SYSLIB0014
                    Catch ex As Exception
                        raise_error(error_type.warning,
                                    "Failed to create http request for host ",
                                    host,
                                    ", ex ",
                                    ex.Message())
                        Return goto_end()
                    End Try
                    resp = New ref(Of Net.WebResponse)()
                    ec = req.get_response(resp)
                    If Not waitfor(ec) Then
                        close_resp()
                        Return False
                    End If
                    Return goto_next()
                End Function,
                Function() As Boolean
                    close_resp()
                    If Not ec.end_result() Then
                        raise_error(error_type.warning, "Failed to request http host of ", host)
                    End If
                    Return eva(access_result, ec.end_result()) AndAlso
                           goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
                close_resp()
            End Sub)
    End Function

    Public Shared Function last_check_result() As result_t
        SyncLock sync
            Return l_result
        End SyncLock
    End Function

    Public Shared Function last_check_ms() As Int64
        SyncLock sync
            Return l_ms
        End SyncLock
    End Function

    Private Sub New()
    End Sub
End Class
