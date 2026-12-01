
Imports System.Threading
Imports osi.root.lock
Imports osi.root.utt

Public Class exclusive_container_test
    Inherits chained_case_wrapper

    Public Const thread_count As UInt32 = 8
    Public Const repeat_count As UInt32 = 1024

    Public Sub New()
        MyBase.New(rinne(multithreading(repeat(New create_case(), repeat_count), thread_count), 1024),
                   rinne(multithreading(repeat(New clear_case(), 16), thread_count), 4 * 1024))
    End Sub

    Private Class fake_class
        Private i As Int32

        Public Sub New()
            i = 0
        End Sub

        Public Function ref_count() As Int32
            Return atomic.read(i)
        End Function

        Public Sub ref()
            Interlocked.Increment(i)
        End Sub
    End Class

    Private Class create_case
        Inherits [case]

        Private ReadOnly ec As exclusive_container(Of fake_class)
        Private create_suc As Int32

        Public Sub New()
            MyBase.New()
            ec = New exclusive_container(Of fake_class)()
        End Sub

        Public Overrides Function prepare() As Boolean
            If MyBase.prepare() Then
                ec.clear()
                create_suc = 0
                Return True
            Else
                Return False
            End If
        End Function

        Public Overrides Function run() As Boolean
            If ec.create(Of fake_class)() Then
                assertion.equal(Interlocked.Increment(create_suc), 1)
            End If
            If assertion.is_true(ec.has_value()) Then
                ec.get().ref()
            End If
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            If MyBase.finish() Then
                assertion.equal(create_suc, 1)
                If assertion.is_true(ec.has_value()) Then
                    assertion.equal(ec.get().ref_count(), CInt(thread_count * repeat_count))
                End If
                Return True
            Else
                Return False
            End If
        End Function
    End Class

    Private Class clear_case
        Inherits [case]

        Private ReadOnly ec As exclusive_container(Of fake_class)
        Private clear_suc As Int32

        Public Sub New()
            MyBase.New()
            ec = New exclusive_container(Of fake_class)()
        End Sub

        Public Overrides Function prepare() As Boolean
            If MyBase.prepare() Then
                ec.create(Of fake_class)()
                clear_suc = 0
                Return True
            Else
                Return False
            End If
        End Function

        Public Overrides Function run() As Boolean
            If ec.clear() Then
                assertion.equal(Interlocked.Increment(clear_suc), 1)
            End If
            assertion.is_false(ec.has_value())
            Return True
        End Function

        Public Overrides Function finish() As Boolean
            If MyBase.finish() Then
                assertion.equal(clear_suc, 1)
                assertion.is_false(ec.has_value())
                Return True
            Else
                Return False
            End If
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class exclusive_container_concurrent_test
    Private NotInheritable Class box
        Public count As Int32
    End Class

    <attributes.test>
    Private Shared Sub atomic_read_visibility_between_create_get_and_clear()
        Dim ec As New exclusive_container(Of box)()
        assertion.is_false(ec.has_value())
        assertion.is_false(ec.clear())
        assertion.is_true(assertion.death(Sub()
                                              Dim unused As box = ec.get()
                                              GC.KeepAlive(unused)
                                          End Sub))

        Const rounds As Int32 = 64
        Const readers As Int32 = 4
        For r As Int32 = 0 To rounds - 1
            Using seen_value As New CountdownEvent(readers),
                  seen_clear As New CountdownEvent(readers)
                Dim threads(readers - 1) As Thread
                For i As Int32 = 0 To readers - 1
                    threads(i) = New Thread(Sub()
                                                While Not ec.has_value()
                                                    Thread.Yield()
                                                End While
                                                Dim b As box = ec.get()
                                                If assertion.is_not_null(b) Then
                                                    Interlocked.Increment(b.count)
                                                End If
                                                seen_value.Signal()
                                                While ec.has_value()
                                                    Thread.Yield()
                                                End While
                                                seen_clear.Signal()
                                            End Sub)
                    threads(i).Start()
                Next

                assertion.is_true(ec.create(Of box)())
                assertion.is_false(ec.create(Of box)())
                assertion.is_true(seen_value.Wait(5000))
                assertion.equal(atomic.read(ec.get().count), readers)
                assertion.is_true(ec.clear())
                assertion.is_false(ec.clear())
                assertion.is_true(seen_clear.Wait(5000))
                For i As Int32 = 0 To readers - 1
                    threads(i).Join()
                Next
            End Using
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
