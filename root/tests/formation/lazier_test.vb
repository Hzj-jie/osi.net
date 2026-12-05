
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class lazier_test
    Private NotInheritable Class payload
        Public ReadOnly a As Int32
        Public ReadOnly b As String
        Public ReadOnly c As Int64

        Public Sub New(ByVal a As Int32, ByVal b As String, ByVal c As Int64)
            Me.a = a
            Me.b = b
            Me.c = c
        End Sub
    End Class

    <test>
    Private Shared Sub value_of_and_single_evaluation_and_casts()
        Dim v As lazier(Of Int32) = lazier.value_of(42)
        assertion.equal(+v, 42)
        Dim casted_v As Int32 = v
        assertion.equal(casted_v, 42)
        assertion.equal(v.ToString(), "42")

        Dim calls As Int32 = 0
        Dim f As Func(Of String) = Function() As String
                                       calls += 1
                                       Return "hello"
                                   End Function
        Dim l As lazier(Of String) = f
        assertion.equal(calls, 0)
        assertion.equal(+l, "hello")
        assertion.equal(calls, 1)
        Dim s As String = l
        assertion.equal(s, "hello")
        assertion.equal(l.ToString(), "hello")
        assertion.equal(calls, 1)
    End Sub

    <test>
    Private Shared Sub map_is_lazy_and_cached()
        Dim src_calls As Int32 = 0
        Dim map_calls As Int32 = 0
        Dim src As lazier(Of Int32) = lazier.of(Function() As Int32
                                                    src_calls += 1
                                                    Return 21
                                                End Function)
        Dim mapped As lazier(Of Int32) = src.map(Function(ByVal x As Int32) As Int32
                                                     map_calls += 1
                                                     Return x * 2
                                                 End Function)
        assertion.equal(src_calls, 0)
        assertion.equal(map_calls, 0)
        assertion.equal(+mapped, 42)
        assertion.equal(src_calls, 1)
        assertion.equal(map_calls, 1)
        assertion.equal(+mapped, 42)
        assertion.equal(+src, 21)
        assertion.equal(src_calls, 1)
        assertion.equal(map_calls, 1)
    End Sub

    <test>
    Private Shared Sub retries_after_throwing_initializer()
        Dim calls As Int32 = 0
        Dim l As lazier(Of Int32) = lazier.of(Function() As Int32
                                                  calls += 1
                                                  If calls = 1 Then
                                                      Throw New InvalidOperationException("boom")
                                                  End If
                                                  Return 99
                                              End Function)
        Dim threw As Boolean = False
        Try
            Dim ignored As Int32 = +l
        Catch ex As InvalidOperationException
            threw = True
        End Try
        assertion.is_true(threw)
        assertion.equal(calls, 1)
        assertion.equal(+l, 99)
        assertion.equal(calls, 2)
        assertion.equal(+l, 99)
        assertion.equal(calls, 2)
    End Sub

    <test>
    Private Shared Sub concurrent_reads_initialize_once_and_observe_full_payload()
        Const thread_count As Int32 = 8
        For round As Int32 = 0 To 31
            Dim r As Int32 = round
            Dim calls As Int32 = 0
            Dim l As lazier(Of payload) = lazier.of(
                Function() As payload
                    Interlocked.Increment(calls)
                    Thread.SpinWait(200)
                    Return New payload(r + 1, "p-" + Convert.ToString(r), CLng(r) * 1000L + 7L)
                End Function)
            Dim observed(thread_count - 1) As payload
            Dim threads(thread_count - 1) As Thread
            Using gate As New ManualResetEvent(False)
                Using ready As New CountdownEvent(thread_count)
                    For i As Int32 = 0 To thread_count - 1
                        Dim idx As Int32 = i
                        threads(idx) = New Thread(Sub()
                                                      ready.Signal()
                                                      gate.WaitOne()
                                                      observed(idx) = +l
                                                  End Sub)
                        threads(idx).Start()
                    Next
                    assertion.is_true(ready.Wait(10000))
                    gate.Set()
                    For i As Int32 = 0 To thread_count - 1
                        assertion.is_true(threads(i).Join(10000))
                    Next
                End Using
            End Using
            assertion.equal(calls, 1)
            Dim first As payload = observed(0)
            If assertion.is_not_null(first) Then
                assertion.equal(first.a, round + 1)
                assertion.equal(first.b, "p-" + Convert.ToString(round))
                assertion.equal(first.c, CLng(round) * 1000L + 7L)
                For i As Int32 = 1 To thread_count - 1
                    assertion.reference_equal(observed(i), first)
                Next
            End If
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
