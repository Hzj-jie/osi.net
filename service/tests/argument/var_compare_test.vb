
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.argument

Public Class var_compare_test
    Inherits [case]

    Private Shared Function run_case(ByVal left As String,
                                     ByVal right As String,
                                     ByVal exp As Int32) As Boolean
        assertion.equal_to_compare(New var(left), New var(right), exp)
        Return True
    End Function

    Private Shared Function run_case(ByVal v As String) As Boolean
        Return run_case(v, v, 0)
    End Function

    Private Shared Function equal_cases() As Boolean
        Return run_case("--a=b -cde ~fgh") AndAlso
               run_case("--a=b --c=d --e=f g h i") AndAlso
               run_case("--a=b -cde ~fgh", "-c ~fgh -d -e --a=b", 0)
    End Function

    Private Shared Function unequal_cases() As Boolean
        Return run_case("--a=b", "--A=B", 1) AndAlso
               run_case("--a=A", "--a=a", -1) AndAlso
               run_case("AAA", "aaa", -1) AndAlso
               run_case("--a=a", "--a=a -b", -1) AndAlso
               run_case("--a=a ab", "ab --a=ab", -1)
    End Function

    Private Shared Function equals_and_get_hash_code_cases() As Boolean
        Dim v1 As New var("--a=b -cde ~fgh")
        Dim v2 As New var("-c ~fgh -d -e --a=b")
        Dim v3 As New var("--a=b -cd ~fgh")
        assertion.is_true(v1.Equals(v1))
        assertion.is_true(v1.Equals(v2))
        assertion.is_true(v2.Equals(v1))
        assertion.is_true(v1.Equals(CObj(v2)))
        assertion.equal(v1.GetHashCode(), v2.GetHashCode())
        assertion.is_false(v1.Equals(v3))
        assertion.is_false(v1.Equals(CObj(v3)))
        assertion.is_false(v1.Equals(DirectCast(Nothing, var)))
        assertion.is_false(v1.Equals(DirectCast(Nothing, Object)))
        assertion.is_false(v1.Equals(CObj("not-a-var")))
        assertion.more(v1.CompareTo(CObj("not-a-var")), 0)

        Dim e1 As New var("")
        Dim e2 As New var("")
        assertion.is_true(e1.Equals(e2))
        assertion.equal(e1.GetHashCode(), e2.GetHashCode())

        Dim hs As New System.Collections.Generic.HashSet(Of var)()
        assertion.is_true(hs.Add(v1))
        assertion.is_true(hs.Contains(v2))
        assertion.is_false(hs.Contains(v3))

        Dim us As New unordered_set(Of var)()
        assertion.is_true(us.emplace(v1).second)
        assertion.not_equal(us.find(v2), us.end())
        assertion.equal(us.find(v3), us.end())
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return equal_cases() AndAlso
               unequal_cases() AndAlso
               equals_and_get_hash_code_cases()
    End Function
End Class
