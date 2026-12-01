
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.service.automata
Imports osi.service.compiler.rewriters

Partial Public NotInheritable Class b2style
    Public NotInheritable Class heap_struct_name
        Implements code_gen(Of typed_node_writer)

        ' Return name + index_node
        Public Shared Function logic_order(ByVal n As typed_node) As tuple(Of String, typed_node)
            assert(n.child_count() = 3)
            assert(n.child(0).child_count() = 4)
            Return tuple.emplace_of(streams.of(n.child(0).child(0),
                                               n.child(1),
                                               n.child(2)).
                                            map(Function(ByVal x As typed_node) As String
                                                    assert(Not x Is Nothing)
                                                    Return x.input_without_ignored()
                                                End Function).
                                            collect_by(stream(Of String).collectors.to_str("")).
                                            ToString(),
                                    n.child(0).child(2))
        End Function

        ' Convert heap_name[index].value to heap_name.value[index]
        Private Function build(ByVal n As typed_node, ByVal o As typed_node_writer) As Boolean _
                Implements code_gen(Of typed_node_writer).build
            assert(Not o Is Nothing)
            Dim t As tuple(Of String, typed_node) = logic_order(n)
            o.append(_namespace.bstyle_format.of(t.first()))
            o.append(n.child(0).child(1).input_without_ignored())
            If Not code_gen_of(t.second()).build(o) Then
                Return False
            End If
            o.append(n.child(0).child(3).input_without_ignored())
            Return True
        End Function
    End Class
End Class
