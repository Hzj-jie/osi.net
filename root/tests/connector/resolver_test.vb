
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Threading
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class resolver_test
    Private Shared ReadOnly multiple_thread_resolver As thread_safe_resolver(Of Object)
    Private Shared ReadOnly multiple_thread_resolver_object As Object

    Shared Sub New()
        Dim resolved As Boolean = False
        multiple_thread_resolver_object = New Object()
        multiple_thread_resolver = New thread_safe_resolver(Of Object)()
        multiple_thread_resolver.register(Function() As Object
                                              assertion.is_false(resolved)
                                              resolved = True
                                              Return multiple_thread_resolver_object
                                          End Function)
    End Sub

    <test>
    Private Shared Sub single_thread_case()
        Dim r As New resolver(Of Object)()

        Dim i As New Object()
        r.register(i)

        Dim o As Object = Nothing
        assertion.is_true(r.resolve(o))
        assertion.reference_equal(i, o)

        i = New Object()
        assertion.not_reference_equal(i, o)
        r.register(i)

        assertion.is_true(r.resolve(o))
        assertion.reference_equal(i, o)

        i = New Object()
        assertion.not_reference_equal(i, o)
        r.register(Function() As Object
                       Return i
                   End Function)
        assertion.is_true(r.resolve(o))
        assertion.reference_equal(i, o)
    End Sub

    <test>
    Private Shared Sub unregistered_case()
        Dim r As New resolver(Of Object)()

        assertion.is_false(r.resolve(Nothing))
    End Sub

    <test>
    Private Shared Sub should_cache_result()
        Dim r As New resolver(Of Object)()

        Dim i As New Object()
        Dim resolved As Boolean = False
        r.register(Function() As Object
                       assertion.is_false(resolved)
                       resolved = True
                       Return i
                   End Function)
        For j As Int32 = 0 To 100
            Dim o As Object = Nothing
            assertion.is_true(r.resolve(o))
            assertion.reference_equal(i, o)
        Next
    End Sub

    <test>
    <repeat(100)>
    <multi_threading(10)>
    Private Shared Sub resolve_in_multiple_threads()
        Dim o As Object = Nothing
        assertion.is_true(multiple_thread_resolver.resolve(o))
        assertion.reference_equal(o, multiple_thread_resolver_object)
    End Sub

    <test>
    Private Shared Sub concurrent_resolve_and_unregister()
        Dim r As New thread_safe_resolver(Of Object)()
        Dim done As Int32 = 0
        Dim readers(3) As Thread
        For i As Int32 = 0 To readers.Length - 1
            readers(i) = New Thread(Sub()
                                        While Volatile.Read(done) = 0
                                            Dim o As Object = Nothing
                                            If r.resolve(o) Then
                                                assertion.is_not_null(o)
                                            End If
                                            r.registered()
                                        End While
                                    End Sub)
            readers(i).Start()
        Next

        Dim writers(1) As Thread
        For i As Int32 = 0 To writers.Length - 1
            writers(i) = New Thread(Sub()
                                        For iter As Int32 = 0 To 5000
                                            If (iter And 1) = 0 Then
                                                r.register(Function() As Object
                                                               Return New Object()
                                                           End Function)
                                            Else
                                                r.register(New Object())
                                            End If
                                            r.unregister()
                                        Next
                                    End Sub)
            writers(i).Start()
        Next

        For i As Int32 = 0 To writers.Length - 1
            writers(i).Join()
        Next
        Volatile.Write(done, 1)
        For i As Int32 = 0 To readers.Length - 1
            readers(i).Join()
        Next
        assertion.is_false(r.registered())
        Dim final_o As Object = Nothing
        assertion.is_false(r.resolve(final_o))
        assertion.is_null(final_o)
    End Sub

    Private NotInheritable Class scoped_register_protector
        Private Sub New()
        End Sub
    End Class

    <test>
    Private Shared Sub scoped_register_dispose_is_idempotent()
        Dim first As New Object()
        Dim second As New Object()
        Dim d1 As IDisposable = global_resolver(Of Object, scoped_register_protector).scoped_register(first)
        d1.Dispose()
        Using global_resolver(Of Object, scoped_register_protector).scoped_register(second)
            d1.Dispose()
            Dim o As Object = Nothing
            assertion.is_true(global_resolver(Of Object, scoped_register_protector).resolve(o))
            assertion.reference_equal(o, second)
        End Using
        assertion.is_false(global_resolver(Of Object, scoped_register_protector).registered())

        Dim d2 As IDisposable = global_resolver(Of Object, scoped_register_protector).scoped_register(
            Function() As Object
                Return first
            End Function)
        d2.Dispose()
        Using global_resolver(Of Object, scoped_register_protector).scoped_register(
            Function() As Object
                Return second
            End Function)
            d2.Dispose()
            Dim o As Object = Nothing
            assertion.is_true(global_resolver(Of Object, scoped_register_protector).resolve(o))
            assertion.reference_equal(o, second)
        End Using
        assertion.is_false(global_resolver(Of Object, scoped_register_protector).registered())
    End Sub

    Private Sub New()
    End Sub
End Class
