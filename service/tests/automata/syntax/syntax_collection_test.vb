
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata

Namespace syntaxer
    <test>
    Public NotInheritable Class syntax_collection_test
        <test>
        Private Shared Sub define_reuses_id_without_duplicating_str_syntax_type()
            Dim c As New syntax_collection({"tok0", "tok1"}, Nothing)
            Dim id1 As UInt32 = 0
            Dim id2 As UInt32 = 0
            Dim id3 As UInt32 = 0
            assertion.is_true(c.define("a", id1))
            assertion.equal(id1, CUInt(2))
            assertion.is_true(c.define("a", id2))
            assertion.equal(id2, id1)
            assertion.is_true(c.define("b", id3))
            assertion.equal(id3, id1 + uint32_1)

            Dim name As String = Nothing
            assertion.is_true(c.type_syntax(id1, name))
            assertion.equal(name, "a")
            assertion.is_true(c.type_syntax(id3, name))
            assertion.equal(name, "b")
            assertion.is_false(c.type_syntax(id3 + uint32_1, name))

            Dim empty_c As New syntax_collection()
            Dim x1 As UInt32 = 0
            Dim x2 As UInt32 = 0
            Dim y1 As UInt32 = 0
            assertion.is_true(empty_c.define("x", x1))
            assertion.equal(x1, uint32_0)
            assertion.is_true(empty_c.define("x", x2))
            assertion.equal(x2, uint32_0)
            assertion.is_false(empty_c.define("", y1))
            assertion.is_true(empty_c.define("y", y1))
            assertion.equal(y1, uint32_1)
            assertion.is_true(empty_c.type_syntax(uint32_0, name))
            assertion.equal(name, "x")
            assertion.is_true(empty_c.type_syntax(uint32_1, name))
            assertion.equal(name, "y")
            assertion.is_false(empty_c.type_syntax(CUInt(2), name))
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
