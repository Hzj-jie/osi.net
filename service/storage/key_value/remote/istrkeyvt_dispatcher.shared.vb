
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.service.commander
Imports osi.service.commander.constants
Imports parameter = osi.service.storage.constants.remote.parameter

Partial Public Class istrkeyvt_dispatcher
    Private Shared Function a_strkeyvt(ByVal strkeyvt As istrkeyvt) As istrkeyvt
        Return assert_which.of(strkeyvt).is_not_null()
    End Function

    Private NotInheritable Class handle_event_comb
        Inherits event_comb

        Public Sub New(ByVal steps() As Func(Of Boolean),
                       ByVal on_suspend As System.Action)
            MyBase.New(steps)
            assert(Not on_suspend Is Nothing)
            attach_suspending(Sub() on_suspend())
        End Sub
    End Class

    Private Shared Function handle(ByVal i As command,
                                   ByVal o As command,
                                   ByVal d As Func(Of event_comb)) As event_comb
        assert(Not d Is Nothing)
        Dim ec As event_comb = Nothing
        Return New handle_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    ec = d()
                    Return waitfor(ec) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    If Not ec.end_result() Then
                        o.attach(response.failure)
                    End If
                    Return goto_end()
                End Function},
            Sub()
                If Not ec Is Nothing Then
                    ec.cancel()
                End If
            End Sub)
    End Function

    Private Shared Function handle(ByVal i As command,
                                   ByVal o As command,
                                   ByVal p As Func(Of Boolean),
                                   ByVal d As Func(Of event_comb),
                                   ByVal r As Func(Of Boolean)) As event_comb
        Return handle(i,
                      o,
                      Function() As event_comb
                          assert(Not d Is Nothing)
                          Dim ec As event_comb = Nothing
                          Return New handle_event_comb(
                              New Func(Of Boolean)() {
                                  Function() As Boolean
                                      If p Is Nothing OrElse p() Then
                                          ec = d()
                                          Return waitfor(ec) AndAlso
                                                 goto_next()
                                      Else
                                          o.attach(response.invalid_request)
                                          Return goto_end()
                                      End If
                                  End Function,
                                  Function() As Boolean
                                      If ec.end_result() AndAlso (r Is Nothing OrElse r()) Then
                                          o.attach(response.success)
                                          Return goto_end()
                                      Else
                                          Return False
                                      End If
                                  End Function},
                              Sub()
                                  If Not ec Is Nothing Then
                                      ec.cancel()
                                  End If
                              End Sub)
                      End Function)
    End Function

    Private Shared Function amuw(ByVal i As command,
                                 ByVal o As command,
                                 ByVal d As Func(Of String,
                                                    Byte(),
                                                    Int64,
                                                    ref(Of Boolean),
                                                    event_comb)) As event_comb
        assert(Not d Is Nothing)
        Dim key As String = Nothing
        Dim buff() As Byte = Nothing
        Dim ts As Int64 = 0
        Dim result As ref(Of Boolean) = Nothing
        Return handle(i,
                      o,
                      Function() As Boolean
                          Return parse_key_buff_timestamp(i, key, buff, ts)
                      End Function,
                      Function() As event_comb
                          result = New ref(Of Boolean)()
                          Return d(key, buff, ts, result)
                      End Function,
                      Function() As Boolean
                          o.attach(parameter.result, +result)
                          Return True
                      End Function)
    End Function

    Private Shared Function key_handle(ByVal i As command,
                                       ByVal o As command,
                                       ByVal d As Func(Of String,
                                                          event_comb),
                                       ByVal r As Func(Of Boolean)) As event_comb
        assert(Not d Is Nothing)
        Dim key As String = Nothing
        Return handle(i,
                      o,
                      Function() As Boolean
                          Return i.parameter(parameter.key, key)
                      End Function,
                      Function() As event_comb
                          Return d(key)
                      End Function,
                      r)
    End Function

    Private Shared Function result_handle(ByVal i As command,
                                          ByVal o As command,
                                          ByVal p As Func(Of Boolean),
                                          ByVal d As Func(Of ref(Of Boolean),
                                                             event_comb)) As event_comb
        assert(Not d Is Nothing)
        Dim r As ref(Of Boolean) = Nothing
        Return handle(i,
                      o,
                      p,
                      Function() As event_comb
                          r = New ref(Of Boolean)()
                          Return d(r)
                      End Function,
                      Function() As Boolean
                          o.attach(parameter.result, +r)
                          Return True
                      End Function)
    End Function

    Private Shared Function size_handle(ByVal i As command,
                                        ByVal o As command,
                                        ByVal p As Func(Of Boolean),
                                        ByVal d As Func(Of ref(Of Int64),
                                                           event_comb)) As event_comb
        assert(Not d Is Nothing)
        Dim r As ref(Of Int64) = Nothing
        Return handle(i,
                      o,
                      p,
                      Function() As event_comb
                          r = New ref(Of Int64)()
                          Return d(r)
                      End Function,
                      Function() As Boolean
                          o.attach(parameter.size, +r)
                          Return True
                      End Function)
    End Function

    Private Shared Function key_result_handle(ByVal i As command,
                                              ByVal o As command,
                                              ByVal d As Func(Of String,
                                                                 ref(Of Boolean),
                                                                 event_comb)) As event_comb
        assert(Not d Is Nothing)
        Dim key As String = Nothing
        Dim r As ref(Of Boolean) = Nothing
        Return handle(i,
                      o,
                      Function() As Boolean
                          Return i.parameter(parameter.key, key)
                      End Function,
                      Function() As event_comb
                          r = New ref(Of Boolean)()
                          Return d(key, r)
                      End Function,
                      Function() As Boolean
                          o.attach(parameter.result, +r)
                          Return True
                      End Function)
    End Function

    Private Shared Function parse_key_buff_timestamp(ByVal i As command,
                                                     ByRef key As String,
                                                     ByRef buff() As Byte,
                                                     ByRef ts As Int64) As Boolean
        If i Is Nothing Then
            Return False
        Else
            Return i.parameter(parameter.key, key) AndAlso
                   Not key.null_or_empty() AndAlso
                   i.parameter(parameter.buff, buff) AndAlso
                   Not isemptyarray(buff) AndAlso
                   If(i.parameter(parameter.timestamp, ts), ts >= 0, eva(ts, now_as_timestamp()))
        End If
    End Function
End Class
