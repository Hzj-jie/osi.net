
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.interpreter.primitive
Imports osi.service.compiler.logic

Namespace logic
    Public Class import_executor_case
        Inherits executor_case

        Private ReadOnly current_functions As ref(Of interrupts)

        Private Shared Function build_case(ByVal str As String,
                                           Optional ByVal functions As interrupts = Nothing) As instruction_gen()
            Dim es As New vector(Of instruction_gen)()
            If functions Is Nothing Then
                assertion.is_true(New importer().import(str, es))
            Else
                assertion.is_true(New importer(functions).import(str, es))
            End If
            Return +es
        End Function

        Private Sub New(ByVal str As String, ByVal current_functions As ref(Of interrupts))
            MyBase.New(Function() As instruction_gen()
                           Return build_case(str, +current_functions)
                       End Function)
            Me.current_functions = current_functions
        End Sub

        Protected Sub New(ByVal str As String)
            Me.New(str, New ref(Of interrupts)())
        End Sub

        Protected Overridable Function create_interrupts() As interrupts
            Return Nothing
        End Function

        Protected NotOverridable Overrides Function interrupts() As interrupts
            Dim f As interrupts = create_interrupts()
            current_functions.set(f)
            Return f
        End Function
    End Class
End Namespace
