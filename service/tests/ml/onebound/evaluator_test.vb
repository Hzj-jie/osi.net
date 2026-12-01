
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.ml.onebound(Of Char)

Namespace onebound
    <test>
    Public NotInheritable Class evaluator_test
        <test>
        Private Shared Sub evaluate()
            Dim e As evaluator = New evaluator(New trainer().
                                   accumulate("a"c, "n"c).
                                   accumulate("a"c, "p"c).
                                   accumulate("p"c, "p"c).
                                   accumulate("p"c, "l"c).
                                   accumulate("l"c, "e"c).
                                   dump())
            assertion.equal(e(vector.of("anapple".c_str())),
                            vector.of(vector.of("an".c_str()), vector.of("apple".c_str())))
        End Sub

        <test>
        Private Shared Sub evaluate2()
            Dim e As evaluator = New evaluator(New trainer().
                                   accumulate("a"c, "n"c).
                                   accumulate("a"c, "p"c).
                                   accumulate("p"c, "p"c).
                                   accumulate("p"c, "l"c).
                                   accumulate("l"c, "e"c).
                                   accumulate("a"c, "p"c).
                                   accumulate("p"c, "p"c).
                                   accumulate("p"c, "l"c).
                                   accumulate("l"c, "e"c).
                                   accumulate("a"c, "n"c).
                                   accumulate("n"c, "d"c).
                                   accumulate("a"c, "n"c).
                                   accumulate("o"c, "r"c).
                                   accumulate("r"c, "a"c).
                                   accumulate("a"c, "n"c).
                                   accumulate("n"c, "g"c).
                                   accumulate("g"c, "e"c).
                                   dump())
            assertion.equal(e(vector.of("anappleandanorange".c_str())),
                            vector.of(vector.of("an".c_str()),
                                      vector.of("apple".c_str()),
                                      vector.of("and".c_str()),
                                      vector.of("an".c_str()),
                                      vector.of("orange".c_str())))
        End Sub

        <test>
        Private Shared Sub evaluate3()
            Dim e As evaluator = New evaluator(New trainer().
                                   accumulate("a"c, "n"c).
                                   accumulate("a"c, "n"c).
                                   accumulate("n"c, "d"c).
                                   dump())
            assertion.equal(e(vector.of("an".c_str())),
                            vector.of(vector.of("an".c_str())))
            assertion.equal(e(vector.of("and".c_str())),
                            vector.of(vector.of("and".c_str())))
        End Sub

        <test>
        Private Shared Sub longest_sequence_limit()
            Dim m As model = New trainer().
                                 accumulate("a"c, "b"c, 0.9).
                                 accumulate("b"c, "c"c, 0.9).
                                 accumulate("c"c, "d"c, 0.9).
                                 accumulate("d"c, "e"c, 0.9).
                                 dump()
            Dim e2 As New evaluator(m, 2)
            For Each s As String In {"abcd", "abcde"}
                Dim r As vector(Of vector(Of Char)) = e2(vector.of(s.c_str()))
                Dim joined As New vector(Of Char)()
                For i As UInt32 = 0 To r.size() - uint32_1
                    assertion.less_or_equal(r(i).size(), 2UI)
                    joined.emplace_back(r(i))
                Next
                assertion.equal(New String(+joined), s)
            Next

            Dim e1 As New evaluator(m, 1)
            assertion.equal(e1(vector.of("abc".c_str())),
                            vector.of(vector.of("a".c_str()),
                                      vector.of("b".c_str()),
                                      vector.of("c".c_str())))

            For Each aff As Double In {1.0, 2.0}
                Dim strong As model = New trainer().
                                          accumulate("a"c, "b"c, aff).
                                          accumulate("b"c, "c"c, aff).
                                          accumulate("c"c, "d"c, aff).
                                          accumulate("d"c, "e"c, aff).
                                          dump()
                For Each limit As UInt32 In {1UI, 2UI}
                    Dim ev As New evaluator(strong, limit)
                    For Each s As String In {"ab", "abcd", "abcde"}
                        Dim r As vector(Of vector(Of Char)) = ev(vector.of(s.c_str()))
                        Dim joined As New vector(Of Char)()
                        For i As UInt32 = 0 To r.size() - uint32_1
                            assertion.less_or_equal(r(i).size(), limit)
                            joined.emplace_back(r(i))
                        Next
                        assertion.equal(New String(+joined), s)
                    Next
                Next
                assertion.equal((New evaluator(strong, 2))(vector.of("abcd".c_str())),
                                vector.of(vector.of("ab".c_str()), vector.of("cd".c_str())))
                assertion.equal((New evaluator(strong, 2))(vector.of("abcde".c_str())),
                                vector.of(vector.of("ab".c_str()), vector.of("cd".c_str()), vector.of("e".c_str())))
            Next

            Dim mixed As model = New trainer().
                                     accumulate("a"c, "b"c, 0.5).
                                     accumulate("b"c, "c"c, 1.0).
                                     dump()
            assertion.equal((New evaluator(mixed, 2))(vector.of("abc".c_str())),
                            vector.of(vector.of("a".c_str()), vector.of("bc".c_str())))
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
