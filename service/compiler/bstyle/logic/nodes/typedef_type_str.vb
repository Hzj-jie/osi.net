
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.service.automata

Partial Public NotInheritable Class bstyle
    Public NotInheritable Class typedef_type_str
        Implements code_gen(Of logic_writer)

        Private Function build(ByVal n As typed_node,
                               ByVal o As logic_writer) As Boolean Implements code_gen(Of logic_writer).build
            assert(Not n Is Nothing)
            assert(Not o Is Nothing)
            Dim s As String = n.word().str()
            assert(s.Length() >= 2 AndAlso s(0) = character.quote AndAlso s(s.Length() - 1) = character.quote)
            Dim unescaped As String = Nothing
            If Not s.c_unescape(uint32_1, CUInt(s.Length() - 2), unescaped) Then
                raise_error(error_type.user, "Invalid escape sequence in typedef type string ", s)
                Return False
            End If
            If unescaped.null_or_whitespace() Then
                raise_error(error_type.user, "Empty or whitespace-only typedef type string ", s)
                Return False
            End If
            Return assert(o.append(unescaped))
        End Function
    End Class
End Class
