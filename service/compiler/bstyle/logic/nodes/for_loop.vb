
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.service.automata
Imports osi.service.interpreter.primitive
Imports builders = osi.service.compiler.logic.builders

Partial Public NotInheritable Class bstyle
    Private NotInheritable Class for_loop
        Implements code_gen(Of logic_writer)

        Private NotInheritable Class ref
            Public ReadOnly first As typed_node
            Public ReadOnly second As typed_node
            Public ReadOnly third As typed_node
            Public ReadOnly paragraph As typed_node

            Public Sub New(ByVal n As typed_node)
                assert(Not n Is Nothing)
                assert(n.child_count() >= 6)
                assert(n.child_count() <= 9)
                Dim m As vector(Of typed_node) = n.named_children().nodes("semi-colon")
                assert(m.size() = 2)
                If n.child_index(m(0)) = 3 Then
                    first = n.child(2)
                Else
                    first = Nothing
                End If
                If n.child_index(m(1)) - n.child_index(m(0)) = 2 Then
                    second = n.child(n.child_index(m(0)) + uint32_1)
                Else
                    second = Nothing
                End If
                If n.child_count() - n.child_index(m(1)) = 4 Then
                    third = n.child(n.child_count() - uint32_3)
                Else
                    third = Nothing
                End If
                paragraph = n.named_children().node("paragraph")
            End Sub
        End Class

        Private Function condition_value(ByVal n As ref,
                                         ByVal o As logic_writer,
                                         ByRef condition As String,
                                         Optional ByRef condition_type As String = Nothing) As Boolean
            If n.second Is Nothing Then
                If Not builders.of_copy_const(
                           scope.current().value_target().with_temp_target(
                               scope.namespace_t.fully_qualified_name(bool.type_name),
                               o).only(),
                           New data_block(True)).to(o) Then
                    Return False
                End If
            ElseIf Not code_gen_of(n.second).build(o) Then
                Return False
            End If
            Using read_target As read_scoped(Of scope.value_target_t.target).ref =
                    scope.current().value_target().value()
                Dim t As scope.value_target_t.target = Nothing
                ' TODO: May want to restrict the type of condition.
                If Not read_target.retrieve(t) OrElse t.is_struct OrElse t.names.size() <> 1 Then
                    raise_error(error_type.user, "Condition of for-loop cannot be a struct.")
                    Return False
                End If
                condition = t.names(0)
                condition_type = builders.parameter_type.of(t.type).non_ref_type()
                Return True
            End Using
        End Function

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            assert(Not o Is Nothing)
            Return builders.start_scope(o).of(
                       Function() As Boolean
                           Using scope.current().start_scope()
                               Dim ref As New ref(n)
                               If Not ref.first Is Nothing AndAlso Not code_gen_of(ref.first).build(o) Then
                                   Return False
                               End If
                               Dim raw_condition As String = Nothing
                               Dim condition_type As String = Nothing
                               If Not condition_value(ref, o, raw_condition, condition_type) Then
                                   Return False
                               End If
                               Dim condition As String = raw_condition
                               If Not ref.second Is Nothing Then
                                   scope.current().value_target().with_temp_target(condition_type, o)
                                   Using temp_target As read_scoped(Of scope.value_target_t.target).ref(Of String) =
                                           scope.current().value_target().primitive_type()
                                       assert(temp_target.retrieve(condition))
                                   End Using
                                   If Not builders.of_copy(condition, raw_condition).to(o) Then
                                       Return False
                                   End If
                               End If
                               Return builders.of_while_then(
                                          condition,
                                          Function() As Boolean
                                              If Not builders.start_scope(o).of(
                                                         Function() As Boolean
                                                             Using scope.current().start_scope()
                                                                 Return code_gen_of(ref.paragraph).build(o)
                                                             End Using
                                                         End Function) OrElse
                                                 (Not ref.third Is Nothing AndAlso
                                                  Not code_gen_of(ref.third).build(o)) Then
                                                  Return False
                                              End If
                                              If ref.second Is Nothing Then
                                                  Return True
                                              End If
                                              Dim cur_condition As String = Nothing
                                              Return condition_value(ref, o, cur_condition) AndAlso
                                                     builders.of_copy(condition, cur_condition).to(o)
                                          End Function).to(o)
                           End Using
                       End Function)
        End Function
    End Class
End Class
