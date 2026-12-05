
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class logic
    ' VisibleForTesting
    Public NotInheritable Class _if
        Implements instruction_gen

        Private ReadOnly v As String
        Private ReadOnly true_path As paragraph
        Private ReadOnly false_path As paragraph

        Public Sub New(ByVal v As String,
                       ByVal true_path As paragraph,
                       ByVal [else] As importer.place_holder,
                       ByVal false_path As paragraph)
            Me.New(v, true_path, false_path)
        End Sub

        Public Sub New(ByVal v As String, ByVal true_path As paragraph)
            Me.New(v, true_path, Nothing, Nothing)
        End Sub

        ' @VisibleForTesting
        Public Sub New(ByVal v As String, ByVal true_path As paragraph, ByVal false_path As paragraph)
            assert(Not v.null_or_empty())
            assert(Not true_path Is Nothing)
            Me.v = v
            Me.true_path = true_path
            Me.false_path = false_path
        End Sub

        Private Function build(ByVal o As vector(Of String)) As Boolean Implements instruction_gen.build
            assert(Not o Is Nothing)
            Using scope.current().start_scope()
                Dim var As variable = Nothing
                If Not variable.of(v, o, var) Then
                    Return False
                End If
                o.emplace_back(instruction_builder.str(command.jumpif, data_ref.rel(2), var.ToString()))
                Dim false_jump_pos As UInt32 = o.size()
                o.emplace_back("")
                If Not true_path.build(o) Then
                    Return False
                End If
                If false_path Is Nothing Then
                    o(false_jump_pos) = instruction_builder.str(command.jump, data_ref.rel(o.size() - false_jump_pos))
                Else
                    Dim end_jump_pos As UInt32 = o.size()
                    o.emplace_back("")
                    o(false_jump_pos) = instruction_builder.str(command.jump, data_ref.rel(o.size() - false_jump_pos))
                    If Not false_path.build(o) Then
                        Return False
                    End If
                    o(end_jump_pos) = instruction_builder.str(command.jump, data_ref.rel(o.size() - end_jump_pos))
                End If

                Return True
            End Using
        End Function
    End Class
End Class
