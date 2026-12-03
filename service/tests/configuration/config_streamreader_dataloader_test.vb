
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.configuration
Imports c = osi.service.configuration

<test>
Public NotInheritable Class config_streamreader_dataloader_test
    Private Shared Function load_config(ByVal ParamArray lines() As String) As config
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        File.WriteAllLines(f, lines)
        Using defer.to(Sub()
                           c.default().unload(f)
                           sleep()
                           File.Delete(f)
                       End Sub)
            assertion.is_true(c.default().load(seconds_to_milliseconds(10), f))
            Return c.default()(f)
        End Using
    End Function

    <test>
    Private Shared Sub trims_section_name_and_ignores_blank_section()
        Dim cfg As config = load_config("[first]",
                                        "a=1",
                                        "[   ]",
                                        "b=2",
                                        "[ trimmed ]",
                                        "k=v")
        assertion.is_false(cfg("   ").exists("b"))
        assertion.equal(cfg("first")("a"), "1")
        assertion.equal(cfg("first")("b"), "2")
        assertion.is_false(cfg(" trimmed ").exists("k"))
        assertion.equal(cfg("trimmed")("k"), "v")
    End Sub

    <test>
    Private Shared Sub ignores_bare_key_value_separator_line()
        Dim cfg As config = load_config("=",
                                        "[sec]",
                                        "k1=v1",
                                        "=",
                                        "k2=v2")
        assertion.equal(cfg("sec")("k1"), "v1")
        assertion.equal(cfg("sec")("k2"), "v2")
    End Sub

    <test>
    Private Shared Sub unsupported_filter_type_clears_previous_filter()
        Dim v001 As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(v001, "k", "001"))
        Dim v1 As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(v1, "k", "1"))

        Dim int_cfg As config = load_config("k=int",
                                            "[sec]",
                                            "val@k:1=matched")
        assertion.equal(int_cfg("sec", v001)("val", v001), "matched")

        Dim fallback_cfg As config = load_config("k=int",
                                                 "k=unsupported-filter-type",
                                                 "[sec]",
                                                 "val@k:1=matched")
        assertion.equal(fallback_cfg("sec", v001)("val", v001), default_str)
        assertion.equal(fallback_cfg("sec", v1)("val", v1), "matched")
    End Sub

    <test>
    Private Shared Sub filtered_out_sections_do_not_duplicate_previous_section()
        Dim cur_build As String = If(isdebugbuild(), "debugbuild", "releasebuild")
        Dim other_build As String = If(isdebugbuild(), "releasebuild", "debugbuild")
        Dim cfg As config = load_config("[sec]",
                                        "k1=v1",
                                        "[b:" + other_build + "$ignored1]",
                                        "leak1=bad1",
                                        "[b:" + other_build + "$ignored2]",
                                        "leak2=bad2",
                                        "[b:" + cur_build + "$sec2]",
                                        "k2=v2",
                                        "[b:" + other_build + "$sec2]",
                                        "leak3=bad3",
                                        "[b:" + other_build + "$sec2]",
                                        "leak4=bad4")
        assertion.equal(cfg.get("sec").size(), uint32_1)
        assertion.equal(cfg("sec").keys().size(), uint32_1)
        assertion.equal(cfg("sec").values().size(), uint32_1)
        assertion.equal(cfg("sec")("k1"), "v1")
        assertion.is_false(cfg("sec").exists("leak1"))
        assertion.is_false(cfg("sec").exists("leak2"))

        assertion.equal(cfg.get("sec2").size(), uint32_1)
        assertion.equal(cfg("sec2").keys().size(), uint32_1)
        assertion.equal(cfg("sec2").values().size(), uint32_1)
        assertion.equal(cfg("sec2")("k2"), "v2")
        assertion.is_false(cfg("sec2").exists("leak3"))
        assertion.is_false(cfg("sec2").exists("leak4"))

        assertion.is_true(cfg.get("ignored1").null_or_empty())
        assertion.is_true(cfg.get("ignored2").null_or_empty())
    End Sub

    Private Shared Function load_custom_config(ByVal chars As characters, ByVal ParamArray lines() As String) As config
        Dim store As New osi.service.configuration.configuration(chars)
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        File.WriteAllLines(f, lines)
        Using defer.to(Sub()
                           store.unload(f)
                           sleep()
                           File.Delete(f)
                       End Sub)
            assertion.is_true(store.load(seconds_to_milliseconds(10), f))
            Return store(f)
        End Using
    End Function

    <test>
    Private Shared Sub short_overlapping_section_delimiters_do_not_underflow()
        Dim eq_chars As New characters(character.semicolon,
                                       "*",
                                       "*",
                                       character.equal_sign,
                                       character.dollar,
                                       character.at,
                                       character.and_mark,
                                       character.colon)
        Dim eq_cfg As config = load_custom_config(eq_chars,
                                                  "*",
                                                  "*sec*",
                                                  "k1=v1",
                                                  "*",
                                                  "k2=v2")
        assertion.equal(eq_cfg("sec")("k1"), "v1")
        assertion.equal(eq_cfg("sec")("k2"), "v2")

        Dim overlap_chars As New characters(character.semicolon,
                                            "<!",
                                            "!>",
                                            character.equal_sign,
                                            character.dollar,
                                            character.at,
                                            character.and_mark,
                                            character.colon)
        Dim overlap_cfg As config = load_custom_config(overlap_chars,
                                                       "<!>",
                                                       "<!sec!>",
                                                       "k1=v1",
                                                       "<!>",
                                                       "k2=v2")
        assertion.equal(overlap_cfg("sec")("k1"), "v1")
        assertion.equal(overlap_cfg("sec")("k2"), "v2")
    End Sub

    <test>
    Private Shared Sub multi_char_and_empty_filter_separator()
        Dim multi_chars As New characters(character.semicolon,
                                          character.left_mid_bracket,
                                          character.right_mid_bracket,
                                          character.equal_sign,
                                          character.dollar,
                                          character.at,
                                          "&&",
                                          character.colon)
        Dim multi_cfg As config = load_custom_config(multi_chars,
                                                     "[sec]",
                                                     "val@a:x&y&&b:z=matched")
        Dim multi_match As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(multi_match, "a", "x&y"))
        assertion.is_true(append_variant(multi_match, "b", "z"))
        assertion.equal(multi_cfg("sec", multi_match)("val", multi_match), "matched")

        Dim multi_mismatch As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(multi_mismatch, "a", "x"))
        assertion.is_true(append_variant(multi_mismatch, "b", "z"))
        assertion.equal(multi_cfg("sec", multi_mismatch)("val", multi_mismatch), default_str)

        Dim empty_chars As New characters(character.semicolon,
                                          character.left_mid_bracket,
                                          character.right_mid_bracket,
                                          character.equal_sign,
                                          character.dollar,
                                          character.at,
                                          "",
                                          character.colon)
        Dim empty_cfg As config = load_custom_config(empty_chars,
                                                     "[sec]",
                                                     "val@a:hello world=matched")
        Dim empty_match As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(empty_match, "a", "hello world"))
        assertion.equal(empty_cfg("sec", empty_match)("val", empty_match), "matched")

        Dim empty_mismatch As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(empty_mismatch, "a", "hello"))
        assertion.equal(empty_cfg("sec", empty_mismatch)("val", empty_mismatch), default_str)
    End Sub

    <test>
    Private Shared Sub separate_configurations_do_not_collide_on_same_file()
        Dim sv1 As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(sv1, "env", "alpha"))
        Dim sv2 As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(sv2, "env", "beta"))
        Dim store1 As New osi.service.configuration.configuration(static_variants:=sv1)
        Dim store2 As New osi.service.configuration.configuration(static_variants:=sv2)
        Dim f1 As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        File.WriteAllLines(f1, {"[sec]", "env:alpha$k=v1", "env:beta$k=v2"})
        Using defer.to(Sub()
                           store1.unload(f1)
                           store2.unload(f1)
                           sleep()
                           File.Delete(f1)
                       End Sub)
            If assertion.is_true(store1.load(seconds_to_milliseconds(10), f1)) AndAlso
               assertion.is_true(store2.load(seconds_to_milliseconds(10), f1)) Then
                assertion.equal(store1(f1)("sec")("k"), "v1")
                assertion.equal(store2(f1)("sec")("k"), "v2")
            End If
        End Using

        Dim custom_chars As New characters(character.semicolon,
                                           "{",
                                           "}",
                                           "|",
                                           character.dollar,
                                           character.at,
                                           character.and_mark,
                                           character.colon)
        Dim cstore1 As New osi.service.configuration.configuration()
        Dim cstore2 As New osi.service.configuration.configuration(c:=custom_chars)
        Dim f2 As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        File.WriteAllLines(f2, {"[sec]", "k=from_default", "{sec}", "k|from_custom"})
        Using defer.to(Sub()
                           cstore1.unload(f2)
                           cstore2.unload(f2)
                           sleep()
                           File.Delete(f2)
                       End Sub)
            If assertion.is_true(cstore1.load(seconds_to_milliseconds(10), f2)) AndAlso
               assertion.is_true(cstore2.load(seconds_to_milliseconds(10), f2)) Then
                assertion.equal(cstore1(f2)("sec")("k"), "from_default")
                assertion.equal(cstore2(f2)("sec")("k"), "from_custom")
            End If
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
