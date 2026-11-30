
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class synchronize_invoke_test
    Private NotInheritable Class test_synchronize_invoke
        Inherits synchronize_invoke

        Private ReadOnly sync As Func(Of Boolean)

        Public Sub New(ByVal sync As Func(Of Boolean))
            assert(Not sync Is Nothing)
            Me.sync = sync
        End Sub

        Protected Overrides Sub push(ByVal v As Action)
            assert(Not v Is Nothing)
            v()
        End Sub

        Protected Overrides Function synchronously() As Boolean
            Return sync()
        End Function
    End Class

    Private NotInheritable Class default_synchronize_invoke
        Inherits synchronize_invoke

        Protected Overrides Sub push(ByVal v As Action)
            assert(Not v Is Nothing)
            v()
        End Sub
    End Class

    <test>
    Private Shared Sub invoke_required_reflects_synchronously()
        Dim is_sync As Boolean = False
        Dim s As New test_synchronize_invoke(Function() As Boolean
                                                 Return is_sync
                                             End Function)
        assertion.is_true(s.InvokeRequired())

        is_sync = True
        assertion.is_false(s.InvokeRequired())

        is_sync = False
        assertion.is_true(s.InvokeRequired())

        assertion.is_true((New default_synchronize_invoke()).InvokeRequired())
    End Sub

    Private Sub New()
    End Sub
End Class
