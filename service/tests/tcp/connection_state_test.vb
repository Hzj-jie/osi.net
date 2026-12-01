
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net
Imports System.Net.NetworkInformation
Imports System.Net.Sockets
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.tcp
Imports _socket = osi.root.utils._socket

<test>
Public NotInheritable Class connection_state_test
    <test>
    Private Shared Sub states_returns_false_for_null_and_empty_map_for_empty_array()
        Dim o As map(Of String, TcpState) = Nothing
        assertion.is_false(connection_state.states(CType(Nothing, TcpConnectionInformation()), o))
        assertion.is_null(o)

        assertion.is_true(connection_state.states(New TcpConnectionInformation() {}, o))
        assertion.is_not_null(o)
        assertion.is_true(o.empty())
    End Sub

    <test>
    Private Shared Sub query_handles_null_unconnected_disposed_and_valid_endpoints()
        Dim m As New map(Of String, TcpState)()
        Dim local As New IPEndPoint(IPAddress.Loopback, 12345)
        Dim remote As New IPEndPoint(IPAddress.Loopback, 54321)
        m(_socket.identity(local, remote)) = TcpState.Established

        assertion.equal(connection_state.query(m, local, remote), TcpState.Established)
        assertion.equal(connection_state.query(m, local, New IPEndPoint(IPAddress.Loopback, 54322)), TcpState.Unknown)
        assertion.equal(connection_state.query(CType(Nothing, map(Of String, TcpState)), local, remote),
                        TcpState.Unknown)
        assertion.equal(connection_state.query(m, CType(Nothing, IPEndPoint), remote), TcpState.Closed)
        assertion.equal(connection_state.query(m, local, CType(Nothing, IPEndPoint)), TcpState.Closed)

        assertion.equal(connection_state.query(m, CType(Nothing, Socket)), TcpState.Closed)
        assertion.equal(connection_state.query(CType(Nothing, map(Of String, TcpState)), CType(Nothing, Socket)),
                        TcpState.Closed)
        assertion.equal(connection_state.query(CType(Nothing, Socket)), TcpState.Closed)

        Using unconnected As New Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
            assertion.equal(connection_state.query(m, unconnected), TcpState.Closed)
            assertion.equal(connection_state.query(unconnected), TcpState.Closed)

            unconnected.Bind(New IPEndPoint(IPAddress.Loopback, 0))
            assertion.equal(connection_state.query(m, unconnected), TcpState.Closed)
            assertion.equal(connection_state.query(unconnected), TcpState.Closed)
        End Using

        Dim disposed As New Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        disposed.Dispose()
        assertion.equal(connection_state.query(m, disposed), TcpState.Closed)
        assertion.equal(connection_state.query(CType(Nothing, map(Of String, TcpState)), disposed), TcpState.Closed)
        assertion.equal(connection_state.query(disposed), TcpState.Closed)
    End Sub

    Private Sub New()
    End Sub
End Class
