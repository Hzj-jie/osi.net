
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.service.automata
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class bstyle
    Private NotInheritable Class _string
        Inherits raw_value

        Public Const type_name As String = "String"

        Public Sub New()
            MyBase.New(type_name)
        End Sub

        Public Overloads Shared Function build(ByVal i As String, ByVal o As logic_writer) As Boolean
            Return build(New data_block(i), type_name, o)
        End Function

        Protected Overrides Function parse(ByVal n As typed_node, ByRef o As data_block) As Boolean
            Dim s As String = n.word().str()
            assert(s.Length() >= 2 AndAlso s(0) = character.quote AndAlso s(s.Length() - 1) = character.quote)
            Dim unescaped As String = Nothing
            If Not s.c_unescape(uint32_1, CUInt(s.Length() - 2), unescaped) Then
                raise_error(error_type.user, "Invalid escape sequence in string literal ", s)
                Return False
            End If
            o = New data_block(unescaped)
            Return True
        End Function
    End Class
End Class
