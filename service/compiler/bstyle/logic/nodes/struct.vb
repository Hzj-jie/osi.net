
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.service.automata
Imports builders = osi.service.compiler.logic.builders
Imports variable = osi.service.compiler.logic.variable

Partial Public NotInheritable Class bstyle
    ' TODO: Avoid publicizing struct to b2style.
    Public NotInheritable Class struct
        Implements code_gen(Of logic_writer)

        Private Shared Function copy_fields(ByVal sources As vector(Of String),
                                            ByVal target As String,
                                            ByVal indexstr As String,
                                            ByVal o As logic_writer) As Boolean
            assert(Not sources Is Nothing)
            assert(Not target.null_or_whitespace())
            assert(Not o Is Nothing)
            Dim vs As scope.struct_def = Nothing
            If Not scope.current().structs().variables().resolve(target, vs) Then
                Return False
            End If
            assert(Not vs Is Nothing)
            If vs.primitive_count() <> sources.size() Then
                raise_error(error_type.user,
                            "Sources ",
                            sources,
                            " are not consistent with the type of ",
                            target,
                            ", ",
                            vs)
                Return False
            End If
            Dim has_heap_target As Boolean = Not indexstr.null_or_whitespace()
            Dim has_heap_source As Boolean = False
            If vs.primitive_count() > 1 AndAlso Not has_heap_target Then
                Dim i As UInt32 = 0
                While i < sources.size()
                    If variable.is_heap_name(sources(i)) Then
                        has_heap_source = True
                        Exit While
                    End If
                    i += uint32_1
                End While
            End If
            If vs.primitive_count() <= 1 OrElse (Not has_heap_target AndAlso Not has_heap_source) Then
                Return vs.primitives().
                          with_index().
                          map(Function(ByVal t As tuple(Of UInt32, builders.parameter)) As Boolean
                                  Dim dst As String = If(has_heap_target,
                                                         variable.name_of(t.second().name, indexstr),
                                                         t.second().name)
                                  Return builders.of_copy(dst, sources(t.first())).to(o)
                              End Function).
                          aggregate(bool_stream.aggregators.all_true)
            End If
            Return builders.start_scope(o).of(
                       Function() As Boolean
                           Dim temps As New unordered_map(Of String, String)()
                           Dim snapshot_index As Func(Of String, String) =
                               Function(ByVal expr As String) As String
                                   Dim it As unordered_map(Of String, String).iterator = temps.find(expr)
                                   If it <> temps.end() Then
                                       Return (+it).second
                                   End If
                                   Dim tmp As String = scope.current().temp_logic_name().variable()
                                   If Not builders.of_define(tmp, compiler.logic.scope.type_t.variable_type).to(o) OrElse
                                      Not builders.of_copy(tmp, expr).to(o) Then
                                       Return Nothing
                                   End If
                                   temps(expr) = tmp
                                   Return tmp
                               End Function
                           Dim target_idx As String = Nothing
                           If has_heap_target Then
                               target_idx = snapshot_index(indexstr)
                               If target_idx Is Nothing Then
                                   Return False
                               End If
                           End If
                           Dim rewritten As New vector(Of String)(sources.size())
                           Dim i As UInt32 = 0
                           While i < sources.size()
                               Dim src As String = sources(i)
                               If variable.is_heap_name(src) Then
                                   Dim lbracket As Int32 = src.IndexOf(character.left_mid_bracket)
                                   assert(lbracket > 0 AndAlso src.EndsWith(character.right_mid_bracket))
                                   Dim tmp_idx As String =
                                       snapshot_index(src.Substring(lbracket + 1, src.Length() - lbracket - 2))
                                   If tmp_idx Is Nothing Then
                                       Return False
                                   End If
                                   rewritten.emplace_back(variable.name_of(src.Substring(0, lbracket), tmp_idx))
                               Else
                                   rewritten.emplace_back(src)
                               End If
                               i += uint32_1
                           End While
                           Return vs.primitives().
                                     with_index().
                                     map(Function(ByVal t As tuple(Of UInt32, builders.parameter)) As Boolean
                                             Dim dst As String = If(has_heap_target,
                                                                    variable.name_of(t.second().name, target_idx),
                                                                    t.second().name)
                                             Return builders.of_copy(dst, rewritten(t.first())).to(o)
                                         End Function).
                                     aggregate(bool_stream.aggregators.all_true)
                       End Function)
        End Function

        Public Shared Function copy(ByVal sources As vector(Of String),
                                    ByVal target As String,
                                    ByVal o As logic_writer) As Boolean
            Return copy_fields(sources, target, Nothing, o)
        End Function

        Public Shared Function copy(ByVal sources As vector(Of String),
                                    ByVal target As String,
                                    ByVal indexstr As String,
                                    ByVal o As logic_writer) As Boolean
            assert(Not indexstr.null_or_whitespace())
            Return copy_fields(sources, target, indexstr, o)
        End Function

        Public Shared Function pack(ByVal sources As vector(Of String),
                                    ByVal target As String,
                                    ByVal o As logic_writer) As Boolean
            assert(Not sources Is Nothing)
            assert(Not target.null_or_whitespace())
            If sources.empty() Then
                Return True
            End If
            Return sources.stream().
                           map(Function(ByVal source As String) As Boolean
                                   assert(Not source.null_or_whitespace())
                                   Return builders.of_append_slice(target, source).to(o)
                               End Function).
                           aggregate(bool_stream.aggregators.all_true)
        End Function

        Public Shared Function unpack(ByVal source As String,
                                      ByVal targets As vector(Of String),
                                      ByVal o As logic_writer) As Boolean
            assert(Not source.null_or_whitespace())
            assert(Not targets Is Nothing)
            If targets.empty() Then
                Return True
            End If
            Dim index As String = strcat(targets(0), "@index")
            assert(value_declaration.declare_primitive_type(
                       scope.namespace_t.fully_qualified_name(_integer.type_name), index, o))
            Return targets.stream().
                           map(Function(ByVal target As String) As Boolean
                                   assert(Not target.null_or_whitespace())
                                   ' TODO: Should include bstyle_constant.h automatically.
                                   Return builders.of_cut_slice(target, source, index).to(o) AndAlso
                                          builders.of_add(index, index, "@@prefixes@constants@int_1").to(o)
                               End Function).
                           aggregate(bool_stream.aggregators.all_true)
        End Function

        Private Shared Function define(ByVal type As String,
                                       ByVal name As String,
                                       ByVal v As scope.struct_def) As Boolean
            assert(Not type.null_or_whitespace())
            assert(Not name.null_or_whitespace())
            assert(Not v Is Nothing)
            Return streams.of(scope.struct_def.nested(type, name)).
                           concat(v.nesteds()).
                           map(Function(ByVal s As builders.parameter) As Boolean
                                   assert(Not s Is Nothing)
                                   assert(Not s.ref)
                                   Return scope.current().variables().define(s.non_ref_type(), s.name)
                               End Function).
                           aggregate(bool_stream.aggregators.all_true)
        End Function

        ' Forward the definition of, or declare the {type, name} pair in the scope.variable in stack.
        Public Shared Function forward_in_stack(ByVal type_node As typed_node, ByVal name_node As typed_node) As Boolean
            assert(Not type_node Is Nothing)
            assert(Not name_node Is Nothing)
            Dim type As String = scope.type_name.of(type_node)
            Dim name As String = scope.variable_name.of(name_node)
            Dim v As scope.struct_def = Nothing
            If scope.current().structs().resolve(type, name, v) Then
                Return define(type, name, v)
            End If
            Return True
        End Function

        Public Shared Function define_in_stack(ByVal type_node As typed_node,
                                               ByVal name_node As typed_node,
                                               ByVal o As logic_writer) As Boolean
            assert(Not type_node Is Nothing)
            assert(Not name_node Is Nothing)
            assert(Not o Is Nothing)
            Dim type As String = scope.type_name.of(type_node)
            Dim name As String = scope.variable_name.of(name_node)
            Dim v As scope.struct_def = Nothing
            If Not scope.current().structs().resolve(type, name, v) OrElse
               Not define(type, name, v) Then
                Return False
            End If
            assert(Not v Is Nothing)
            Return v.for_each_primitive(Function(ByVal m As builders.parameter) As Boolean
                                            assert(Not m Is Nothing)
                                            Return value_declaration.declare_primitive_type(m.non_ref_type(), m.name, o)
                                        End Function)
        End Function

        Public Shared Function define_in_heap(ByVal type_node As typed_node,
                                              ByVal name_node As typed_node,
                                              ByVal length As typed_node,
                                              ByVal o As logic_writer) As Boolean
            assert(Not type_node Is Nothing)
            assert(Not name_node Is Nothing)
            assert(Not length Is Nothing)
            assert(Not o Is Nothing)
            Dim type As String = scope.type_name.of(type_node)
            Dim name As String = scope.variable_name.of(name_node)
            Dim v As scope.struct_def = Nothing
            If Not scope.current().structs().resolve(type, name, v) Then
                Return False
            End If
            assert(Not v Is Nothing)
            Return heap_name.build(
                       length,
                       o,
                       Function(ByVal len_name As String) As Boolean
                           assert(Not v Is Nothing)
                           If Not define(type, name, v) Then
                               Return False
                           End If
                           Dim effective_len As String = len_name
                           Dim snapshot As Boolean = (v.primitive_count() > 1)
                           If snapshot Then
                               effective_len = scope.current().temp_logic_name().variable()
                               If Not builders.of_define(effective_len,
                                                         compiler.logic.scope.type_t.variable_type).to(o) OrElse
                                  Not builders.of_copy(effective_len, len_name).to(o) Then
                                   Return False
                               End If
                           End If
                           If Not v.for_each_primitive(
                                      Function(ByVal m As builders.parameter) As Boolean
                                          assert(Not m Is Nothing)
                                          Return heap_declaration.declare_primitive_type(m.non_ref_type(),
                                                                                         m.name,
                                                                                         effective_len,
                                                                                         o)
                                      End Function) Then
                               Return False
                           End If
                           Return Not snapshot OrElse builders.of_undefine(effective_len).to(o)
                       End Function)
        End Function

        Public Shared Function dealloc_from_heap(ByVal name As String, ByVal o As logic_writer) As Boolean
            assert(Not o Is Nothing)
            Dim v As scope.struct_def = Nothing
            If Not scope.current().structs().variables().resolve(name, v) Then
                Return False
            End If
            assert(Not v Is Nothing)
            Return v.for_each_primitive(Function(ByVal m As builders.parameter) As Boolean
                                            assert(Not m Is Nothing)
                                            Return builders.of_dealloc_heap(m.name).to(o)
                                        End Function)
        End Function

        Public Shared Function undefine(ByVal name As String, ByVal o As logic_writer) As Boolean
            assert(Not o Is Nothing)
            Dim v As scope.struct_def = Nothing
            If Not scope.current().structs().variables().resolve(name, v) Then
                Return False
            End If
            assert(Not v Is Nothing)
            Return scope.current().variables().undefine(name) AndAlso
                   v.nesteds().
                     map(Function(ByVal s As builders.parameter) As Boolean
                             assert(Not s Is Nothing)
                             assert(Not s.ref)
                             Return scope.current().variables().undefine(s.name)
                         End Function).
                     aggregate(bool_stream.aggregators.all_true, True) AndAlso
                   v.for_each_primitive(Function(ByVal m As builders.parameter) As Boolean
                                            assert(Not m Is Nothing)
                                            Return scope.current().variables().undefine(m.name) AndAlso
                                                   builders.of_undefine(m.name).to(o)
                                        End Function)
        End Function

        Public Shared Function redefine(ByVal name As String, ByVal type As String, ByVal o As logic_writer) As Boolean
            assert(Not o Is Nothing)
            Dim v As scope.struct_def = Nothing
            ' Note: the variable name should be suffixed by the variables in "type" struct.
            If Not scope.current().structs().resolve(type, name, v) Then
                Return False
            End If
            assert(Not v Is Nothing)
            Return scope.current().variables().redefine(type, name) AndAlso
                   v.nesteds().
                     map(Function(ByVal s As builders.parameter) As Boolean
                             assert(Not s Is Nothing)
                             assert(Not s.ref)
                             Return scope.current().variables().redefine(s.non_ref_type(), s.name)
                         End Function).
                     aggregate(bool_stream.aggregators.all_true, True) AndAlso
                   v.for_each_primitive(
                       Function(ByVal m As builders.parameter) As Boolean
                           assert(Not m Is Nothing)
                           Return scope.current().variables().redefine(m.non_ref_type(), m.name) AndAlso
                                  builders.of_redefine(m.name, m.non_ref_type()).to(o)
                       End Function)
        End Function

        Public Shared Function parse_struct_body(ByVal n As typed_node) As stream(Of builders.parameter)
            Return n.children_of("struct-body").
                     stream().
                     filter(Function(ByVal c As typed_node) As Boolean
                                assert(Not c Is Nothing)
                                assert(c.child_count() <= 2)
                                Return c.child_count() = 2
                            End Function).
                     map(Function(ByVal c As typed_node) As typed_node
                             Return c.child(0)
                         End Function).
                     map(Function(ByVal c As typed_node) As builders.parameter
                             ' TODO: Support value_definition.str_bytes_val
                             assert(Not c Is Nothing)
                             assert(c.type_name.Equals("value-declaration"))
                             assert(c.child_count() = 2)
                             Return builders.parameter.non_ref(scope.type_name.of(c.child(0)),
                                                               scope.variable_name.of(c.child(1)))
                         End Function)
        End Function

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            assert(Not n Is Nothing)
            assert(Not o Is Nothing)
            assert(n.child_count() >= 5)
            Return scope.current().structs().define(
                       scope.type_name.of(n.child(1)),
                       parse_struct_body(n).map(AddressOf scope.struct_def.nested).
                                            collect_to(Of vector(Of builders.parameter))(),
                       Sub(ByVal type As String, ByVal size As UInt32)
                           assert(builders.of_type(type, size).to(o))
                       End Sub)
        End Function
    End Class
End Class

