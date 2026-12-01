
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.envs
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.transmitter

Public Class complete_io_test2
    Inherits complete_io_test2(Of block_flow_adapter)

    Private ReadOnly m As mock_block

    Public Sub New()
        MyBase.New()
        m = New mock_block()
    End Sub

    Protected NotOverridable Overrides Function create_receive_flow() As block_flow_adapter
        Return New block_flow_adapter(m)
    End Function

    Protected NotOverridable Overrides Function create_send_flow() As block_flow_adapter
        Return New block_flow_adapter(m.the_other_end())
    End Function
End Class

Public MustInherit Class complete_io_test2(Of T As flow)
    Inherits [case]

    Protected MustOverride Function create_send_flow() As T
    Protected MustOverride Function create_receive_flow() As T

    Private Shared Function start_receive(ByVal f As T,
                                          ByVal b() As Byte,
                                          ByVal finished As ManualResetEvent) As Boolean
        assert(Not f Is Nothing)
        assert(Not finished Is Nothing)
        Dim ec As event_comb = Nothing
        assert_begin(New event_comb(Function() As Boolean
                                        ec = DirectCast(f, flow).receive(b)
                                        Return waitfor(ec) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        assertion.is_true(ec.end_result())
                                        assert(finished.Set())
                                        Return goto_end()
                                    End Function))
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Dim b1() As Byte = Nothing
        ' Linux net.core.rmem_max caps non-root UDP receive buffers (defaults to ~208KB).
        ' Reduce data size to <= 128KB on *nix to prevent kernel socket buffer drops during concurrent test execution.
        b1 = next_bytes(If(os.is_nix,
                           rnd_uint(8192 * 8, 8192 * 16),
                           rnd_uint(8192 * 256, 8192 * 512)))
        Dim b2() As Byte = Nothing
        ReDim b2(array_size_i(b1) - 1)
        Dim finished As New ManualResetEvent(False)
        assertion.is_true(start_receive(create_receive_flow(), b2, finished))
        Dim s As flow = create_send_flow()
        assert(Not s Is Nothing)
        assertion.is_true(async_sync(s.send(b1), minutes_to_milliseconds(1)))
        assertion.is_true(finished.WaitOne(CInt(minutes_to_milliseconds(1))))
        finished.Close()
        assertion.equal(memcmp(b1, b2), 0)
        Return True
    End Function
End Class

<test>
Public NotInheritable Class pending_io_punishment_test
    <test>
    Private Shared Sub thread_safe_idle_timeout_reset_and_concurrent_invoke()
        Dim p As New pending_io_punishment(Of _true)(80)
        assertion.is_true(async_sync(p(False)))
        sleep(100)
        assertion.is_false(async_sync(p(False)))

        assertion.is_true(async_sync(p(True)))
        assertion.is_true(async_sync(p(False)))

        sleep(100)
        assertion.is_false(async_sync(p(False)))
        p.reset()
        assertion.is_true(async_sync(p(False)))

        Dim concurrent As New pending_io_punishment(Of _true)(1000)
        Dim done As New atomic_bool()
        Dim resetter As New Thread(Sub()
                                       While Not (+done)
                                           concurrent.reset()
                                       End While
                                   End Sub)
        resetter.Start()
        Try
            For i As Int32 = 0 To 31
                assertion.is_true(async_sync(concurrent(False)))
            Next
        Finally
            done.set(True)
            resetter.Join()
        End Try
    End Sub

    Private Sub New()
    End Sub
End Class
