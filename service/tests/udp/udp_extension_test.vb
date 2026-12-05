
Imports System.Net
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.udp

Public Class udp_extension_test
    Inherits [case]

    Private Shared ReadOnly match_cases() As pair(Of String, String)
    Private Shared ReadOnly unmatch_cases() As pair(Of String, String)

    Shared Sub New()
        match_cases = {
            pair.emplace_of("10.0.0.1", "10.0.0.255"),
            pair.emplace_of("10.0.0.1", "10.255.255.255"),
            pair.emplace_of("127.0.0.1", "0.0.0.0"),
            pair.emplace_of("::1", "::")
        }

        unmatch_cases = {
            pair.emplace_of("10.0.0.1", "10.0.0.254"),
            pair.emplace_of("10.0.0.1", "10.0.1.255"),
            pair.emplace_of("::1", "0.0.0.0"),
            pair.emplace_of("127.0.0.1", "::")
        }
    End Sub

    Private Shared Function match_endpoint_test() As Boolean
        For i As Int32 = 0 To array_size(match_cases) - 1
            assertion.is_true(New IPEndPoint(IPAddress.Parse(match_cases(i).first), 1000).match_endpoint(
                        New IPEndPoint(IPAddress.Parse(match_cases(i).second), 1000)))
            assertion.is_true(New IPEndPoint(IPAddress.Parse(match_cases(i).first), 1000).match_endpoint(
                        New IPEndPoint(IPAddress.Parse(match_cases(i).second), 0)))
            assertion.is_false(New IPEndPoint(IPAddress.Parse(match_cases(i).first), 1000).match_endpoint(
                         New IPEndPoint(IPAddress.Parse(match_cases(i).second), 1001)))
        Next
        For i As Int32 = 0 To array_size(unmatch_cases) - 1
            assertion.is_false(New IPEndPoint(IPAddress.Parse(unmatch_cases(i).first), 1000).match_endpoint(
                         New IPEndPoint(IPAddress.Parse(unmatch_cases(i).second), 1000)))
            assertion.is_false(New IPEndPoint(IPAddress.Parse(unmatch_cases(i).first), 1000).match_endpoint(
                         New IPEndPoint(IPAddress.Parse(unmatch_cases(i).second), 0)))
        Next
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return match_endpoint_test()
    End Function
End Class

<test>
Public NotInheritable Class _46_collection_test
    Private Shared should_succeed As Boolean
    Private Shared created_instance As Object

    Private NotInheritable Class test_new
        Inherits __do(Of powerpoint, UInt16, Object, Boolean)

        Public Overrides Function at(ByRef i As powerpoint, ByRef j As UInt16, ByRef k As Object) As Boolean
            If Not should_succeed OrElse j = socket_invalid_port Then
                Return False
            End If
            k = created_instance
            Return True
        End Function
    End Class

    Private NotInheritable Class test_collection
        Inherits _46_collection(Of Object, test_new)
    End Class

    <test>
    Private Shared Sub allocation_failure_returns_false_without_poisoning_slot()
        Dim port As UInt16 = rnd_port()
        Dim p As powerpoint = powerpoint.creator.[New]().with_ipv4().with_local_port(port).create()
        Dim sentinel As New Object()
        Dim o As Object = sentinel

        should_succeed = False
        created_instance = Nothing
        assertion.is_false(test_collection.[New](p, o))
        assertion.reference_equal(o, sentinel)

        created_instance = New Object()
        should_succeed = True
        assertion.is_true(test_collection.[New](p, o))
        assertion.reference_equal(o, created_instance)
        assertion.is_true(test_collection.[erase](p))

        Dim p_remote As powerpoint = powerpoint.creator.[New]().
            with_ipv4().
            with_host_or_ip("127.0.0.1").
            with_remote_port(port).
            create()
        Dim next_port As UInt16 = 0
        Dim next_obj As Object = Nothing
        assertion.is_true(test_collection.[next](p_remote, next_port, next_obj))
        assertion.equal(next_port, CUShort(1))
        assertion.reference_equal(next_obj, created_instance)
        assertion.is_true(test_collection.[erase](p_remote, next_port))
    End Sub

    Private Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class udp_powerpoint_create_var_test
    <test>
    Private Shared Sub with_var_supports_bare_boolean_switches_and_resets_defaults()
        For Each prefix As String In {"--", "~"}
            Dim p_bare As powerpoint = Nothing
            Dim raw As String = strcat("--local-port=", rnd_port(),
                                       " ", prefix, "ipv4",
                                       " ", prefix, "accept-new-connection")
            assertion.is_true(powerpoint.creator.[New]().
                                  with_ipv6().
                                  with_accept_new_connection(False).
                                  with_var(New osi.service.argument.var(raw)).
                                  create(p_bare),
                              raw)
            If assertion.is_not_null(p_bare, raw) Then
                assertion.is_true(p_bare.ipv4, raw)
                assertion.is_true(p_bare.accept_new_connection, raw)
            End If
        Next

        Dim p_false As powerpoint = Nothing
        assertion.is_true(powerpoint.creator.[New]().
                              with_ipv4().
                              with_accept_new_connection(True).
                              with_var(New osi.service.argument.var(
                                  strcat("--local-port=", rnd_port(), " --ipv4=false --accept-new-connection=false"))).
                              create(p_false))
        If assertion.is_not_null(p_false) Then
            assertion.is_false(p_false.ipv4)
            assertion.is_false(p_false.accept_new_connection)
        End If

        Dim p_def As powerpoint = powerpoint.creator.[New]().with_local_port(rnd_port()).create()
        For Each raw_reset As String In {
            strcat("--local-port=", rnd_port()),
            strcat("--local-port=", rnd_port(), " --ipv4=bogus --accept-new-connection=bogus")
        }
            Dim p_reset As powerpoint = Nothing
            assertion.is_true(powerpoint.creator.[New]().
                                  with_ipv6().
                                  with_accept_new_connection(Not p_def.accept_new_connection).
                                  with_var(New osi.service.argument.var(raw_reset)).
                                  create(p_reset),
                              raw_reset)
            If assertion.is_not_null(p_reset, raw_reset) Then
                assertion.equal(p_reset.ipv4, p_def.ipv4, raw_reset)
                assertion.equal(p_reset.accept_new_connection,
                                p_def.accept_new_connection,
                                raw_reset)
            End If
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
