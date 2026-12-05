
#If 0 Then

Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utt
Imports osi.service.selector
Imports osi.service.udp

Public NotInheritable Class udp_sharedtransmitter_test
    Inherits event_comb_case

    Private Shared ReadOnly end_bytes() As Byte = random_data()
    Private Shared ReadOnly local_port As UInt16 = rnd_port()
    Private ReadOnly c As New collection()
    Private ReadOnly failure_count As New atomic_int()
    Private incoming_powerpoint As powerpoint
    Private outgoing_powerpoint As powerpoint
    Private listen_component As ref_instance(Of UdpClient)
    Private listen_dispenser As dispenser(Of Byte(), const_pair(Of String, UInt16))

    Private Shared Function random_data() As Byte()
        Dim r() As Byte = Nothing
        Do
            r = rnd_bytes(rnd_uint(max_uint8, CUInt(max_uint8) << 2))
        Loop While memcmp(r, end_bytes) = 0
        Return r
    End Function

    Public Overrides Function prepare() As Boolean
        If MyBase.prepare() Then
            incoming_powerpoint = powerpoint.creator.[New]().
                                                     with_ipv6().
                                                     with_local_port(local_port).
                                                     create()
            outgoing_powerpoint = powerpoint.creator.[New]().
                                                     with_ipv6().
                                                     with_remote_port(local_port).
                                                     with_host_or_ip("localhost").
                                                     create()
            failure_count.set(0)
            assertion.is_true(c.[New](incoming_powerpoint,
                                incoming_powerpoint.local_port,
                                listen_component))
            assertion.is_true(c.[New](incoming_powerpoint,
                                incoming_powerpoint.local_port,
                                listen_component,
                                listen_dispenser))
            Return True
        Else
            Return False
        End If
    End Function

    Public Overrides Function finish() As Boolean
        incoming_powerpoint.close()
        Return MyBase.finish()
    End Function

    Private Function ping() As event_comb
        Const round As Int32 = 1000
        Dim sc As sharedtransmitter(Of UInt16, String, UdpClient, Byte(), powerpoint) = Nothing
        Dim ec As event_comb = Nothing
        Dim i As Int32 = 0
        Dim data() As Byte = Nothing
        Dim r As ref(Of Byte()) = Nothing
        Return New event_comb(Function() As Boolean
                                  sc = sharedtransmitter(Of UInt16, String, UdpClient, Byte(), powerpoint).creator.
                                           [New]().
                                           with_parameter(outgoing_powerpoint).
                                           with_remote(outgoing_powerpoint.remote_endpoint()).
                                           with_collection(c).
                                           with_functor(Of functor)().
                                           create()
                                  If assertion.is_not_null(sc) Then
                                      r = New ref(Of Byte())()
                                      Return goto_next()
                                  Else
                                      Return False
                                  End If
                              End Function,
                              Function() As Boolean
                                  i += 1
                                  If i = round Then
                                      Return goto_end()
                                  ElseIf i = round - 1 Then
                                      data = end_bytes
                                  Else
                                      data = random_data()
                                  End If
                                  assert(Not data Is Nothing)
                                  ec = sc.sender.send(data)
                                  Return waitfor(ec) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      ec = sc.receiver.receive(r)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  Else
                                      failure_count.increment()
                                      Return [goto](1)
                                  End If
                              End Function,
                              Function() As Boolean
                                  If ec.end_result() Then
                                      assertion.array_equal(+r, data)
                                  Else
                                      failure_count.increment()
                                  End If
                                  Return [goto](1)
                              End Function)
    End Function

    Private Sub echo(ByVal c As sharedtransmitter(Of UInt16, String, UdpClient, Byte(), powerpoint))
        assert(Not c Is Nothing)
        Dim p As ref(Of Byte()) = Nothing
        Dim ec As event_comb = Nothing
        assert_begin(New event_comb(Function() As Boolean
                                        p = New ref(Of Byte())()
                                        Return goto_next()
                                    End Function,
                                    Function() As Boolean
                                        ec = c.receiver.receive(p)
                                        Return waitfor(ec) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        If ec.end_result() Then
                                            ec = c.sender.send(+p)
                                            Return waitfor(ec) AndAlso
                                                   goto_next()
                                        Else
                                            failure_count.increment()
                                            Return [goto](1)
                                        End If
                                    End Function,
                                    Function() As Boolean
                                        If Not ec.end_result() Then
                                            failure_count.increment()
                                        End If

                                        If memcmp(+p, end_bytes) = 0 Then
                                            Return goto_end()
                                        Else
                                            Return [goto](1)
                                        End If
                                    End Function))
    End Sub

    Public Overrides Function create() As event_comb
        AddHandler c.new_sharedtransmitter_exported,
                   Sub(ByVal new_component As sharedtransmitter(Of UInt16, String, UdpClient, Byte(), powerpoint))
                       If assertion.is_not_null(new_component) Then
                           echo(new_component)
                       End If
                   End Sub

        Const size As Int32 = 10
        Dim ecs() As event_comb = Nothing
        Return New event_comb(Function() As Boolean
                                  ReDim ecs(size - 1)
                                  For i As Int32 = 0 To size - 1
                                      ecs(i) = ping()
                                  Next
                                  Return waitfor(ecs) AndAlso
                                         goto_next()
                              End Function,
                              Function() As Boolean
                                  Return ecs.end_result() AndAlso
                                         goto_end()
                              End Function)
    End Function
End Class

#End If

<osi.root.utt.attributes.test>
Public NotInheritable Class udp_bytes_dev_cancel_test
    Private NotInheritable Class udp_client_getter
        Implements osi.root.formation.getter(Of System.Net.Sockets.UdpClient)

        Private ReadOnly c As System.Net.Sockets.UdpClient

        Public Sub New(ByVal c As System.Net.Sockets.UdpClient)
            Me.c = c
        End Sub

        Public Function [get](ByRef r As System.Net.Sockets.UdpClient) As Boolean _
                             Implements osi.root.formation.getter(Of System.Net.Sockets.UdpClient).get
            r = c
            Return Not c Is Nothing
        End Function
    End Class

    <osi.root.utt.attributes.test>
    Private Shared Sub receive_and_send_forward_cancel_and_timeout()
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim c As New System.Net.Sockets.UdpClient(
                New System.Net.IPEndPoint(System.Net.IPAddress.Loopback, osi.root.utt.rnd_port()))
            Try
                Dim dev As New osi.service.udp.udp_bytes_dev(New udp_client_getter(c))
                Dim sentinel As osi.root.formation.pair(Of Byte(), osi.root.formation.const_pair(Of String, UInt16)) =
                    osi.root.formation.pair.emplace_of(
                        New Byte() {9},
                        osi.root.formation.const_pair.emplace_of("127.0.0.1", CUShort(1)))
                Dim out_ref As New osi.root.connector.ref(Of osi.root.formation.pair(Of Byte(), osi.root.formation.const_pair(Of String, UInt16)))(sentinel)
                Dim ec As osi.root.procedure.event_comb = dev.receive(out_ref)
                Using osi.root.utt.assertion.timelimited_operation(0, 2000)
                    osi.root.procedure.assert_begin(ec)
                    osi.root.utt.assertion.is_true(
                        osi.root.connector.sleep_wait_until(Function() ec.pending(), 1, 2000))
                    If use_timeout Then
                        ec.cancellation_control.timeout(30)
                    Else
                        ec.cancel()
                    End If
                    osi.root.utt.assertion.is_true(
                        osi.root.connector.sleep_wait_until(Function() ec.end(), 1, 2000))
                    osi.root.utt.assertion.is_false(ec.end_result())
                End Using
                osi.root.utt.assertion.reference_equal(+out_ref, sentinel)
            Finally
                c.Close()
            End Try
        Next

        Dim send_c As New System.Net.Sockets.UdpClient(
            New System.Net.IPEndPoint(System.Net.IPAddress.Loopback, osi.root.utt.rnd_port()))
        Dim dst_c As New System.Net.Sockets.UdpClient(
            New System.Net.IPEndPoint(System.Net.IPAddress.Loopback, osi.root.utt.rnd_port()))
        Try
            Dim dst_port As UInt16 = CUShort(DirectCast(dst_c.Client.LocalEndPoint, System.Net.IPEndPoint).Port)
            Dim dev As New osi.service.udp.udp_bytes_dev(New udp_client_getter(send_c))
            Dim msg As osi.root.formation.pair(Of Byte(), osi.root.formation.const_pair(Of String, UInt16)) =
                osi.root.formation.pair.emplace_of(
                    New Byte() {1, 2, 3, 4},
                    osi.root.formation.const_pair.emplace_of("127.0.0.1", dst_port))
            For i As Int32 = 0 To 7
                Dim ec As osi.root.procedure.event_comb = dev.send(msg)
                osi.root.procedure.assert_begin(ec)
                ec.cancel()
                osi.root.utt.assertion.is_true(
                    osi.root.connector.sleep_wait_until(Function() ec.end(), 1, 2000))
            Next
        Finally
            send_c.Close()
            dst_c.Close()
        End Try
        osi.root.connector.sleep_wait_until(
            Function() osi.root.utils.queue_runner.size() <= osi.root.constants.uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
