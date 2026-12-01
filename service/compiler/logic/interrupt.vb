
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class logic
    ' VisibleForTesting
    Public NotInheritable Class _interrupt
        Implements instruction_gen

        Private ReadOnly function_name As String
        Private ReadOnly parameter As String
        Private ReadOnly result As String

        Public Sub New(ByVal function_name As String,
                       ByVal parameter As String,
                       ByVal result As String)
            assert(Not function_name.null_or_empty())
            assert(Not parameter.null_or_empty())
            assert(Not result.null_or_empty())
            Me.function_name = function_name
            Me.parameter = parameter
            Me.result = result
        End Sub

        Private Function build(ByVal o As vector(Of String)) As Boolean Implements instruction_gen.build
            assert(Not o Is Nothing)
            Dim function_id As UInt32 = 0
            If Not scope.current().functions().of(function_name, function_id) Then
                errors.interrupt_undefined(function_name)
                Return False
            End If

            Using scope.current().start_scope()
                Dim p As variable = Nothing
                If Not variable.of(parameter, o, p) Then
                    Return False
                End If

                Dim r As variable = Nothing
                If Not variable.of(result, o, r) OrElse
                   Not r.is_assignable_from(uint32_0) Then
                    Return False
                End If

                Dim id_name As String = scope.current().variables().unique_name()
                assert(_define.export(id_name, scope.type_t.variable_type, o))
                assert((New _copy_const(id_name, New data_block(function_id))).build(o))
                Dim id_var As variable = Nothing
                assert(variable.of(id_name, o, id_var))

                o.emplace_back(instruction_builder.str(command.int, id_var, p, r))
                Return True
            End Using
        End Function
    End Class
End Class
