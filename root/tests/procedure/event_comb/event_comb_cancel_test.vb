
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root
Imports osi.root.connector
Imports osi.root.procedure
Imports osi.root.utt

Public NotInheritable Class event_comb_cancel_test
    Inherits multi_procedure_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New event_comb_cancel_case, 1024), Environment.ProcessorCount() << 2)
    End Sub

    Private NotInheritable Class event_comb_cancel_case
        Inherits utt.event_comb_case

        Private Shared Function dummy_event_comb() As event_comb
            Return New event_comb(Function() As Boolean
                                      fake_processor_work(rnd_int(-1, 3))
                                      Return waitfor(rnd_int(0, 10))
                                  End Function)
        End Function

        Private Shared Function cancel_event_comb(ByVal ec As event_comb) As event_comb
            assert(Not ec Is Nothing)
            Return New event_comb(Function() As Boolean
                                      Return waitfor(Function() Not ec.not_started()) AndAlso
                                             waitfor(rnd_int(0, 20)) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      assertion.is_true(ec.working())
                                      ec.cancel()
                                      assertion.is_true(ec.ending() OrElse ec.end())
                                      assertion.is_false(ec.working())
                                      assertion.is_false(ec.end_result())
                                      If rnd_bool() Then
                                          Return waitfor(Function() ec.end()) AndAlso
                                                 goto_next()
                                      Else
                                          Return goto_end()
                                      End If
                                  End Function,
                                  Function() As Boolean
                                      assertion.is_true(ec.end())
                                      ec.cancel()
                                      assertion.is_false(ec.ending())
                                      assertion.is_true(ec.end())
                                      assertion.is_false(ec.working())
                                      assertion.is_false(ec.end_result())
                                      Return goto_end()
                                  End Function)
        End Function

        Public Overrides Function create() As event_comb
            Dim cec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      Dim ec As event_comb = dummy_event_comb()
                                      assert_begin(ec)
                                      cec = cancel_event_comb(ec)
                                      Return waitfor(cec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      Return cec.end_result() AndAlso
                                             goto_end()
                                  End Function)
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class event_comb_async_operation_cancel_test
    <attributes.test>
    Private Shared Sub cancel_during_end_callback_preserves_caller_result_sentinel()
        Using end_entered As New ManualResetEvent(False),
              allow_end As New ManualResetEvent(False),
              end_exited As New ManualResetEvent(False)
            Dim out_ref As New ref(Of Int32)(123)
            Dim ec As event_comb = event_comb_async_operation.ctor(
                Function(ByVal ac As AsyncCallback) As IAsyncResult
                    managed_thread_pool.push(Sub() ac(Nothing))
                    Return Nothing
                End Function,
                Function(ByVal ar As IAsyncResult) As Int32
                    Try
                        end_entered.Set()
                        allow_end.WaitOne(5000)
                        Return 999
                    Finally
                        end_exited.Set()
                    End Try
                End Function,
                out_ref)
            Try
                assert_begin(ec)
                assertion.is_true(end_entered.WaitOne(5000))
                ec.cancel()
                assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 5000))
                assertion.is_false(ec.end_result())
            Finally
                allow_end.Set()
                assertion.is_true(end_exited.WaitOne(5000))
                sleep(20)
            End Try
            assertion.equal(+out_ref, 123)
        End Using

        Dim ok_ref As New ref(Of Int32)(123)
        assertion.is_true(async_sync(event_comb_async_operation.ctor(
            Function(ByVal ac As AsyncCallback) As IAsyncResult
                managed_thread_pool.push(Sub() ac(Nothing))
                Return Nothing
            End Function,
            Function(ByVal ar As IAsyncResult) As Int32
                Return 456
            End Function,
            ok_ref)))
        assertion.equal(+ok_ref, 456)

        assertion.is_true(async_sync(event_comb_async_operation.ctor(
            Function(ByVal ac As AsyncCallback) As IAsyncResult
                managed_thread_pool.push(Sub() ac(Nothing))
                Return Nothing
            End Function,
            Function(ByVal ar As IAsyncResult) As Int32
                Return 789
            End Function,
            Nothing)))
    End Sub

    Private Sub New()
    End Sub
End Class
