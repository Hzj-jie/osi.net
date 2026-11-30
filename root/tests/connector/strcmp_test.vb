
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class strcmp_test
    <test>
    Private Shared Sub strendwith_handles_shorter_strings_and_cases()
        assertion.is_false("a".strendwith("ab"))
        assertion.is_false("".strendwith("a"))
        assertion.is_false(direct_cast(Of String)(Nothing).strendwith("a"))
        assertion.is_true("".strendwith(""))
        assertion.is_true(direct_cast(Of String)(Nothing).strendwith(Nothing))
        assertion.is_true("abc".strendwith(""))
        assertion.is_true("abc".strendwith("bc"))
        assertion.is_true("abc".strendwith("abc"))
        assertion.is_false("abc".strendwith("ab"))
        assertion.is_false("abc".strendwith("BC", True))
        assertion.is_true("abc".strendwith("BC", False))
    End Sub

    <test>
    Private Shared Sub strcmp_stringbuilder_and_string_respects_both_lengths()
        assertion.more(strcmp(New StringBuilder("abc"), 0, 3, "ab", 0, 2), 0)
        assertion.less(strcmp("ab", 0, 2, New StringBuilder("abc"), 0, 3), 0)
        assertion.less(strcmp(New StringBuilder("ab"), 0, 2, "abc", 0, 3), 0)
        assertion.more(strcmp("abc", 0, 3, New StringBuilder("ab"), 0, 2), 0)
        assertion.equal(strcmp(New StringBuilder("xxabyy"), 2, 2, "zzabww", 2, 2, True), 0)
        assertion.not_equal(strcmp(New StringBuilder("xxAByy"), 2, 2, "zzabww", 2, 2, True), 0)
        assertion.equal(strcmp(New StringBuilder("xxAByy"), 2, 2, "zzabww", 2, 2, False), 0)
        assertion.equal(strcmp("zzabww", 2, 2, New StringBuilder("xxAByy"), 2, 2, False), 0)
    End Sub

    <test>
    Private Shared Sub strchrcount_handles_nothing_empty_and_matches()
        assertion.equal(direct_cast(Of String)(Nothing).strchrcount("a"c), 0L)
        assertion.equal("".strchrcount("a"c), 0L)
        assertion.equal("xyz".strchrcount("a"c), 0L)
        assertion.equal("a".strchrcount("a"c), 1L)
        assertion.equal("xay".strchrcount("a"c), 1L)
        assertion.equal("aaa".strchrcount("a"c), 3L)
        assertion.equal("aba".strchrcount("a"c), 2L)
    End Sub

    Private Sub New()
    End Sub
End Class
