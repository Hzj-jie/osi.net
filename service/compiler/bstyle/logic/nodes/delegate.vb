
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.service.automata
Imports builders = osi.service.compiler.logic.builders

Partial Public NotInheritable Class bstyle
    Private NotInheritable Class _delegate
        Implements code_gen(Of logic_writer)

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            assert(Not n Is Nothing)
            assert(Not o Is Nothing)
            Dim return_type As builders.parameter_type = scope.normalized_type.parameter_type_of(n.child(1))
            ' The user side treat the delegate "name" as a type.
            Dim name As String = scope.current_namespace_t.of(scope.type_name.of(n.child(2)))
            Dim ps As New vector(Of builders.parameter_type)()
            If n.child_count() <> 5 Then
                Dim param_types As vector(Of String) = Nothing
                If Not code_gens().of_all_children(n.child(4)).dump(param_types) Then
                    Return False
                End If
                param_types.stream().
                            map(AddressOf scope.normalized_type.parameter_type_of).
                            foreach(Sub(ByVal pt As builders.parameter_type)
                                        assert(Not pt Is Nothing)
                                        Dim sdef As scope.struct_def = Nothing
                                        If scope.current().structs().resolve(pt.unrefed_type(), Nothing, sdef) Then
                                            assert(Not sdef Is Nothing)
                                            Dim primitives As stream(Of builders.parameter) = sdef.primitives()
                                            If pt.ref Then
                                                primitives = primitives.map(AddressOf builders.parameter.to_ref)
                                            End If
                                            primitives.foreach(
                                                Sub(ByVal p As builders.parameter)
                                                    assert(Not p Is Nothing)
                                                    ps.emplace_back(
                                                        scope.normalized_type.parameter_type_of(p.full_type()))
                                                End Sub)
                                        Else
                                            ps.emplace_back(pt)
                                        End If
                                    End Sub)
            End If
            Return scope.current().delegates().define(return_type.full_type(),
                                                      name,
                                                      +ps) AndAlso
                   builders.of_callee_ref(name,
                                          If(scope.current().structs().types().defined(return_type.full_type()),
                                             compiler.logic.scope.type_t.variable_type,
                                             return_type.full_type()),
                                          ps.stream().
                                             map(AddressOf builders.parameter_type.full_type).
                                             collect_to(Of vector(Of String))()).to(o)
        End Function
    End Class
End Class
