
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.service.transmitter

Public Class buffered_flower(Of T)
    Inherits flower(Of T)

    Public ReadOnly input_flower As direct_flower(Of T)
    Public ReadOnly output_flower As direct_flower(Of T)
    Private ReadOnly output_stopped As New ref(Of singleentry)()

    Private Shared Function create_input_flower(ByVal input As T_receiver(Of T),
                                                ByVal pipe_dev As pipe_dev(Of T),
                                                ByVal sense_timeout_ms As Int64,
                                                ByVal broken_pipe As ref(Of singleentry),
                                                ByVal idle_timeout_ms As Int64,
                                                ByVal result As atomic_int64,
                                                ByVal treat_no_flow_as_failure As Boolean) _
                                               As direct_flower(Of T)
        assert(Not input Is Nothing)
        assert(Not pipe_dev Is Nothing)
        assert(Not broken_pipe Is Nothing)
        Return New direct_flower(Of T)(input,
                                       pipe_dev,
                                       sense_timeout_ms,
                                       broken_pipe,
                                       idle_timeout_ms,
                                       result,
                                       treat_no_flow_as_failure)
    End Function

    Private Shared Function create_output_flower(ByVal pipe_dev As pipe_dev(Of T),
                                                 ByVal output As T_sender(Of T),
                                                 ByVal sense_timeout_ms As Int64,
                                                 ByVal broken_pipe As ref(Of singleentry),
                                                 ByVal idle_timeout_ms As Int64,
                                                 ByVal treat_no_flow_as_failure As Boolean) As direct_flower(Of T)
        assert(Not pipe_dev Is Nothing)
        assert(Not output Is Nothing)
        assert(Not broken_pipe Is Nothing)
        Return New direct_flower(Of T)(pipe_dev,
                                       output,
                                       sense_timeout_ms,
                                       broken_pipe,
                                       idle_timeout_ms,
                                       Nothing,
                                       treat_no_flow_as_failure)
    End Function

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal sense_timeout_ms As Int64,
                   ByVal broken_pipe As ref(Of singleentry),
                   ByVal pipe As pipe(Of T),
                   ByVal idle_timoeut_ms As Int64,
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        MyBase.New()
        assert(Not pipe Is Nothing)
        Dim pipe_dev As pipe_dev(Of T) = Nothing
        pipe_dev = New pipe_dev(Of T)(pipe, output_stopped)
        If broken_pipe Is Nothing Then
            broken_pipe = New ref(Of singleentry)()
        End If
        Me.input_flower = create_input_flower(input,
                                              pipe_dev,
                                              sense_timeout_ms,
                                              broken_pipe,
                                              idle_timoeut_ms,
                                              result,
                                              treat_no_flow_as_failure)
        Me.output_flower = create_output_flower(pipe_dev,
                                                output,
                                                sense_timeout_ms,
                                                New ref(Of singleentry)(),
                                                idle_timoeut_ms,
                                                treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal sense_timeout_ms As Int64,
                   ByVal broken_pipe As ref(Of singleentry),
                   ByVal pipe As pipe(Of T),
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, sense_timeout_ms, broken_pipe, pipe, npos, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal sense_timeout_ms As Int64,
                   ByVal broken_pipe As ref(Of singleentry),
                   ByVal idle_timeout_ms As Int64,
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input,
               output,
               sense_timeout_ms,
               broken_pipe,
               New pipe(Of T)(),
               idle_timeout_ms,
               result,
               treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal sense_timeout_ms As Int64,
                   ByVal broken_pipe As ref(Of singleentry),
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, sense_timeout_ms, broken_pipe, npos, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal broken_pipe As ref(Of singleentry),
                   ByVal pipe As pipe(Of T),
                   ByVal idle_timeout_ms As Int64,
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input,
               output,
               constants.default_sense_timeout_ms,
               broken_pipe,
               pipe,
               idle_timeout_ms,
               result,
               treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal broken_pipe As ref(Of singleentry),
                   ByVal pipe As pipe(Of T),
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, broken_pipe, pipe, npos, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal broken_pipe As ref(Of singleentry),
                   ByVal idle_timeout_ms As Int64,
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, broken_pipe, New pipe(Of T)(), idle_timeout_ms, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal broken_pipe As ref(Of singleentry),
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, broken_pipe, npos, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal pipe As pipe(Of T),
                   ByVal idle_timeout_ms As Int64,
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, Nothing, pipe, idle_timeout_ms, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal pipe As pipe(Of T),
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, pipe, npos, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   ByVal idle_timeout_ms As Int64,
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, New pipe(Of T)(), idle_timeout_ms, result, treat_no_flow_as_failure)
    End Sub

    Public Sub New(ByVal input As T_receiver(Of T),
                   ByVal output As T_sender(Of T),
                   Optional ByVal result As atomic_int64 = Nothing,
                   Optional ByVal treat_no_flow_as_failure As Boolean = True)
        Me.New(input, output, npos, result, treat_no_flow_as_failure)
    End Sub

    Public Overrides Function [stop]() As Boolean
        Return input_flower.stop()
    End Function

    Protected Overrides Function flow() As event_comb
        Dim ec1 As event_comb = Nothing
        Dim ec2 As event_comb = Nothing
        Return New streamer_event_comb(
            New Func(Of Boolean)() {
                Function() As Boolean
                    Dim in_ec As event_comb = Nothing
                    ec1 = New streamer_event_comb(
                        New Func(Of Boolean)() {
                            Function() As Boolean
                                in_ec = (+input_flower)
                                Return waitfor(in_ec) AndAlso
                                       goto_next()
                            End Function,
                            Function() As Boolean
                                output_flower.stop()
                                Return in_ec.end_result() AndAlso
                                       goto_end()
                            End Function},
                        Sub()
                            output_flower.stop()
                            If Not in_ec Is Nothing Then
                                in_ec.cancel()
                            End If
                        End Sub)
                    Dim out_ec As event_comb = Nothing
                    ec2 = New streamer_event_comb(
                        New Func(Of Boolean)() {
                            Function() As Boolean
                                out_ec = (+output_flower)
                                Return waitfor(out_ec) AndAlso
                                       goto_next()
                            End Function,
                            Function() As Boolean
                                output_stopped.mark_in_use()
                                input_flower.stop()
                                Return out_ec.end_result() AndAlso
                                       goto_end()
                            End Function},
                        Sub()
                            output_stopped.mark_in_use()
                            input_flower.stop()
                            If Not out_ec Is Nothing Then
                                out_ec.cancel()
                            End If
                        End Sub)
                    Return waitfor(ec1, ec2) AndAlso
                           goto_next()
                End Function,
                Function() As Boolean
                    Return ec1.end_result() AndAlso
                           ec2.end_result() AndAlso
                           goto_end()
                End Function},
            Sub()
                output_stopped.mark_in_use()
                input_flower.stop()
                output_flower.stop()
                If Not ec1 Is Nothing Then
                    ec1.cancel()
                End If
                If Not ec2 Is Nothing Then
                    ec2.cancel()
                End If
            End Sub)
    End Function
End Class
