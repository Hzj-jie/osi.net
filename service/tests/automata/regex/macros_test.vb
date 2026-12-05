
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
            Return True
        End Function
    End Class
End Namespace
