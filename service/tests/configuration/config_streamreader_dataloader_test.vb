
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

    <test>
    Private Shared Sub int_filters_and_memory_static_variants_support_int64_values()
        Dim cfg As config = load_config("eq=int",
                                        "cmp=int-com",
                                        "iv=int-int",
                                        "ser=int-ser",
                                        "[sec]",
                                        "v_eq@eq:4294967296=ok",
                                        "v_cmp@cmp:>4294967296=ok",
                                        "v_iv@iv:[4294967296,8589934592]=ok",
                                        "v_ser@ser:4294967296,12884901888=ok")
        Dim m As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(m, "eq", "4294967296"))
        assertion.is_true(append_variant(m, "cmp", "8589934592"))
        assertion.is_true(append_variant(m, "iv", "6442450944"))
        assertion.is_true(append_variant(m, "ser", "12884901888"))
        assertion.equal(cfg("sec", m)("v_eq", m), "ok")
        assertion.equal(cfg("sec", m)("v_cmp", m), "ok")
        assertion.equal(cfg("sec", m)("v_iv", m), "ok")
        assertion.equal(cfg("sec", m)("v_ser", m), "ok")

        Dim miss As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(miss, "eq", "4294967297"))
        assertion.is_true(append_variant(miss, "cmp", "4294967296"))
        assertion.is_true(append_variant(miss, "iv", "8589934593"))
        assertion.is_true(append_variant(miss, "ser", "8589934592"))
        assertion.equal(cfg("sec", miss)("v_eq", miss), default_str)
        assertion.equal(cfg("sec", miss)("v_cmp", miss), default_str)
        assertion.equal(cfg("sec", miss)("v_iv", miss), default_str)
        assertion.equal(cfg("sec", miss)("v_ser", miss), default_str)

        If osi.root.envs.total_physical_memory() > uint64_0 Then
            Dim host_cfg As config = load_config("[sec]", "tpm:>0$mem=ok")
            assertion.equal(host_cfg("sec")("mem"), "ok")
        End If

        Dim sv As New vector(Of pair(Of String, String))()
        assertion.is_true(append_variant(sv, "tpm", "8589934592"))
        assertion.is_true(append_variant(sv, "apm", "8589934592"))
        assertion.is_true(append_variant(sv, "tvm", "17179869184"))
        assertion.is_true(append_variant(sv, "avm", "12884901888"))
        Dim store As New osi.service.configuration.configuration(static_variants:=sv)
        Dim f As String = Path.Combine(deploys.temp_folder, guid_str().with_file_extension("ini"))
        File.WriteAllLines(f, {"[sec]",
                               "tpm:>4294967296$k1=big",
                               "tpm:>17179869184$k2=too_big",
                               "apm:8589934592$k3=exact",
                               "tvm:>8589934592$k4=vbig",
                               "avm:>8589934592$k5=vavail"})
        Using defer.to(Sub()
                           store.unload(f)
                           sleep()
                           File.Delete(f)
                       End Sub)
            If assertion.is_true(store.load(seconds_to_milliseconds(10), f)) Then
                assertion.equal(store(f)("sec")("k1"), "big")
                assertion.is_false(store(f)("sec").exists("k2"))
                assertion.equal(store(f)("sec")("k3"), "exact")
                assertion.equal(store(f)("sec")("k4"), "vbig")
                assertion.equal(store(f)("sec")("k5"), "vavail")
            End If
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
