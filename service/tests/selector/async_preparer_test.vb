
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.event
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.selector

Public Class async_preparer_test
    Inherits rinne_case_wrapper

    Private Const procedure_count As Int16 = 32

    Public Sub New()
        MyBase.New(multi_procedure(New async_preparer_case(), procedure_count), 65536)
    End Sub

    Public Overrides Function reserved_processors() As Int16
        Return procedure_count
    End Function

    Private Class async_preparer_case
        Inherits event_comb_case

        Private l As async_preparer(Of String)
        Private lock As slimlock.monitorlock
        Private f As String

        Public Overrides Function prepare() As Boolean
            l = New async_preparer(Of String)(Function(r As ref(Of String)) As event_comb
                                                  Return sync_async(Sub()
                                                                        eva(r, guid_str())
                                                                    End Sub)
                                              End Function)
            f = Nothing
            Return MyBase.prepare()
        End Function

        Public Overrides Function create() As event_comb
            assert(Not l Is Nothing)
            Dim s As ref(Of String) = Nothing
            Dim ec As event_comb = Nothing
            Return New event_comb(Function() As Boolean
                                      s = New ref(Of String)()
                                      ec = l.get(s)
                                      Return waitfor(ec) AndAlso
                                             goto_next()
                                  End Function,
                                  Function() As Boolean
                                      assertion.is_true(ec.end_result())
                                      assertion.is_not_null(+s)
                                      lock.locked(Sub()
                                                      If f Is Nothing Then
                                                          f = +s
                                                      End If
                                                  End Sub)
                                      assertion.equal(+s, f)
                                      Return goto_end()
                                  End Function)
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class async_preparer_publication_test
    Private NotInheritable Class payload
        Public a As Int32
        Public b As Int32
        Public c As Int32

        Public Sub New(ByVal base_value As Int32)
            a = base_value
            b = base_value + 1
            c = base_value + 2
        End Sub
    End Class

    <attributes.test>
    Private Shared Sub concurrent_fast_path_publication_observes_initialized_payload()
        For iter As Int32 = 1 To 200
            Dim expected As Int32 = iter
            Dim l As New async_preparer(Of payload)(
                Function(ByVal r As ref(Of payload)) As event_comb
                    Return sync_async(Sub()
                                          eva(r, New payload(expected))
                                      End Sub)
                End Function)
            Dim go As New ManualResetEvent(False)
            Dim threads(3) As Thread
            For t As Int32 = 0 To threads.Length - 1
                threads(t) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            Dim p As payload = Nothing
                                            While Not l.get(p)
                                                sleep(0)
                                            End While
                                            assertion.is_not_null(p)
                                            assertion.equal(p.a, expected)
                                            assertion.equal(p.b, expected + 1)
                                            assertion.equal(p.c, expected + 2)
                                        End Sub)
                threads(t).Start()
            Next
            assert(go.Set())
            For t As Int32 = 0 To threads.Length - 1
                threads(t).Join()
            Next
            go.Close()
        Next
    End Sub

    <attributes.test>
    Private Shared Sub null_or_unwaitable_preparer_fails_without_deadlocking()
        Using assertion.timelimited_operation(0, 10000)
            Dim p_null As New async_preparer(Of String)(
                Function(ByVal p As ref(Of String)) As event_comb
                    Return Nothing
                End Function)
            p_null.wait_until_initialized()
            assertion.equal(p_null.alive(), ternary.false)
            Dim r As New ref(Of String)()
            assertion.is_false(async_sync(p_null.get(r)))
            Dim v As String = Nothing
            assertion.is_false(p_null.get(v))

            Dim ended As New event_comb(Function() As Boolean
                                            Return goto_end()
                                        End Function)
            assertion.is_true(async_sync(ended))
            Dim p_ended As New async_preparer(Of String)(
                Function(ByVal p As ref(Of String)) As event_comb
                    Return ended
                End Function)
            p_ended.wait_until_initialized()
            assertion.equal(p_ended.alive(), ternary.false)
            assertion.is_false(async_sync(p_ended.get(r)))
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub throwing_preparer_fails_without_deadlocking()
        Using assertion.timelimited_operation(0, 5000)
            Dim p As New async_preparer(Of String)(
                Function(ByVal r As ref(Of String)) As event_comb
                    Throw New InvalidOperationException("injected_async_preparer_error")
                End Function)
            assertion.is_true(p.initialized_wait_handle().WaitOne(2000))
            p.wait_until_initialized()
            assertion.equal(p.alive(), ternary.false)
            Dim out_ref As New ref(Of String)("sentinel")
            assertion.is_false(async_sync(p.get(out_ref)))
            assertion.equal(+out_ref, "sentinel")
            Dim v As String = "keep"
            assertion.is_false(p.get(v))
            assertion.equal(v, "keep")
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class

<attributes.test>
Public NotInheritable Class async_getter_downgrader_cancel_test
    Private NotInheritable Class stub_async_getter
        Implements async_getter(Of String)

        Public started As signal_event
        Public gate As signal_event
        Public done As signal_event
        Public wrap_nested As Boolean
        Public fail_op As Boolean
        Public value As String = "ok"
        Public ReadOnly inner_ec As New ref(Of event_comb)()

        Public Function alive() As ternary Implements async_getter(Of String).alive
            Return ternary.unknown
        End Function

        Public Function [get](ByRef r As String) As Boolean Implements async_getter(Of String).get
            Return False
        End Function

        Public Function [get](ByVal r As ref(Of String)) As event_comb Implements async_getter(Of String).get
            Dim s As signal_event = started
            Dim g As signal_event = gate
            Dim d As signal_event = done
            Dim should_fail As Boolean = fail_op
            Dim v As String = value
            Dim leaf As New event_comb(Function() As Boolean
                                           If Not s Is Nothing Then
                                               s.mark()
                                           End If
                                           If Not g Is Nothing Then
                                               Return waitfor(g) AndAlso goto_next()
                                           End If
                                           Return goto_next()
                                       End Function,
                                       Function() As Boolean
                                           eva(r, v)
                                           If Not d Is Nothing Then
                                               d.mark()
                                           End If
                                           Return Not should_fail AndAlso goto_end()
                                       End Function)
            inner_ec.set(leaf)
            If wrap_nested Then
                Return New event_comb(Function() As Boolean
                                          Return waitfor(leaf) AndAlso goto_next()
                                      End Function,
                                      Function() As Boolean
                                          Return leaf.end_result() AndAlso goto_end()
                                      End Function)
            End If
            Return leaf
        End Function

        Public Function initialized_wait_handle() As WaitHandle Implements async_getter(Of String).initialized_wait_handle
            Return Nothing
        End Function
    End Class

    <attributes.test>
    Private Shared Sub get_forwards_cancel_and_timeout_and_preserves_sentinel()
        Dim inner As New stub_async_getter()
        Dim dg As New async_getter_downgrader(Of Object, String)(inner)
        Dim sentinel As New Object()

        ' Direct inner event_comb cancels promptly on cancel() and timeout().
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim s As New signal_event()
            Dim g As New signal_event()
            inner.started = s
            inner.gate = g
            inner.done = Nothing
            inner.wrap_nested = False
            inner.fail_op = False
            inner.value = "late"
            inner.inner_ec.clear()
            Dim out_ref As New ref(Of Object)(sentinel)
            Dim ec As event_comb = dg.get(out_ref)
            Try
                assert_begin(ec)
                assertion.is_true(s.wait(2000))
                assertion.is_true(sleep_wait_until(Function() (+inner.inner_ec).pending(), 1, 2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
                If assertion.is_true(sleep_wait_until(Function() (+inner.inner_ec).end(), 1, 2000)) Then
                    assertion.is_false((+inner.inner_ec).end_result())
                End If
                assertion.reference_equal(+out_ref, sentinel)
            Finally
                g.mark()
                If Not (+inner.inner_ec) Is Nothing Then
                    sleep_wait_until(Function() (+inner.inner_ec).end(), 1, 2000)
                End If
            End Try
        Next

        ' Uncancellable nested inner completing late still preserves caller sentinel.
        For Each use_timeout As Boolean In New Boolean() {False, True}
            Dim s As New signal_event()
            Dim g As New signal_event()
            Dim d As New signal_event()
            inner.started = s
            inner.gate = g
            inner.done = d
            inner.wrap_nested = True
            inner.fail_op = False
            inner.value = "late_nested"
            inner.inner_ec.clear()
            Dim out_ref As New ref(Of Object)(sentinel)
            Dim ec As event_comb = dg.get(out_ref)
            Try
                assert_begin(ec)
                assertion.is_true(s.wait(2000))
                If use_timeout Then
                    ec.cancellation_control.timeout(30)
                Else
                    ec.cancel()
                End If
                If assertion.is_true(sleep_wait_until(Function() ec.end(), 1, 2000)) Then
                    assertion.is_false(ec.end_result())
                End If
            Finally
                g.mark()
                assertion.is_true(d.wait(5000))
                sleep(20)
            End Try
            assertion.reference_equal(+out_ref, sentinel)
        Next

        ' Failing inner that mutates its ref preserves caller sentinel.
        inner.started = Nothing
        inner.gate = Nothing
        inner.done = Nothing
        inner.wrap_nested = False
        inner.fail_op = True
        inner.value = "failed_val"
        Dim fail_ref As New ref(Of Object)(sentinel)
        assertion.is_false(async_sync(dg.get(fail_ref)))
        assertion.reference_equal(+fail_ref, sentinel)

        ' Succeeding inner commits value.
        inner.fail_op = False
        inner.value = "committed"
        Dim ok_ref As New ref(Of Object)(sentinel)
        assertion.is_true(async_sync(dg.get(ok_ref)))
        assertion.equal(CStr(+ok_ref), "committed")

        sleep_wait_until(Function() queue_runner.size() <= uint32_1, 10, 2000)
    End Sub

    Private Sub New()
    End Sub
End Class
