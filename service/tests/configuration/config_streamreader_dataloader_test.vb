
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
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

    Private Sub New()
    End Sub
End Class
