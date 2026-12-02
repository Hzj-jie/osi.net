
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt

Public NotInheritable Class collectionless_test
    Inherits multithreading_case_wrapper

    Private Const size As UInt32 = 1024 * 32
    Private Const thread_count As UInt32 = 64

    Public Sub New()
        MyBase.New(repeat(New collectionless_case(), size), thread_count)
    End Sub

    Private NotInheritable Class collectionless_case
        Inherits [case]

        Private ReadOnly c As New collectionless(Of UInt32)()

        Public Overrides Function run() As Boolean
            Dim r As UInt32 = rnd_uint()
            Dim p As UInt32 = c.emplace(r)
            assertion.is_false(c.empty())
            assertion.equal(c(p), r)
            If rnd_bool() Then
                c.erase(p)
                c.empty()
            Else
                assertion.is_false(c.empty())
            End If
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            assertion.less_or_equal(c.free_pool_size(), thread_count)
            assertion.less_or_equal(c.pool_size(), size * thread_count / 2 * 1.1)
            c.clear()
            Return MyBase.finish()
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class collectionless_exception_safety_test
    <attributes.test>
    Private Shared Sub lock_released_when_inner_call_throws()
        Dim c As New collectionless(Of UInt32)()
        Dim p As UInt32 = c.emplace(42UI)
        assertion.equal(c.size(), 1UI)
        assertion.equal(c(p), 42UI)

        Using failed_done As New ManualResetEventSlim(False),
              allow_exit As New ManualResetEventSlim(False)
            Dim t As New Thread(Sub()
                                    assertion.is_true(assertion.death(Sub()
                                                                          c.erase(999999UI)
                                                                      End Sub))
                                    assertion.is_true(assertion.death(Sub()
                                                                          Dim unused As UInt32 = c(999999UI)
                                                                          GC.KeepAlive(unused)
                                                                      End Sub))
                                    failed_done.Set()
                                    allow_exit.Wait()
                                End Sub)
            t.Start()
            assertion.is_true(failed_done.Wait(5000))

            Dim caller_done As Boolean = False
            Dim caller As New Thread(Sub()
                                         Dim p2 As UInt32 = c.emplace(99UI)
                                         assertion.equal(c.size(), 2UI)
                                         assertion.equal(c(p2), 99UI)
                                         c.clear()
                                         assertion.equal(c.size(), 0UI)
                                         caller_done = True
                                     End Sub)
            caller.Start()
            assertion.is_true(caller.Join(5000))
            assertion.is_true(caller_done)

            allow_exit.Set()
            t.Join()
        End Using
    End Sub

    <attributes.test>
    Private Shared Sub optional_handles_null_value_erased_and_out_of_range()
        Dim fl As New free_list(Of String)()
        Dim fl_null As UInt32 = fl.emplace(Nothing)
        Dim fl_val As UInt32 = fl.emplace("hello")
        assertion.is_true(fl.has(fl_null))
        assertion.is_true(fl.optional(fl_null).empty())
        assertion.is_false(fl.optional(fl_val).empty())
        assertion.equal(fl.optional(fl_val).or_assert(), "hello")
        fl.erase(fl_val)
        assertion.is_true(fl.optional(fl_val).empty())
        assertion.is_true(fl.optional(999UI).empty())

        Dim cl As New collectionless(Of String)()
        Dim cl_null As UInt32 = cl.emplace(Nothing)
        Dim cl_val As UInt32 = cl.emplace("world")
        assertion.is_true(cl.optional(cl_null).empty())
        assertion.is_false(cl.optional(cl_val).empty())
        assertion.equal(cl.optional(cl_val).or_assert(), "world")
        cl.erase(cl_val)
        assertion.is_true(cl.optional(cl_val).empty())
        assertion.is_true(cl.optional(999UI).empty())
    End Sub

    Private Sub New()
    End Sub
End Class
