
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.service.automata
Imports builders = osi.service.compiler.logic.builders

Partial Public NotInheritable Class bstyle
    Private NotInheritable Class reinterpret_cast
        Implements code_gen(Of logic_writer)

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            assert(Not n Is Nothing)
            assert(Not o Is Nothing)
            assert(n.child_count() = 6)
            Dim name As String = scope.fully_qualified_variable_name.of(n.child(2))
            If name.Contains(character.left_mid_bracket) Then
                raise_error(error_type.user, "Cannot reinterpret_cast heap element ", name)
                Return False
            End If
            Dim p As builders.parameter = Nothing
            If Not scope.current().variables().resolve(name, p, Nothing) Then
                Return False
            End If
            assert(Not p Is Nothing)
            name = p.name
            Dim type As String = scope.normalized_type.parameter_type_of(n.child(4)).full_type()
            Dim is_struct_type As Boolean = scope.current().structs().types().defined(type)
            Dim is_struct_var As Boolean = scope.current().structs().variables().defined(name)
            If is_struct_type AndAlso is_struct_var Then
                Return struct.redefine(name, type, o)
            End If
            If is_struct_type OrElse is_struct_var Then
                raise_error(error_type.user,
                            "Cannot reinterpret_cast ",
                            name,
                            " to ",
                            type,
                            " across struct and non-struct types")
                Return False
            End If
            Return builders.of_redefine(name, type).to(o) AndAlso
                   scope.current().variables().redefine(type, name)
        End Function
    End Class
End Class
