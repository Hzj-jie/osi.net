
Imports System.Threading
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.lock
Imports osi.root.utils
Imports osi.root.utt
Imports osi.service.selector

Public Class sync_thread_safe_lazier_test
    Inherits rinne_case_wrapper

    Public Sub New()
        MyBase.New(multithreading(New sync_thread_safe_lazier_case(), 32), 2048)
    End Sub

    Public Overrides Function reserved_processors() As Int16
        Return 1
    End Function

    Private Class sync_thread_safe_lazier_case
        Inherits [case]

        Private l As sync_thread_safe_lazier(Of String)
        Private lock As slimlock.monitorlock
        Private f As String

        Public Overrides Function prepare() As Boolean
            l = New sync_thread_safe_lazier(Of String)(Function() As String
                                                           Return guid_str()
                                                       End Function)
            f = Nothing
            Return MyBase.prepare()
        End Function

        Public Overrides Function run() As Boolean
            assert(Not l Is Nothing)
            Dim s As String = l.get()
            assertion.equal(l.alive(), ternary.true)
            lock.locked(Sub()
                            If f Is Nothing Then
                                f = s
                            End If
                        End Sub)
            assertion.equal(s, f)
            Return True
        End Function
    End Class
End Class

<attributes.test>
Public NotInheritable Class sync_thread_safe_lazier_publication_test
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
            Dim l As New sync_thread_safe_lazier(Of payload)(Function() As payload
                                                                 Return New payload(expected)
                                                             End Function)
            Dim go As New ManualResetEvent(False)
            Dim threads(3) As Thread
            For t As Int32 = 0 To threads.Length - 1
                threads(t) = New Thread(Sub()
                                            assert(go.WaitOne())
                                            Dim p As payload = l.get()
                                            assertion.is_not_null(p)
                                            assertion.equal(l.alive(), ternary.true)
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

    Private Sub New()
    End Sub
End Class
