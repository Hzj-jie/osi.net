
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument

<test>
Public Class var_test
    <test>
    Private Shared Sub parse_empty_vector_and_empty_string_clears_state()
        Dim v As New var("--a=1 extra")
        assertion.equal(v("a"), "1")
        assertion.is_false(v.other_values().empty())

        v.parse(New vector(Of pair(Of String, String))())
        assertion.is_false(v.value("a", ""))
        assertion.is_true(v.other_values().empty())

        v.parse("--b=2 foo")
        assertion.equal(v("b"), "2")
        v.parse("")
        assertion.is_false(v.value("b", ""))
        assertion.is_true(v.other_values().empty())

        v.parse("--c=3 bar")
        assertion.equal(v("c"), "3")
        v.parse(DirectCast(Nothing, String))
        assertion.is_false(v.value("c", ""))
        assertion.is_true(v.other_values().empty())
    End Sub

    <test>
    Private Shared Sub parse_clears_binded()
        Dim v As New var("--f=1")
        assertion.is_true(v.bind("first"))
        assertion.equal(v("first"), "1")

        v.parse("")
        assertion.is_false(v.value("first", ""))

        v.parse("--f=1")
        assertion.is_true(v.bind("first"))
        assertion.equal(v("first"), "1")
        v.parse(New vector(Of pair(Of String, String))())
        assertion.is_false(v.value("first", ""))

        v.parse("--f=1")
        assertion.is_true(v.bind("first"))
        assertion.equal(v("first"), "1")
        v.parse("--other=2")
        assertion.is_false(v.value("first", ""))
        assertion.equal(v("other"), "2")
    End Sub

    <test>
    Private Shared Sub switcher_value_clears_output_parameter()
        Dim v As New var("~flag -f")
        Dim s As String = "stale"
        assertion.is_true(v.value("flag", s))
        assertion.is_null(s)

        s = "stale"
        assertion.is_true(v.value("f", s))
        assertion.is_null(s)
    End Sub

    <test>
    Private Shared Sub bind_preserves_switcher_semantics()
        Dim v As New var("~t -f")
        assertion.is_true(v.bind("third", "flag"))
        assertion.is_true(v.switch("third"))
        assertion.is_null(v("third"))
        Dim s As String = "stale"
        assertion.is_true(v.value("third", s))
        assertion.is_null(s)
        assertion.is_true(v.switch("flag"))
        assertion.is_null(v("flag"))

        Dim v2 As New var("--a=1 ~ab")
        assertion.is_true(v2.bind("abc"))
        assertion.equal(v2("abc"), "1")
        assertion.is_true(v2.bind("abc"))
        assertion.is_true(v2.switch("abc"))
        assertion.is_null(v2("abc"))

        Dim v3 As New var("~a --ab=1")
        assertion.is_true(v3.bind("abc"))
        assertion.is_true(v3.switch("abc"))
        assertion.is_null(v3("abc"))
        assertion.is_true(v3.bind("abc"))
        assertion.is_true(v3.switch("abc"))
        assertion.is_null(v3("abc"))
    End Sub

    <test>
    Private Shared Sub to_string_includes_binded()
        Dim v As New var("--f=second ~t --u=unbound ~s extra1 extra2")
        assertion.is_true(v.bind("first", "third"))

        Dim str As String = v.ToString()
        Dim round_trip As New var(str)
        assertion.equal(round_trip("first"), "second")
        assertion.is_true(round_trip.switch("third"))
        assertion.is_null(round_trip("third"))
        assertion.equal(round_trip("u"), "unbound")
        assertion.is_true(round_trip.switch("s"))
        assertion.is_null(round_trip("s"))
        assertion.is_false(round_trip.value("f", ""))
        assertion.is_false(round_trip.switch("t"))
        assertion.array_equal(+(round_trip.other_values()), {"extra1", "extra2"})
    End Sub

    <test>
    Private Shared Sub case_insensitive_arg_prefix()
        Dim c As config = config.default()
        c.case_sensitive = False
        c.arg_prefix = "/arg:"
        Dim v As New var("/ARG:Key=Val", c)
        assertion.equal(v("key"), "Val")
        assertion.equal(v("KEY"), "Val")
        assertion.is_true(v.other_values().empty())
    End Sub

    <test>
    Private Shared Sub cloneable()
        Dim v As New var("--f=second ~t -case some other values")
        assertion.equal(v("f"), "second")
        assertion.is_true(v.switch("t"))
        v.bind("first", "third")
        assertion.is_false(v.value("f", ""))  ' raw values have been removed
        assertion.equal(v("first"), "second")
        assertion.is_false(v.switch("t"))                 ' raw values have been removed.
        assertion.is_true(v.switch("third"))
        assertion.is_true(v.switch("c"))
        assertion.is_true(v.switch("a"))
        assertion.is_true(v.switch("s"))
        assertion.is_true(v.switch("e"))
        assertion.array_equal(+(v.other_values()), {"some", "other", "values"})

        Dim v2 As var = Nothing
        assertion.is_true(copy(v2, v))
        assertion.is_false(v2.value("f", ""))   ' raw values have been removed.
        assertion.equal(v2("first"), "second")
        assertion.is_false(v.switch("t"))                 ' raw values have been removed.
        assertion.is_true(v2.switch("third"))
        assertion.is_true(v2.switch("c"))
        assertion.is_true(v2.switch("a"))
        assertion.is_true(v2.switch("s"))
        assertion.is_true(v2.switch("e"))
        assertion.array_equal(+(v2.other_values()), {"some", "other", "values"})
    End Sub

    <test>
    Private Shared Sub empty_key_arg_goes_to_other_values_and_bare_arg_works()
        Dim v As New var("--=val --=")
        assertion.array_equal(+(v.other_values()), {"--=val", "--="})
        assertion.is_false(v.value("", ""))
        assertion.is_false(v.defined(""))

        Dim v2 As New var("--name")
        Dim s As String = "stale"
        assertion.is_true(v2.value("name", s))
        assertion.equal(s, "")
        assertion.is_true(v2.switch("name"))
        assertion.is_true(v2.other_values().empty())
    End Sub

    <test>
    Private Shared Sub switcher_takes_precedence_regardless_of_order()
        For Each cmd As String In {"--foo=bar ~foo", "~foo --foo=bar", "--foo=bar ~foo --foo=baz"}
            Dim v As New var(cmd)
            assertion.is_true(v.switch("foo"), cmd)
            assertion.is_null(v("foo"), cmd)
            Dim s As String = "stale"
            assertion.is_true(v.value("foo", s), cmd)
            assertion.is_null(s, cmd)
        Next

        For Each cmd As String In {"--a=bar -a", "-a --a=bar", "--a=bar -a --a=baz"}
            Dim v As New var(cmd)
            assertion.is_true(v.switch("a"), cmd)
            assertion.is_null(v("a"), cmd)
            Dim s As String = "stale"
            assertion.is_true(v.value("a", s), cmd)
            assertion.is_null(s, cmd)
        Next
    End Sub

    <test>
    Private Shared Sub switch_validates_boolean_values()
        For Each cmd As String In {"--flag=true", "--flag=TRUE", "--flag=1", "--flag=yes", "--flag=YES", "--flag", "~flag"}
            Dim v As New var(cmd)
            Dim o As Boolean = False
            assertion.is_true(v.switch("flag", o), cmd)
            assertion.is_true(o, cmd)
            assertion.is_true(v.switch("flag"), cmd)
            assertion.is_false(v.reverse_switch("flag"), cmd)
        Next

        For Each cmd As String In {"--flag=false", "--flag=FALSE", "--flag=0", "--flag=no", "--flag=NO"}
            Dim v As New var(cmd)
            Dim o As Boolean = True
            assertion.is_true(v.switch("flag", o), cmd)
            assertion.is_false(o, cmd)
            assertion.is_false(v.switch("flag"), cmd)
            assertion.is_true(v.reverse_switch("flag"), cmd)
        Next

        For Each cmd As String In {"--flag=invalid", "--flag=", "--flag=2", "--flag=maybe"}
            Dim v As New var(cmd)
            Dim o_true As Boolean = True
            assertion.is_false(v.switch("flag", o_true), cmd)
            assertion.is_true(o_true, cmd)
            Dim o_false As Boolean = False
            assertion.is_false(v.switch("flag", o_false), cmd)
            assertion.is_false(o_false, cmd)
            assertion.is_false(v.switch("flag"), cmd)
            assertion.is_false(v.reverse_switch("flag"), cmd)
        Next
    End Sub

    <test>
    Private Shared Sub numeric_value_overloads_preserve_output_on_failure()
        Dim v As New var("--bad=not-a-number --over=999999999999999999999999999999999999999 --badf=1.2.3 --ok=42 --neg=-7 --flt=2.5")

        Dim sb As SByte = 11
        assertion.is_false(v.value("bad", sb))
        assertion.equal(sb, CSByte(11))
        assertion.is_false(v.value("over", sb))
        assertion.equal(sb, CSByte(11))
        assertion.is_false(v.value("missing", sb))
        assertion.equal(sb, CSByte(11))
        assertion.is_true(v.value("neg", sb))
        assertion.equal(sb, CSByte(-7))

        Dim b As Byte = 12
        assertion.is_false(v.value("bad", b))
        assertion.equal(b, CByte(12))
        assertion.is_false(v.value("over", b))
        assertion.equal(b, CByte(12))
        assertion.is_false(v.value("missing", b))
        assertion.equal(b, CByte(12))
        assertion.is_true(v.value("ok", b))
        assertion.equal(b, CByte(42))

        Dim i16 As Int16 = 13
        assertion.is_false(v.value("bad", i16))
        assertion.equal(i16, CShort(13))
        assertion.is_false(v.value("over", i16))
        assertion.equal(i16, CShort(13))
        assertion.is_false(v.value("missing", i16))
        assertion.equal(i16, CShort(13))
        assertion.is_true(v.value("neg", i16))
        assertion.equal(i16, CShort(-7))

        Dim u16 As UInt16 = 14
        assertion.is_false(v.value("bad", u16))
        assertion.equal(u16, CUShort(14))
        assertion.is_false(v.value("over", u16))
        assertion.equal(u16, CUShort(14))
        assertion.is_false(v.value("missing", u16))
        assertion.equal(u16, CUShort(14))
        assertion.is_true(v.value("ok", u16))
        assertion.equal(u16, CUShort(42))

        Dim i32 As Int32 = 15
        assertion.is_false(v.value("bad", i32))
        assertion.equal(i32, 15)
        assertion.is_false(v.value("over", i32))
        assertion.equal(i32, 15)
        assertion.is_false(v.value("missing", i32))
        assertion.equal(i32, 15)
        assertion.is_true(v.value("neg", i32))
        assertion.equal(i32, -7)

        Dim u32 As UInt32 = 16
        assertion.is_false(v.value("bad", u32))
        assertion.equal(u32, CUInt(16))
        assertion.is_false(v.value("over", u32))
        assertion.equal(u32, CUInt(16))
        assertion.is_false(v.value("missing", u32))
        assertion.equal(u32, CUInt(16))
        assertion.is_true(v.value("ok", u32))
        assertion.equal(u32, CUInt(42))

        Dim i64 As Int64 = 17
        assertion.is_false(v.value("bad", i64))
        assertion.equal(i64, 17L)
        assertion.is_false(v.value("over", i64))
        assertion.equal(i64, 17L)
        assertion.is_false(v.value("missing", i64))
        assertion.equal(i64, 17L)
        assertion.is_true(v.value("neg", i64))
        assertion.equal(i64, -7L)

        Dim u64 As UInt64 = 18
        assertion.is_false(v.value("bad", u64))
        assertion.equal(u64, CULng(18))
        assertion.is_false(v.value("over", u64))
        assertion.equal(u64, CULng(18))
        assertion.is_false(v.value("missing", u64))
        assertion.equal(u64, CULng(18))
        assertion.is_true(v.value("ok", u64))
        assertion.equal(u64, CULng(42))

        Dim sng As Single = 19.5F
        assertion.is_false(v.value("bad", sng))
        assertion.equal(sng, 19.5F)
        assertion.is_false(v.value("badf", sng))
        assertion.equal(sng, 19.5F)
        assertion.is_false(v.value("missing", sng))
        assertion.equal(sng, 19.5F)
        assertion.is_true(v.value("flt", sng))
        assertion.equal(sng, 2.5F)

        Dim dbl As Double = 20.5
        assertion.is_false(v.value("bad", dbl))
        assertion.equal(dbl, 20.5)
        assertion.is_false(v.value("badf", dbl))
        assertion.equal(dbl, 20.5)
        assertion.is_false(v.value("missing", dbl))
        assertion.equal(dbl, 20.5)
        assertion.is_true(v.value("flt", dbl))
        assertion.equal(dbl, 2.5)

        Dim dec As Decimal = 21.5D
        assertion.is_false(v.value("bad", dec))
        assertion.equal(dec, 21.5D)
        assertion.is_false(v.value("over", dec))
        assertion.equal(dec, 21.5D)
        assertion.is_false(v.value("missing", dec))
        assertion.equal(dec, 21.5D)
        assertion.is_true(v.value("flt", dec))
        assertion.equal(dec, 2.5D)
    End Sub

    <test>
    Private Shared Sub to_string_preserves_bare_valueless_args()
        Dim bare As New var("--flag")
        assertion.equal(bare.ToString(), "--flag")
        Dim bare_rt As New var(bare.ToString())
        assertion.equal(bare_rt, bare)
        assertion.is_true(bare_rt.switch("flag"))

        Dim empty_val As New var("--flag=")
        assertion.equal(empty_val.ToString(), "--flag=")
        Dim empty_rt As New var(empty_val.ToString())
        assertion.equal(empty_rt, empty_val)
        assertion.is_false(empty_rt.switch("flag"))

        Dim mixed As New var("--flag --flag=1 --flag=")
        assertion.equal(New var(mixed.ToString()), mixed)

        Dim bound As New var("--f")
        assertion.is_true(bound.bind("flag"))
        assertion.equal(bound.ToString(), "--flag")
        assertion.is_true((New var(bound.ToString())).switch("flag"))

        Dim c As config = config.default()
        c.arg_prefix = "/arg:"
        Dim custom As New var("/arg:flag", c)
        assertion.equal(custom.ToString(), "/arg:flag")
        Dim custom_rt As New var(custom.ToString(), c)
        assertion.equal(custom_rt, custom)
        assertion.is_true(custom_rt.switch("flag"))
    End Sub

    <test>
    Private Shared Sub create_full_switcher_uses_first_prefix_char()
        assertion.equal(config.default().create_full_switcher("flag"), "~flag")

        Dim c As config = config.default()
        c.full_switcher_prefix = "~+"
        assertion.equal(c.create_full_switcher("flag"), "~flag")

        Dim v As New var("~flag +other", c)
        Dim rt As New var(v.ToString(), c)
        assertion.equal(rt, v)
        assertion.is_true(rt.switch("flag"))
        assertion.is_true(rt.switch("other"))
        assertion.is_false(rt.switch("+flag"))
        assertion.is_false(rt.switch("+other"))
    End Sub

    Private Sub New()
    End Sub
End Class
