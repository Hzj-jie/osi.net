
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.argument

<test>
Public NotInheritable Class filtered_var_test
    <test>
    Private Shared Sub get_filtered_values()
        Dim v As New var("--a=b -cde ~def --filtered.a=d ~filtered.efg hij klm")
        assertion.is_true(v.switch("c"))
        assertion.is_true(v.switch("d"))
        assertion.is_true(v.switch("e"))
        assertion.is_true(v.switch("def"))
        assertion.is_true(v.switch("filtered.efg"))
        assertion.equal(v("a"), "b")
        assertion.equal(v("filtered.a"), "d")
        assertion.array_equal(+(v.other_values()), {"hij", "klm"})

        Dim f As var = filtered_var.[New](v, "filtered.")
        assertion.is_false(f.switch("c"))
        assertion.is_false(f.switch("d"))
        assertion.is_false(f.switch("e"))
        assertion.is_false(f.switch("def"))
        assertion.is_false(f.switch("filtered.efg"))
        assertion.is_false(f.value("filtered.a", ""))
        assertion.is_true(f.switch("efg"))
        assertion.equal(f("a"), "d")
        assertion.array_equal(+(f.other_values()), {"hij", "klm"})
    End Sub

    <test>
    Private Shared Sub cloneable()
        Dim v As New var("--name.f=second ~name.t -case some other values")

        Dim f As var = filtered_var.[New](v, "name.")

        Dim f2 As var = Nothing
        Dim f3 As var = Nothing
        assertion.is_true(copy(f2, f))
        assertion.equal(f2("f"), "second")
        assertion.is_true(f2.switch("t"))
        assertion.is_false(f2.switch("c"))
        assertion.is_false(f2.switch("a"))
        assertion.is_false(f2.switch("s"))
        assertion.is_false(f2.switch("e"))
        assertion.array_equal(+(f2.other_values()), {"some", "other", "values"})
    End Sub

    <test>
    Private Shared Sub comparable()
        Dim v As New var("--name.a=1 --name.b=2 ~name.c ~name.d some other values")

        Dim f As var = filtered_var.[new](v, "name.")
        Dim v2 As var = f.CloneT()

        Dim expected As New var("--a=1 --b=2 ~c ~d some other values")

        assertion.equal(f, expected)
        assertion.equal(f, v2)
        assertion.equal(expected, v2)

        assertion.equal(v, v)
        assertion.equal(f, f)
        assertion.equal(v2, v2)
    End Sub

    <test>
    Private Shared Sub case_insensitive_and_skip_exact_prefix_match()
        Dim c As config = config.default()
        c.case_sensitive = False
        Dim v As New var("--Filtered.A=1 ~FILTERED.flag --other=2", c)
        Dim f As var = filtered_var.[New](v, "Filtered.")
        assertion.equal(f("a"), "1")
        assertion.equal(f("A"), "1")
        assertion.is_true(f.switch("flag"))
        assertion.is_false(f.value("other", ""))

        Dim exact As New var("--filtered.=x ~filtered.")
        Dim f_exact As var = filtered_var.[New](exact, "filtered.")
        assertion.equal(f_exact, New var())
    End Sub

    <test>
    Private Shared Sub filtered_var_bind_does_not_mutate_source_var()
        Dim v As New var("--sub.p=1 --sub.po=2 ~sub.flag")
        assertion.is_true(v.bind("sub.port"))
        assertion.equal(v("sub.port"), "1")
        assertion.is_true(v.switch("sub.flag"))

        Dim f As var = filtered_var.[New](v, "sub.")
        assertion.equal(f("port"), "1")
        assertion.is_true(f.switch("flag"))

        assertion.is_true(f.bind("port"))
        assertion.equal(f("port"), "1 2")
        assertion.equal(v("sub.port"), "1")
        assertion.is_true(v.bind("sub.port"))
        assertion.equal(v("sub.port"), "1 2")
        assertion.is_true(v.switch("sub.flag"))
        assertion.is_true(f.switch("flag"))
    End Sub

    Private Sub New()
    End Sub
End Class
