
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.procedure
Imports osi.root.constants
Imports osi.service.streamer

Public Class pipe_test
    Inherits [case]

    Private Shared Function basic_case() As Boolean
        Const default_value As Int32 = 100
        Dim q As New pipe(Of Int32)(1, 1000, False)
        assertion.is_true(async_sync(q.push(default_value)))
        assertion.equal(q.size(), uint32_1)
        assertion.is_false(async_sync(q.push(default_value)))
        assertion.equal(q.size(), uint32_1)
        assertion.is_false(async_sync(q.push(default_value)))
        assertion.equal(q.size(), uint32_1)
        Dim p As New ref(Of Int32)()
        assertion.is_true(async_sync(q.pop(p)))
        assertion.equal(+p, default_value)
        assertion.equal(q.size(), uint32_0)
        assertion.is_false(async_sync(q.pop(Nothing)))
        assertion.equal(q.size(), uint32_0)
        assertion.is_false(async_sync(q.pop(Nothing)))
        assertion.equal(q.size(), uint32_0)
        Return True
    End Function

    Private Shared Function basic_case2() As Boolean
        Dim v() As Int32 = Nothing
        v = rnd_ints(rnd_int(1024, 2048))
        Dim q As New pipe(Of Int32)(array_size(v), 0, False)
        For i As Int32 = 0 To array_size(v) - 1
            assertion.is_true(q.sync_push(v(i)))
        Next
        For i As Int32 = 0 To array_size(v) - 1
            Dim o As Int32 = 0
            assertion.is_true(q.sync_pop(o))
            assertion.equal(o, v(i))
        Next
        Return True
    End Function

    Private Shared Function multi_procedure_case() As Boolean
        Const default_timeout_ms As Int64 = 1000
        Const default_value As Int32 = 100
        Dim q As New pipe(Of Int32)(1, npos, True)
        assertion.is_true(async_sync(q.push(default_value)))
        assert_begin(New event_comb(Function() As Boolean
                                        Return waitfor(default_timeout_ms) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        Return assertion.is_true(begin(q.pop(Nothing))) AndAlso
                                               goto_end()
                                    End Function))
        Using assertion.timelimited_operation(default_timeout_ms, default_timeout_ms * 2)
            assertion.is_true(async_sync(q.push(default_value)))
        End Using
        assertion.equal(q.size(), uint32_1)
        Dim p As New ref(Of Int32)()
        assertion.is_true(async_sync(q.pop(p)))
        assertion.equal(+p, default_value)
        assert_begin(New event_comb(Function() As Boolean
                                        Return waitfor(default_timeout_ms) AndAlso
                                               goto_next()
                                    End Function,
                                    Function() As Boolean
                                        Return assertion.is_true(begin(q.push(default_value))) AndAlso
                                               goto_end()
                                    End Function))
        Using assertion.timelimited_operation(default_timeout_ms, default_timeout_ms * 2)
            assertion.is_true(async_sync(q.pop(Nothing)))
        End Using
        Return True
    End Function

    Private Shared Function unlimited_without_punishment_can_cancel_and_timeout() As Boolean
        Dim empty_pipe As New pipe(Of Int32)(1, npos, False)
        Dim r As New ref(Of Int32)()
        Using assertion.timelimited_operation(0, 2000)
            Dim pop_ec As event_comb = empty_pipe.pop(r)
            assert_begin(pop_ec)
            sleep(10)
            pop_ec.cancel()
            If assertion.is_true(sleep_wait_until(Function() pop_ec.end(), 1, 1500)) Then
                assertion.is_false(pop_ec.end_result())
            End If
            assertion.is_false(async_sync(empty_pipe.pop(r), 50))
        End Using

        Dim full_pipe As New pipe(Of Int32)(1, npos, False)
        assertion.is_true(full_pipe.sync_push(42))
        Using assertion.timelimited_operation(0, 2000)
            Dim push_ec As event_comb = full_pipe.push(43)
            assert_begin(push_ec)
            sleep(10)
            push_ec.cancel()
            If assertion.is_true(sleep_wait_until(Function() push_ec.end(), 1, 1500)) Then
                assertion.is_false(push_ec.end_result())
            End If
            assertion.is_false(async_sync(full_pipe.push(43), 50))
        End Using
        Return True
    End Function

    Private Shared Function punishment_wait_wakes_promptly_on_stopped() As Boolean
        For Each retries As Int32 In {npos, 1000}
            Dim q As New pipe(Of Int32)(1, retries, True)
            assertion.is_true(q.sync_push(1))
            Dim stopped As New ref(Of singleentry)()
            Dim push_ec As event_comb = q.push(2, stopped)
            assert_begin(push_ec)
            sleep(50)
            Using assertion.timelimited_operation(0, 500)
                stopped.mark_in_use()
                If assertion.is_true(sleep_wait_until(Function() push_ec.end(), 1, 400)) Then
                    assertion.is_false(push_ec.end_result())
                End If
            End Using
        Next
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return basic_case() AndAlso
               basic_case2() AndAlso
               multi_procedure_case() AndAlso
               unlimited_without_punishment_can_cancel_and_timeout() AndAlso
               punishment_wait_wakes_promptly_on_stopped()
    End Function
End Class
