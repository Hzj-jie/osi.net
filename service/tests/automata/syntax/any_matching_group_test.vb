
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.automata
Imports osi.service.automata.syntaxer

Namespace syntaxer
    Public NotInheritable Class any_matching_group_test
        Inherits matching_test

        Protected Overrides Function create() As matching_test.matching_case()
            Return {New matching_case(New any_matching_group(c, 0), True, 0, {1}),
                    New matching_case(New any_matching_group(c, 0), True, 1, {0}),
                    New matching_case(New any_matching_group(c, 0), True, 2, {0, 0}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 1, {0}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 1, {1}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 1, {2}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 2, {0, 1}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 2, {1, 2}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 2, {2, 0}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 3, {0, 1, 2}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 3, {1, 2, 0}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 3, {2, 0, 1}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 4, {0, 1, 2, 0}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 4, {1, 2, 0, 1}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 4, {2, 0, 1, 2}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 4, {0, 1, 2, 0, 3}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 4, {1, 2, 0, 1, 3}),
                    New matching_case(New any_matching_group(c, {0, 1, 2}), True, 4, {2, 0, 1, 2, 3}),
                    New matching_case(New any_matching_group(c, New optional_matching_group(c, 0)), True, 0, {1}),
                    New matching_case(New any_matching_group(c, New optional_matching_group(c, 0)), True, 2, {0, 0, 1}),
                    New matching_case(New any_matching_group(c, New optional_matching_group(c, 0)), True, 2, {0, 0}),
                    New matching_case(New any_matching_group(c, New empty_matching(c)), True, 0, {0}),
                    New matching_case(New any_matching_group(c, New empty_matching(c)), True, 0, New UInt32() {})}
        End Function

        Private Shared Sub preserves_deepest_failure_across_iterations()
            Dim sc As New syntax_collection()
            Dim s_long As New syntax(sc, 10, New single_matching(sc, 0), New single_matching(sc, 1), New single_matching(sc, 2))
            Dim s_short As New syntax(sc, 11, New single_matching(sc, 0))
            Dim g As New any_matching_group(sc, New matching_group(sc, s_long, s_short))
            Dim v As vector(Of typed_word) = typed_word.fakes(0, 1, 9)
            Dim r As matching.result = g.match(v, uint32_0)
            assertion.is_true(r.succeeded())
            assertion.equal(r.suc.pos, uint32_1)
            assertion.equal(r.fal.pos, CUInt(2))
        End Sub

        Public Overrides Function run() As Boolean
            preserves_deepest_failure_across_iterations()
            Return MyBase.run()
        End Function
    End Class
End Namespace
