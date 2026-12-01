
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.service.automata
Imports typed_node_writer = osi.service.compiler.rewriters.typed_node_writer

Partial Public NotInheritable Class b2style
    Partial Public NotInheritable Class scope
        Public NotInheritable Shadows Class call_hierarchy_t
            Inherits scope(Of typed_node_writer, code_builder_proxy, code_gens_proxy, scope).call_hierarchy_t

            Public Shared Function from_value_clause() As Func(Of typed_node, Boolean)
                Return Function(ByVal n As typed_node) As Boolean
                           assert(Not n Is Nothing)
                           ' From value-clause or value-definition
                           assert(n.child_count() = 3 OrElse n.child_count() = 4)
                           ' TODO: This is a very simple solution with noticable amount of false-positive cases. But it
                           ' won't impact the result, cause bstyle will do the function cleanup again.
                           Dim cur As typed_node = n.last_child()
                           While Not cur.type_name.Equals("name") AndAlso cur.child_count() = 1
                               cur = cur.child()
                           End While
                           If cur.type_name.Equals("name") Then
                               Dim s As String = cur.input_without_ignored()
                               If Not s.Contains(".") Then
                                   scope.current().call_hierarchy().to(s)
                               End If
                           End If
                           Return True
                       End Function
            End Function

            Public Shadows Sub [to](ByVal name As String)
                to_bstyle_function(_namespace.bstyle_format.of(name))
            End Sub

            Public Sub to_bstyle_function(ByVal name As String)
                MyBase.to(name)
            End Sub
        End Class

        Public Shadows Function call_hierarchy() As call_hierarchy_t
            Return MyBase.call_hierarchy(Of call_hierarchy_t)()
        End Function
    End Class
End Class
