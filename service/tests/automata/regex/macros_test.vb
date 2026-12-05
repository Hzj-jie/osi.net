
Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.automata
Imports macros = osi.service.automata.rlexer.macros

Namespace rlexer
    Public Class macros_test
        Inherits [case]

        Private Shared ReadOnly pairs(,) As String =
            {{"\D", "[0,1,2,3,4,5,6,7,8,9]!"},
             {"\\", "\x5C"},
             {"\d", "0,1,2,3,4,5,6,7,8,9"},
             {"\d,d", "0,1,2,3,4,5,6,7,8,9,d"},
             {"", ""},
             {"abc", "abc"},
             {"\\d", "\x5Cd"},
             {"\-", "\x2D"},
             {"\*", "\x2A"},
             {"\+", "\x2B"},
             {"\d\D\\", "0,1,2,3,4,5,6,7,8,9[0,1,2,3,4,5,6,7,8,9]!\x5C"}}

        Public Overrides Function run() As Boolean
            For i As UInt32 = 0 To array_size(pairs) - uint32_1
                assertion.equal(macros.default.expand(pairs(i, 0)), pairs(i, 1))
            Next

            Dim m1 As New macros()
            m1.define(macros.default.export())
            m1.define("word", "[\w]+")
            m1.define("digit", "[\d]+")
            assertion.equal(m1.expand("\word"), "[" + macros.default.expand("\w") + "]+")
            assertion.equal(m1.expand("\digit"), "[" + macros.default.expand("\d") + "]+")
            assertion.equal(m1.expand("\w"), macros.default.expand("\w"))
            assertion.equal(m1.expand("\d"), macros.default.expand("\d"))

            Dim short_first As New macros()
            short_first.define("a", "X")
            short_first.define("ab", "YY")
            assertion.equal(short_first.expand("\ab"), "YY")
            assertion.equal(short_first.expand("\ac"), "Xc")
            assertion.equal(short_first.expand("\a\ab"), "XYY")

            Dim long_first As New macros()
            long_first.define("ab", "YY")
            long_first.define("a", "X")
            assertion.equal(long_first.expand("\ab"), "YY")
            assertion.equal(long_first.expand("\ac"), "Xc")
            assertion.equal(long_first.expand("\a\ab"), "XYY")

            Dim redef As New macros()
            redef.define("k", "first")
            assertion.equal(redef.expand("\k"), "first")
            redef.define("k", "second")
            assertion.equal(redef.expand("\k"), "second")
            Dim exported As vector(Of pair(Of String, String)) = redef.export()
            If assertion.equal(exported.size(), uint32_1) Then
                assertion.equal(exported(0).first, "k")
                assertion.equal(exported(0).second, "second")
            End If

            Dim o As String = "keep"
            Dim self_cycle As New macros()
            self_cycle.define("a", "\a")
            assertion.is_false(self_cycle.expand("\a", o))
            assertion.equal(o, "keep")

            Dim growing_cycle As New macros()
            growing_cycle.define("a", "x\a")
            assertion.is_false(growing_cycle.expand("\a", o))
            assertion.equal(o, "keep")

            Dim two_cycle As New macros()
            two_cycle.define("a", "\b")
            two_cycle.define("b", "\a")
            assertion.is_false(two_cycle.expand("\a", o))
            assertion.equal(o, "keep")

            Dim prefix_cycle As New macros()
            prefix_cycle.define("a", "\ab")
            prefix_cycle.define("ab", "\a")
            assertion.is_false(prefix_cycle.expand("\a", o))
            assertion.equal(o, "keep")

            Dim repeated As New macros()
            repeated.define("a", "X")
            assertion.is_true(repeated.expand("\a\a", o))
            assertion.equal(o, "XX")

            Dim dag As New macros()
            dag.define("a", "\b\b")
            dag.define("b", "\c")
            dag.define("c", "Z")
            assertion.is_true(dag.expand("\a", o))
            assertion.equal(o, "ZZ")

            Dim mixed As New macros()
            mixed.define("c1", "\c2")
            mixed.define("c2", "\c1")
            mixed.define("ok", "Y")
            assertion.is_true(mixed.expand("\ok", o))
            assertion.equal(o, "Y")
            o = "keep"
            assertion.is_false(mixed.expand("\c1", o))
            assertion.equal(o, "keep")
            Return True
        End Function
    End Class
End Namespace
