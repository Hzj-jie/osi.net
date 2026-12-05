
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Net.Sockets
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class socket_test
    <test>
    Private Shared Sub io_control_code_to_str_and_set_iocontrol_handle_int64_values_without_overflow()
#Disable Warning CA1416
        assertion.equal(io_control_code_to_str(CLng(IOControlCode.KeepAliveValues)),
                        IOControlCode.KeepAliveValues.ToString())
        assertion.equal(io_control_code_to_str(CLng(IOControlCode.ReceiveAll)),
                        IOControlCode.ReceiveAll.ToString())
        assertion.equal(io_control_code_to_str(CLng(max_int32) + 1L),
                        Convert.ToString(CLng(max_int32) + 1L))
        assertion.equal(io_control_code_to_str(-1L), "-1")
        assertion.equal(io_control_code_to_str(Int64.MaxValue), Convert.ToString(Int64.MaxValue))
        assertion.equal(io_control_code_to_str(Int64.MinValue), Convert.ToString(Int64.MinValue))

        Dim payload(11) As Byte
        assertion.equal(DirectCast(Nothing, Socket).set_iocontrol(CLng(IOControlCode.KeepAliveValues), payload), npos)

        Dim closed As New Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        closed.Close()
        Dim r As Int32 = closed.set_iocontrol(CLng(IOControlCode.KeepAliveValues), payload)
#Enable Warning CA1416
        If os.is_windows Then
            assertion.equal(r, npos)
        Else
            assertion.equal(r, 0)
        End If
    End Sub

    Private Sub New()
    End Sub
End Class
