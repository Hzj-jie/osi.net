
Imports System.Net
Imports System.Net.Sockets
Imports System.Threading
Imports osi.root.lock
Imports osi.root.formation
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utils
Imports osi.service.tcp

Public Class socket_overlapped_peek_behavior_test
    Inherits [case]

    Private Const repeat_size As Int32 = 1024
    Private Const data_size As Int32 = 128
    Private Const overlapped_size As Int32 = 16
    Private Shared ReadOnly port As UInt16

    Shared Sub New()
        port = rnd_port()
    End Sub

    Public NotOverridable Overrides Function reserved_processors() As Int16
        Return 2
    End Function

    Private Sub client_thread(ByVal ready As AutoResetEvent)
        Dim c As New TcpClient()
        Try
            c.Connect(IPAddress.Loopback, port)
        Catch ex As Exception
            assertion.is_true(False, ex)
            Return
        End Try
        For i As Int32 = 0 To repeat_size - 1
            assertion.is_true(ready.WaitOne())
            sleep(rnd_int(1, 5))
            Dim b() As Byte = Nothing
            b = next_bytes(data_size)
            assert(array_size(b) = data_size)
            c.GetStream().Write(b, 0, data_size)
        Next
        c.Close()
    End Sub

    Public Overrides Function run() As Boolean
        Dim ready As New AutoResetEvent(False)
        Dim client_done As New ManualResetEvent(False)
        Dim l As New TcpListener(IPAddress.Loopback, port)
        l.Start()
        managed_thread_pool.push(Sub()
                                     Try
                                         client_thread(ready)
                                     Finally
                                         assertion.is_true(client_done.Set())
                                     End Try
                                 End Sub)
        Dim r As TcpClient = l.AcceptTcpClient()
        Dim peek_done As New zero_reset_event()
        Dim recv_done As New AutoResetEvent(False)
        For i As Int32 = 0 To repeat_size - 1
            assertion.is_true(ready.Set())
            Dim buffs As New vector(Of Byte())()
            Dim buff() As Byte = Nothing
            For j As Int32 = 0 To overlapped_size - 1
                peek_done.increase()
            Next
            For j As Int32 = 0 To overlapped_size - 1
                ReDim buff(data_size - 1)
                buffs.emplace_back(buff)
                r.Client().BeginReceive(buff,
                                        0,
                                        data_size,
                                        SocketFlags.Peek,
                                        Sub(ar As IAsyncResult)
                                            Try
                                                assertion.equal(r.Client().EndReceive(ar), data_size)
                                            Finally
                                                peek_done.decrease()
                                            End Try
                                        End Sub,
                                        Nothing)
            Next
            peek_done.wait()
            ReDim buff(data_size - 1)
            r.Client().BeginReceive(buff,
                                    0,
                                    data_size,
                                    SocketFlags.None,
                                    Sub(ar As IAsyncResult)
                                        Try
                                            assertion.equal(r.Client().EndReceive(ar), data_size)
                                        Finally
                                            assertion.is_true(recv_done.Set())
                                        End Try
                                    End Sub,
                                    Nothing)
            assertion.is_true(recv_done.WaitOne())

            For j As Int32 = 0 To overlapped_size - 1
                assertion.array_equal(buffs(j), buff)
            Next
        Next
        peek_done.dispose()
        recv_done.Close()
        r.Close()
        assertion.is_true(client_done.WaitOne())
        client_done.Close()
        l.Stop()
        ready.Close()
        Return True
    End Function
End Class
