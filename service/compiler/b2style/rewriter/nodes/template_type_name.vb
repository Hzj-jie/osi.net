
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.service.automata
Imports osi.service.compiler.rewriters

Partial Public NotInheritable Class b2style
    Partial Private NotInheritable Class template_type_name
        Implements code_gen(Of typed_node_writer)

        Private Function build(ByVal n As typed_node,
                               ByVal o As typed_node_writer) As Boolean Implements code_gen(Of typed_node_writer).build
            assert(Not o Is Nothing)
            Dim extended_type As String = Nothing
            If Not scope.template_t.resolve(n, extended_type) Then
                Return False
            End If
            If n.descentdant_of("class-inheritance") OrElse
               (n.descentdant_of("paramtype") AndAlso
                (n.descentdant_of("template-type-name") OrElse n.descentdant_of("function-name-with-template"))) Then
                Return o.append(extended_type)
            End If
            Return o.append(_namespace.bstyle_format.of(extended_type))
        End Function
    End Class
End Class

