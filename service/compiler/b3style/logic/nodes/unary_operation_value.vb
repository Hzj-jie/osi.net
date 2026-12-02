
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.service.automata

Partial Public NotInheritable Class b3style
    Private NotInheritable Class unary_operation_value
        Implements code_gen(Of logic_writer)

        Public Shared ReadOnly pre As New unary_operation_value(0, "_pre")
        Public Shared ReadOnly post As New unary_operation_value(1, "_post")

        Private ReadOnly operator_index As UInt32
        Private ReadOnly suffix As String

        Private Sub New(ByVal operator_index As UInt32, ByVal suffix As String)
            assert(Not suffix.null_or_whitespace())
            Me.operator_index = operator_index
            Me.suffix = suffix
        End Sub

        Private Function build(ByVal n As typed_node,
                               ByVal fc As Func(Of String, logic_writer, Boolean),
                               ByVal o As logic_writer) As Boolean
            assert(Not n Is Nothing)
            assert(Not o Is Nothing)
            assert(Not fc Is Nothing)
            assert(n.child_count() = 2)
            Return value_list.build(Sub(ByVal a As Action(Of typed_node))
                                        assert(Not a Is Nothing)
                                        a(n.child(uint32_1 - operator_index))
                                    End Sub,
                                    o) AndAlso
                   fc(binary_operation_value.operation_function_name(n.child(operator_index).type_name + suffix), o)
        End Function

        Public Shared Function without_return(ByVal n As typed_node, ByVal o As logic_writer) As Boolean
            assert(Not n Is Nothing)
            If n.type_name.Equals("pre-operation-value") Then
                Return pre.build(n, AddressOf function_call.ignore_parameters.without_return, o)
            End If
            assert(n.type_name.Equals("post-operation-value"))
            Return post.build(n, AddressOf function_call.ignore_parameters.without_return, o)
        End Function

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            Return build(n, AddressOf function_call.ignore_parameters.build, o)
        End Function
    End Class
End Class
