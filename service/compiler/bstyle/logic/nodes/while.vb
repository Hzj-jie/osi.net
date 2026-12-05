
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.service.automata
Imports osi.service.compiler.logic

Partial Public NotInheritable Class bstyle
    Private NotInheritable Class _while
        Implements code_gen(Of logic_writer)

        Private Function while_value(ByVal n As typed_node,
                                     ByVal o As logic_writer,
                                     ByRef condition As String,
                                     Optional ByRef condition_type As String = Nothing) As Boolean
            If Not code_gen_of(n.child(2)).build(o) Then
                Return False
            End If
            Using value_target As read_scoped(Of scope.value_target_t.target).ref =
                    scope.current().value_target().value()
                Dim t As scope.value_target_t.target = Nothing
                ' TODO: May want to restrict the type of condition.
                If Not value_target.retrieve(t) OrElse t.is_struct OrElse t.names.size() <> 1 Then
                    raise_error(error_type.user, "Condition of while cannot be a struct.")
                    Return False
                End If
                condition = t.names(0)
                condition_type = builders.parameter_type.of(t.type).non_ref_type()
                Return True
            End Using
        End Function

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            assert(Not n Is Nothing)
            assert(Not o Is Nothing)
            assert(n.child_count() = 5)
            Dim raw_condition As String = Nothing
            Dim condition_type As String = Nothing
            If Not while_value(n, o, raw_condition, condition_type) Then
                Return False
            End If
            Dim condition As String = Nothing
            scope.current().value_target().with_temp_target(condition_type, o)
            Using temp_target As read_scoped(Of scope.value_target_t.target).ref(Of String) =
                    scope.current().value_target().primitive_type()
                assert(temp_target.retrieve(condition))
            End Using
            Return builders.of_copy(condition, raw_condition).to(o) AndAlso
                   builders.of_while_then(condition,
                                          Function() As Boolean
                                              Dim cur_condition As String = Nothing
                                              Return builders.start_scope(o).of(
                                                         Function() As Boolean
                                                             Using scope.current().start_scope()
                                                                 Return code_gen_of(n.child(4)).build(o)
                                                             End Using
                                                         End Function) AndAlso
                                                     while_value(n, o, cur_condition) AndAlso
                                                     builders.of_copy(condition, cur_condition).to(o)
                                          End Function).to(o)
        End Function
    End Class
End Class
