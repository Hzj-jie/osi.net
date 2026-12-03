
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class thread_static_resolver_test
    <test>
    <multi_threading(10)>
    <repeat(100)>
    Private Shared Sub run()
        Dim i As New Object()
        If rnd_bool() Then
            thread_static_resolver(Of Object).register(i)
        Else
            thread_static_resolver(Of Object).register(Function() As Object
                                                           Return i
                                                       End Function)
        End If
        Dim o As Object = Nothing
        assertion.is_true(thread_static_resolver(Of Object).resolve(o))
        assertion.reference_equal(i, o)
        thread_static_resolver(Of Object).unregister()
    End Sub

    <test>
    <repeat(100)>
    Private Shared Sub single_thread_case()
        Dim i As New Object()
        If rnd_bool() Then
            thread_static_resolver(Of Object).register(i)
        Else
            thread_static_resolver(Of Object).register(Function() As Object
                                                           Return i
                                                       End Function)
        End If
        Dim o As Object = Nothing
        assertion.is_true(thread_static_resolver(Of Object).resolve(o))
        assertion.reference_equal(i, o)
        thread_static_resolver(Of Object).unregister()
    End Sub

    <test>
    Private Shared Sub scoped_register_case()
        Dim i As New Object()
        Using thread_static_resolver(Of Object).scoped_register(i)
            Dim o As Object = Nothing
            assertion.is_true(thread_static_resolver(Of Object).resolve(o))
            assertion.reference_equal(i, o)
        End Using
        assertion.is_false(thread_static_resolver(Of Object).resolve(Nothing))

        Using thread_static_resolver(Of Object).scoped_register(Function() As Object
                                                                    Return i
                                                                End Function)
            Dim o As Object = Nothing
            assertion.is_true(thread_static_resolver(Of Object).resolve(o))
            assertion.reference_equal(i, o)
        End Using
        assertion.is_false(thread_static_resolver(Of Object).resolve(Nothing))
    End Sub

    <test>
    Private Shared Sub resolve_rt_case()
        Dim i As Int32 = rnd_int()
        Dim o As Int32 = 0
        Using thread_static_resolver(Of Object).scoped_register(i)
            assertion.is_true(thread_static_resolver(Of Object).resolve(o))
            assertion.equal(i, o)
        End Using
        assertion.is_false(thread_static_resolver(Of Object).resolve(o))

        Using thread_static_resolver(Of Object).scoped_register(New Int64())
            assertion.is_false(thread_static_resolver(Of Object).resolve(o))
        End Using
    End Sub

    <test>
    Private Shared Sub resolve_shortcuts_case()
        Dim i As New Object()
        assertion.is_null(thread_static_resolver(Of Object).resolve_or_null())
        assertion.reference_equal(thread_static_resolver(Of Object).resolve_or_default(i), i)
        Using thread_static_resolver(Of Object).scoped_register(i)
            assertion.reference_equal(thread_static_resolver(Of Object).resolve_or_null(), i)
            assertion.reference_equal(thread_static_resolver(Of Object).resolve_or_default(New Object()), i)
        End Using

        Using thread_static_resolver(Of Object).scoped_register(100)
            assertion.equal(thread_static_resolver(Of Object).resolve_or_null(), 100)
            assertion.equal(thread_static_resolver(Of Object).resolve_or_default(New Object()), 100)

            assertion.equal(thread_static_resolver(Of Object).resolve_or_null(Of Int32)(), 100)
            assertion.equal(thread_static_resolver(Of Object).resolve_or_default(Of Int32)(200), 100)
        End Using

        Using thread_static_resolver(Of Object).scoped_register(1.0)
            assertion.equal(thread_static_resolver(Of Object).resolve_or_null(), 1.0)
            assertion.equal(thread_static_resolver(Of Object).resolve_or_default(New Object()), 1.0)

            assertion.equal(thread_static_resolver(Of Object).resolve_or_null(Of Int32)(), 0)
            assertion.equal(thread_static_resolver(Of Object).resolve_or_default(Of Int32)(200), 200)
        End Using
    End Sub

    <test>
    Private Shared Sub scoped_register_dispose_is_idempotent()
        Dim first As New Object()
        Dim second As New Object()
        Dim d1 As IDisposable = thread_static_resolver(Of Object).scoped_register(first)
        d1.Dispose()
        Using thread_static_resolver(Of Object).scoped_register(second)
            d1.Dispose()
            Dim o As Object = Nothing
            assertion.is_true(thread_static_resolver(Of Object).resolve(o))
            assertion.reference_equal(o, second)
        End Using
        assertion.is_false(thread_static_resolver(Of Object).registered())

        Dim d2 As IDisposable = thread_static_resolver(Of Object).scoped_register(
            Function() As Object
                Return first
            End Function)
        d2.Dispose()
        Using thread_static_resolver(Of Object).scoped_register(
            Function() As Object
                Return second
            End Function)
            d2.Dispose()
            Dim o As Object = Nothing
            assertion.is_true(thread_static_resolver(Of Object).resolve(o))
            assertion.reference_equal(o, second)
        End Using
        assertion.is_false(thread_static_resolver(Of Object).registered())
    End Sub

    Private Sub New()
    End Sub
End Class
