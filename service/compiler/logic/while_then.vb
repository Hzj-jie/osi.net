
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class logic
    ' while(var) { do() }
    ' VisibleForTesting
    Public NotInheritable Class _while_then
        Implements instruction_gen

        Private ReadOnly v As String
        Private ReadOnly p As paragraph

        Public Sub New(ByVal v As String, ByVal p As paragraph)
            assert(Not v.null_or_empty())
            assert(Not p Is Nothing)
            Me.v = v
            Me.p = p
        End Sub

        Private Function build(ByVal o As vector(Of String)) As Boolean Implements instruction_gen.build
            assert(Not o Is Nothing)
            If v.IndexOf(character.left_mid_bracket) = npos Then
                Dim var As variable = Nothing
                If Not variable.of(v, o, var) Then
                    Return False
                End If
                Dim loop_start As UInt32 = o.size()
                o.emplace_back(instruction_builder.str(command.jumpif, data_ref.rel(2), var.ToString()))
                Dim exit_jump_pos As UInt32 = o.size()
                o.emplace_back("")
                If Not p.build(o) Then
                    Return False
                End If
                o.emplace_back(instruction_builder.str(command.jump, data_ref.rel(CLng(loop_start) - o.size())))
                o(exit_jump_pos) = instruction_builder.str(command.jump, data_ref.rel(o.size() - exit_jump_pos))
                Return True
            End If

            Using scope.current().start_scope()
                Dim cond_name As String = scope.current().variables().unique_name()
                assert(_define.export(cond_name, scope.type_t.variable_type, o))
                Dim cond As variable = Nothing
                assert(variable.of(cond_name, o, cond))
                Dim start As UInt32 = o.size()
                Using scope.current().start_scope()
                    Dim var As variable = Nothing
                    If Not variable.of(v, o, var) Then
                        Return False
                    End If
                    If Not _copy.export(cond, var, o) Then
                        Return False
                    End If
                End Using
                o.emplace_back(instruction_builder.str(command.jumpif, data_ref.rel(2), cond))
                Dim exit_jump_pos As UInt32 = o.size()
                o.emplace_back("")
                If Not p.build(o) Then
                    Return False
                End If
                o.emplace_back(instruction_builder.str(command.jump, data_ref.rel(CLng(start) - o.size())))
                o(exit_jump_pos) = instruction_builder.str(command.jump, data_ref.rel(o.size() - exit_jump_pos))
                Return True
            End Using
        End Function
    End Class
End Class
