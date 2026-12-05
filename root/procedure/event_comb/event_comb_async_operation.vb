
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utils
Imports error_type = osi.root.constants.error_type

Public Class event_comb_async_operation
    Inherits event_comb

    Private Shared ReadOnly UNFINISHED_IASYNCRESULT As Int64 = counter.register_counter("UNFINISHED_IASYNCRESULT")
    Private end_suc As Boolean = False

    Private Shared Shadows Function current() As event_comb_async_operation
        Dim o As event_comb_async_operation = DirectCast(event_comb.current(), event_comb_async_operation)
        assert(Not o Is Nothing)
        Return o
    End Function

    <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)>
    Private Sub New(ByVal begin As Func(Of AsyncCallback, IAsyncResult),
                    ByVal [end] As Action(Of IAsyncResult),
                    ByVal original_end As [Delegate],
                    Optional ByVal on_success As Action = Nothing)
        MyBase.New(New Func(Of Boolean)() _
                   {Function() As Boolean
                        Dim w As Action = wait()
                        'if the void from wait()'s return has been called before goto_next(),
                        'the goto_next() will not take effect
                        'but the new change in event_comb.private_waitfor makes it safe
                        assert(Not begin Is Nothing)
                        Dim c As event_comb_async_operation = current()
                        Dim decreased As New ref(Of singleentry)()
                        counter.increase(UNFINISHED_IASYNCRESULT)
                        Try
                            begin(Sub(a As IAsyncResult)
                                      Try
                                          [end](a)
                                          c.end_suc = True
                                      Catch ex As Exception
                                          If event_comb_trace Then
                                              raise_error(error_type.warning,
                                                          "failed to end ",
                                                          original_end.method_identity(),
                                                          ", callstack, ",
                                                          c.callstack(),
                                                          ", ex ",
                                                          ex.Message)
                                          End If
                                          c.end_suc = False
                                      Finally
                                          If decreased.mark_in_use() Then
                                              counter.decrease(UNFINISHED_IASYNCRESULT)
                                          End If
                                          w()
                                      End Try
                                  End Sub)
                        Catch ex As Exception
                            If decreased.mark_in_use() Then
                                counter.decrease(UNFINISHED_IASYNCRESULT)
                            End If
                            If event_comb_trace Then
                                raise_error(error_type.warning,
                                            "failed to begin ",
                                            begin.method_identity(),
                                            ", callstack, ",
                                            c.callstack(),
                                            ", ex ",
                                            ex.Message)
                            End If
                            Return False
                        End Try
                        Return goto_next()
                    End Function,
                    Function() As Boolean
                        If Not current().end_suc Then
                            Return False
                        End If
                        If Not on_success Is Nothing Then
                            on_success()
                        End If
                        Return goto_end()
                    End Function})
    End Sub

    <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)> _
    Public Sub New(ByVal begin As Func(Of AsyncCallback, IAsyncResult),
                   ByVal [end] As Action(Of IAsyncResult))
        Me.New(begin,
               Sub(ar As IAsyncResult)
                   assert(Not [end] Is Nothing)
                   [end](ar)
               End Sub,
               [end])
    End Sub

    <Runtime.CompilerServices.MethodImpl(Runtime.CompilerServices.MethodImplOptions.NoInlining)>
    Public Shared Function ctor(Of T)(ByVal begin As Func(Of AsyncCallback, IAsyncResult),
                                      ByVal [end] As Func(Of IAsyncResult, T),
                                      Optional ByVal result As ref(Of T) = Nothing) As event_comb
        If use_promise_for_event_comb_async_operation Then
            Return event_comb.from(promise.[New](begin, [end]), result)
        Else
            Dim r As T = Nothing
            Return New event_comb_async_operation(begin,
                                                  Sub(ar As IAsyncResult)
                                                      assert(Not [end] Is Nothing)
                                                      r = [end](ar)
                                                  End Sub,
                                                  [end],
                                                  Sub()
                                                      eva(result, r)
                                                  End Sub)
        End If
    End Function
End Class
