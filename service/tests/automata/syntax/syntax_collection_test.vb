
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports syntax = osi.service.automata.syntaxer.syntax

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

        Private Shared Function build_collection(ByVal tokens() As String,
                                                 ByVal names() As String,
                                                 ByVal rules(,) As String) As syntax_collection
            Dim c As New syntax_collection(tokens, names)
            For i As Int32 = 0 To rules.GetLength(0) - 1
                Dim s As syntax = Nothing
                assertion.is_true(syntax.create(rules(i, 0), rules(i, 1), c, s))
            Next
            Return c
        End Function

        <test>
        Private Shared Sub compare_to_handles_matching_delegate_and_recursive_grammars()
            Dim c1 As syntax_collection = build_collection({"a", "b"},
                                                           {"p", "q"},
                                                           {{"p", "q"}, {"q", "a"}})
            Dim c2 As syntax_collection = build_collection({"a", "b"},
                                                           {"p", "q"},
                                                           {{"p", "q"}, {"q", "a"}})
            Dim c3 As syntax_collection = build_collection({"a", "b"},
                                                           {"p", "q"},
                                                           {{"p", "q"}, {"q", "b"}})
            assertion.equal(c1.CompareTo(c2), 0)
            assertion.equal(c2.CompareTo(c1), 0)
            Dim cmp13 As Int32 = c1.CompareTo(c3)
            Dim cmp31 As Int32 = c3.CompareTo(c1)
            assertion.not_equal(cmp13, 0)
            assertion.equal(Math.Sign(cmp13), -Math.Sign(cmp31))

            Dim r1 As syntax_collection = build_collection({"a", "b"},
                                                           {"expr"},
                                                           {{"expr", "a [expr]?"}})
            Dim r2 As syntax_collection = build_collection({"a", "b"},
                                                           {"expr"},
                                                           {{"expr", "a [expr]?"}})
            Dim r3 As syntax_collection = build_collection({"a", "b"},
                                                           {"expr"},
                                                           {{"expr", "b [expr]?"}})
            assertion.equal(r1.CompareTo(r2), 0)
            assertion.equal(r2.CompareTo(r1), 0)
            Dim rcmp13 As Int32 = r1.CompareTo(r3)
            Dim rcmp31 As Int32 = r3.CompareTo(r1)
            assertion.not_equal(rcmp13, 0)
            assertion.equal(Math.Sign(rcmp13), -Math.Sign(rcmp31))

            Dim m1 As syntax_collection = build_collection({"a", "b"},
                                                           {"p", "q"},
                                                           {{"p", "a q"}, {"q", "[p]? b"}})
            Dim m2 As syntax_collection = build_collection({"a", "b"},
                                                           {"p", "q"},
                                                           {{"p", "a q"}, {"q", "[p]? b"}})
            assertion.equal(m1.CompareTo(m2), 0)
            assertion.equal(m2.CompareTo(m1), 0)
        End Sub

        <test>
        Private Shared Sub get_array_preserves_output_vector_when_any_type_missing()
            Dim c As New syntax_collection({"tok"}, Nothing)
            Dim valid_s As syntax = Nothing
            assertion.is_true(syntax.create("s", "tok", c, valid_s))
            Dim valid_id As UInt32 = 0
            assertion.is_true(c.syntax_type("s", valid_id))
            Dim missing_id As UInt32 = valid_id + uint32_1

            Dim sentinel As vector(Of syntax) = vector.of(valid_s)
            Dim o As vector(Of syntax) = sentinel
            assertion.is_false(c.get({valid_id, missing_id}, o))
            assertion.reference_equal(o, sentinel)
            assertion.equal(o.size(), uint32_1)
            assertion.reference_equal(o(0), valid_s)

            assertion.is_true(c.get({valid_id}, o))
            assertion.equal(o.size(), uint32_1)
            assertion.reference_equal(o(0), valid_s)
        End Sub

        <test>
        Private Shared Sub define_rejects_existing_token_name_without_mutating_state()
            Dim c As New syntax_collection({"tok0", "tok1"}, Nothing)
            Dim id As UInt32 = 99UI
            assertion.is_false(c.define("tok0", id))
            assertion.equal(id, 99UI)

            Dim st_id As UInt32 = 77UI
            assertion.is_false(c.syntax_type("tok0", st_id))
            assertion.equal(st_id, 77UI)

            Dim id2 As UInt32 = 0UI
            assertion.is_true(c.define("s", id2))
            assertion.equal(id2, CUInt(2))

            Dim valid_s As syntax = Nothing
            assertion.is_true(syntax.create("s", "tok1", c, valid_s))
            Dim s_out As syntax = valid_s
            assertion.is_false(syntax.create("tok0", "tok1", c, s_out))
            assertion.reference_equal(s_out, valid_s)

            Dim r1 As New osi.service.automata.syntaxer.rule(New syntax_collection({"tok0", "tok1"}, Nothing))
            assertion.is_false(r1.parse_content("ROOT_TYPES tok0" & vbLf & "tok0 tok1"))

            Dim r2 As New osi.service.automata.syntaxer.rule(New syntax_collection({"tok0", "tok1"}, Nothing))
            assertion.is_false(r2.parse_content("ROOT_TYPES s" & vbLf & "s tok1" & vbLf & "tok0 tok1"))

            Dim sentinel_nlp As nlp = Nothing
            assertion.is_true(nlp.of("tok0 a" & vbLf & "tok1 b", "ROOT_TYPES s" & vbLf & "s tok0", sentinel_nlp))
            Dim p As nlp = sentinel_nlp
            assertion.is_false(nlp.of("tok0 a" & vbLf & "tok1 b", "ROOT_TYPES tok0" & vbLf & "tok0 tok1", p))
            assertion.reference_equal(p, sentinel_nlp)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
