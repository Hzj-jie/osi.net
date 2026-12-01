
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt

Public Class strindexof_test
    Inherits [case]

    Private Shared Function contains_any_test() As Boolean
        assertion.is_true("abc".contains_any("d", "e", "a"))
        assertion.is_true("abc".contains_any("d"c, "e"c, "a"c))
        assertion.is_true("abc".contains_any({"d"}, {"e", "a"}))
        assertion.is_true("abc".contains_any({"d"c}, {"e"c, "a"c}))
        assertion.is_false("abc".contains_any("d", "e", "f"))
        assertion.is_false("abc".contains_any("d"c, "e"c, "f"c))
        assertion.is_false("abc".contains_any({"d", "e"}, {"f"}))
        assertion.is_false("abc".contains_any({"d"c, "e"c}, {"f"c}))
        Return True
    End Function

    Private Shared Function strindexof_and_strlastindexof_case() As Boolean
        assertion.equal("abab".strindexof("ab", 1UI), 0)
        assertion.equal("abab".strindexof("ab", 2UI), 2)
        assertion.equal("abab".strindexof("ab", 3UI), npos)
        assertion.equal("aaa".strindexof("aa", 2UI), npos)
        assertion.equal("aaaa".strindexof("aa", 2UI), 2)
        assertion.equal("AbAB".strindexof("ab", 2UI, False), 2)

        assertion.equal("abab".strlastindexof("ab", 1UI), 2)
        assertion.equal("abab".strlastindexof("ab", 2UI), 0)
        assertion.equal("abab".strlastindexof("ab", 3UI), npos)
        assertion.equal("ababab".strlastindexof("ab", 3UI), 0)
        assertion.equal("xxabab".strlastindexof("ab", 2UI), 2)
        assertion.equal("ab".strlastindexof("ab", 2UI), npos)
        assertion.equal("aaa".strlastindexof("aa", 2UI), npos)
        assertion.equal("aaaa".strlastindexof("aa", 2UI), 0)
        assertion.equal("xxAbAB".strlastindexof("ab", 2UI, False), 2)
        Return True
    End Function

    Private Shared Function ordinal_matching_case() As Boolean
        Dim soft_hyphen As Char = ChrW(&HAD)
        Dim nul As Char = ChrW(0)

        assertion.equal(("a" + soft_hyphen + "b").strindexof("ab"), npos)
        assertion.equal(("a" + soft_hyphen + "b").strindexof("ab", False), npos)
        assertion.equal(("a" + soft_hyphen + "b").strlastindexof("ab"), npos)
        assertion.equal(("a" + soft_hyphen + "b").strlastindexof("ab", False), npos)

        assertion.equal(("a" + nul + "b").strindexof("ab"), npos)
        assertion.equal(("a" + nul + "b").strindexof("ab", False), npos)
        assertion.equal(("a" + nul + "b").strlastindexof("ab"), npos)
        assertion.equal(("a" + nul + "b").strlastindexof("ab", False), npos)

        assertion.equal((soft_hyphen + "ab" + soft_hyphen + "ab").strindexof("ab", 1UI), 1)
        assertion.equal((soft_hyphen + "ab" + soft_hyphen + "ab").strindexof("ab", 2UI), 4)
        assertion.equal((soft_hyphen + "ab" + soft_hyphen + "ab").strindexof("ab", 3UI), npos)
        assertion.equal((soft_hyphen + "AB" + soft_hyphen + "ab").strindexof("ab", 2UI, False), 4)
        assertion.equal((soft_hyphen + "ab" + soft_hyphen + "ab").strlastindexof("ab", 1UI), 4)
        assertion.equal((soft_hyphen + "ab" + soft_hyphen + "ab").strlastindexof("ab", 2UI), 1)
        assertion.equal((soft_hyphen + "ab" + soft_hyphen + "ab").strlastindexof("ab", 3UI), npos)
        assertion.equal((nul + "ab" + nul + "ab").strindexof("ab", 2UI), 4)
        assertion.equal((nul + "ab" + nul + "ab").strlastindexof("ab", 2UI), 1)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return contains_any_test() AndAlso
               strindexof_and_strlastindexof_case() AndAlso
               ordinal_matching_case()
    End Function
End Class
