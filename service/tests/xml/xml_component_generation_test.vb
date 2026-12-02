
Imports osi.root.formation
Imports osi.root.connector
Imports osi.root.utt
Imports osi.service.xml

Public Class xml_component_generation_test
    Inherits [case]

    Public Overrides Function run() As Boolean
        assertion.is_true(strsame(create_start_tag("tag",
                                             pair.emplace_of("key", "value"),
                                             pair.emplace_of("key2", "value2")),
                            "<tag key=""value"" key2=""value2"">"))
        assertion.is_true(strsame(create_start_tag("tag",
                                             True,
                                             pair.emplace_of("key", "value"),
                                             pair.emplace_of("key2", "value2")),
                            "<tag key=""value"" key2=""value2""/>"))
        assertion.is_true(strsame(create_end_tag("tag"), "</tag>"))
        assertion.is_true(strsame(create_text("<a b c>"), "&lt;a b c&gt;"))
        assertion.is_true(strsame(create_loosen_comment("<abc>--<bcd>"), "<!--<abc>- - <bcd>-->"))
        assertion.is_true(strsame(create_loosen_cdata("<abc>&&]]>.."), "<![CDATA[<abc>&&] ]>..]]>"))

        Dim o As String = Nothing
        assertion.is_false(create_comment(Nothing, o))
        assertion.is_false(create_comment("", o))
        assertion.is_false(create_comment("a--b", o))
        assertion.is_true(create_comment("hello", o))
        assertion.equal(o, "<!--hello-->")

        assertion.is_false(create_loosen_comment(Nothing, o))
        assertion.is_false(create_loosen_comment("", o))
        assertion.is_true(create_loosen_comment("hello", o))
        assertion.equal(o, "<!--hello-->")
        assertion.is_true(create_loosen_comment("<abc>--<bcd>", o))
        assertion.equal(o, "<!--<abc>- - <bcd>-->")

        assertion.is_false(create_cdata(Nothing, o))
        assertion.is_false(create_cdata("", o))
        assertion.is_false(create_cdata("a]]>b", o))
        assertion.is_true(create_cdata("hello", o))
        assertion.equal(o, "<![CDATA[hello]]>")

        assertion.is_false(create_loosen_cdata(Nothing, o))
        assertion.is_false(create_loosen_cdata("", o))
        assertion.is_true(create_loosen_cdata("hello", o))
        assertion.equal(o, "<![CDATA[hello]]>")
        assertion.is_true(create_loosen_cdata("<abc>&&]]>..", o))
        assertion.equal(o, "<![CDATA[<abc>&&] ]>..]]>")

        Dim sentinel As String = "keep"
        Dim tag_out As String = sentinel
        Dim null_pair As pair(Of String, String) = Nothing
        assertion.is_false(create_start_tag("tag", False, tag_out, null_pair))
        assertion.equal(tag_out, sentinel)
        assertion.is_false(create_start_tag("tag", False, tag_out, pair.emplace_of("key", "value"), null_pair))
        assertion.equal(tag_out, sentinel)
        assertion.is_false(create_start_tag("tag", False, tag_out, pair.emplace_of("", "value")))
        assertion.equal(tag_out, sentinel)
        assertion.is_false(create_start_tag("tag", False, tag_out, pair.emplace_of(CType(Nothing, String), "value")))
        assertion.equal(tag_out, sentinel)

        Dim vec_with_null As New vector(Of pair(Of String, String))()
        vec_with_null.emplace_back(pair.emplace_of("key", "value"))
        vec_with_null.emplace_back(null_pair)
        assertion.is_false(create_start_tag("tag", vec_with_null, False, tag_out))
        assertion.equal(tag_out, sentinel)

        Dim vec_with_empty_key As New vector(Of pair(Of String, String))()
        vec_with_empty_key.emplace_back(pair.emplace_of("", "value"))
        assertion.is_false(create_start_tag("tag", vec_with_empty_key, False, tag_out))
        assertion.equal(tag_out, sentinel)

        Return True
    End Function
End Class
