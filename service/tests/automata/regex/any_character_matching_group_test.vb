
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.automata
Imports osi.service.automata.rlexer

Namespace rlexer
    Public Class any_character_matching_group_test
        Inherits [case]

        Private Shared Function case1() As Boolean
            Dim g As New any_character_matching_group()
            Dim v As vector(Of UInt32) = Nothing
            If assertion.is_true(g.match("abc", v)) AndAlso
               assertion.is_true(Not v.null_or_empty()) AndAlso
               assertion.equal(v.size(), uint32_1) Then
                assertion.equal(v(0), uint32_1)
            End If
            Return True
        End Function

        Private Shared Function case2() As Boolean
            Dim g As New any_character_matching_group()
            assertion.is_false(g.match("", New vector(Of UInt32)()))
            Return True
        End Function

        Private Shared Function preserves_output_on_failure_case() As Boolean
            Dim sentinel As vector(Of UInt32) = vector.of(99UI)
            Dim o As vector(Of UInt32) = sentinel
            assertion.is_false(DirectCast(Nothing, matching_group).match("abc", o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false((New any_character_matching_group()).match("", o))
            assertion.reference_equal(o, sentinel)

            assertion.is_false((New string_matching_group("xyz")).match("abc", o))
            assertion.reference_equal(o, sentinel)
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Return case1() AndAlso
                   case2() AndAlso
                   preserves_output_on_failure_case()
        End Function
    End Class
End Namespace
