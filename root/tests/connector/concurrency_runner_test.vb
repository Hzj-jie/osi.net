
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.template
Imports osi.root.utt

Public Class concurrency_runner_test
    Inherits [case]

    Public Overrides Function reserved_processors() As Int16
        Return max_int16
    End Function

    Private Shared Function concurrency_case() As Boolean
        If Environment.ProcessorCount() > 2 Then
            Const size As Int32 = 10240
            Dim r As New atomic_int()
            Dim max As New atomic_int()
            Dim a() As Action = Nothing
            ReDim a(size - 1)
            For i As Int32 = 0 To size - 1
                a(i) = Sub()
                           Dim v As Int32 = r.increment()
                           Dim cur As Int32 = max.get()
                           While v > cur
                               Dim prev As Int32 = max.compare_exchange(v, cur)
                               If prev = cur Then
                                   Exit While
                               End If
                               cur = prev
                           End While
                           fake_processor_work(10)
                           assert(r.decrement() >= 0)
                       End Sub
            Next
            concurrency_runner.execute(a)
            ' One thread may be stuck at the for loop in concurrency_runner.
            expectation.more_or_equal(+max, Environment.ProcessorCount() - 1)
        End If
        Return True
    End Function

    Private Shared Function all_executed_case() As Boolean
        Const size As Int32 = 1024
        Dim b As New vector(Of Boolean)(size)
        b.resize(size)
        Dim a() As Action = Nothing
        ReDim a(size - 1)
        For i As Int32 = 0 To size - 1
            Dim j As Int32 = i
            a(i) = Sub()
                       assertion.is_false(b(j))
                       b(j) = True
                   End Sub
        Next
        concurrency_runner.execute(a)
        For i As Int32 = 0 To size - 1
            assertion.is_true(b(i))
        Next
        Return True
    End Function

    Private Shared Function nested_in_concurrency_runner_thread_case() As Boolean
        assertion.is_false(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
        Dim inner_ran As Boolean = False
        concurrency_runner.execute(Sub()
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       concurrency_runner.execute(Sub()
                                                                      assertion.is_true(
                                                                          concurrency_runner(Of _NPOS).
                                                                              in_concurrency_runner_thread())
                                                                      inner_ran = True
                                                                  End Sub)
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                   End Sub)
        assertion.is_true(inner_ran)
        assertion.is_false(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())

        Dim outer_count As New atomic_int()
        Dim inner_count As New atomic_int()
        concurrency_runner.execute(Sub()
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       concurrency_runner.execute(Sub()
                                                                      assertion.is_true(
                                                                          concurrency_runner(Of _NPOS).
                                                                              in_concurrency_runner_thread())
                                                                      inner_count.increment()
                                                                  End Sub,
                                                                  Sub()
                                                                      assertion.is_true(
                                                                          concurrency_runner(Of _NPOS).
                                                                              in_concurrency_runner_thread())
                                                                      inner_count.increment()
                                                                  End Sub)
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       outer_count.increment()
                                   End Sub,
                                   Sub()
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       outer_count.increment()
                                   End Sub)
        assertion.equal(+outer_count, 2)
        assertion.equal(+inner_count, 2)
        assertion.is_false(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
        Return True
    End Function

    Private Shared Function exception_restores_in_concurrency_runner_thread_case() As Boolean
        assertion.is_false(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
        concurrency_runner.execute(Sub()
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       Throw New InvalidOperationException("expected concurrency_runner test exception")
                                   End Sub)
        assertion.is_false(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())

        Dim sibling_ran As New atomic_int()
        concurrency_runner.execute(Sub()
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       Throw New InvalidOperationException("expected concurrency_runner test exception")
                                   End Sub,
                                   Sub()
                                       assertion.is_true(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
                                       sibling_ran.increment()
                                   End Sub)
        assertion.equal(+sibling_ran, 1)
        assertion.is_false(concurrency_runner(Of _NPOS).in_concurrency_runner_thread())
        Return True
    End Function

    Public Overrides Function run() As Boolean
        assertion.equal(reserved_processors(), max_int16)
        Return all_executed_case() AndAlso
               concurrency_case() AndAlso
               nested_in_concurrency_runner_thread_case() AndAlso
               exception_restores_in_concurrency_runner_thread_case()
    End Function
End Class
