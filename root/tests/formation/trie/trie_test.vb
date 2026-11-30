
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt

<attributes.test>
Public NotInheritable Class trie_unit_test
    <attributes.test>
    Private Shared Sub max_key_values_supported()
        Dim bt As New bytetrie(Of Int32)()
        Dim k() As Byte = {&HFF, &H0, &HFF}
        assertion.is_true(bt.emplace(k, 42).second)
        Dim bit As bytetrie(Of Int32).iterator = bt.find(k)
        assertion.not_equal(bit, bt.end())
        assertion.is_true((+bit).has_value)
        assertion.equal((+bit).value, 42)

        Dim ct As New chartrie(Of Int32)()
        Dim ck As String = ChrW(65535) + "a" + ChrW(65535)
        assertion.is_true(ct.emplace(ck, 99).second)
        Dim cit As chartrie(Of Int32).iterator = ct.find(ck)
        assertion.not_equal(cit, ct.end())
        assertion.is_true((+cit).has_value)
        assertion.equal((+cit).value, 99)
    End Sub

    <attributes.test>
    Private Shared Sub clone_copies_all_entries_independently()
        Dim t As New stringtrie(Of Int32)()
        assertion.is_true(t.emplace("", 1).second)
        assertion.is_true(t.emplace("abc", 2).second)
        assertion.is_true(t.emplace("abd", 3).second)

        Dim c As stringtrie(Of Int32) = direct_cast(Of stringtrie(Of Int32))(t.Clone())
        assertion.is_not_null(c)
        assertion.equal((+c.find("")).value, 1)
        assertion.equal((+c.find("abc")).value, 2)
        assertion.equal((+c.find("abd")).value, 3)

        assertion.is_true(c.erase("abc"))
        assertion.is_true(c.emplace("xyz", 4).second)
        assertion.is_true((+t.find("abc")).has_value)
        assertion.equal((+t.find("abc")).value, 2)
        assertion.equal(t.find("xyz"), t.end())
    End Sub

    <attributes.test>
    Private Shared Sub clear_clears_root_empty_key()
        Dim t As New stringtrie(Of Int32)()
        assertion.is_true(t.emplace("", 7).second)
        assertion.is_true((+t.find("")).has_value)
        assertion.equal((+t.find("")).value, 7)

        t.clear()
        assertion.is_false((+t.find("")).has_value)
        assertion.is_true(t.emplace("", 8).second)
        assertion.equal((+t.find("")).value, 8)
    End Sub

    <attributes.test>
    Private Shared Sub chartrie_first_returns_key_string()
        Dim t As New chartrie(Of Int32)()
        assertion.is_true(t.emplace("", 1).second)
        assertion.is_true(t.emplace("hello", 2).second)
        Dim high As String = ChrW(65535) + "z"
        assertion.is_true(t.emplace(high, 3).second)

        assertion.equal(chartrie(Of Int32).first(t.find("")), "")
        assertion.equal(chartrie(Of Int32).first(t.find("hello")), "hello")
        assertion.equal(chartrie(Of Int32).first(t.find(high)), high)
        assertion.is_null(chartrie(Of Int32).first(t.end()))
    End Sub

    <attributes.test>
    Private Shared Sub rbegin_and_reverse_iteration()
        Dim empty As New stringtrie(Of Int32)()
        assertion.equal(empty.rbegin(), empty.begin())
        assertion.equal(empty.rbegin() - 1, empty.rend())

        Dim t As New stringtrie(Of Int32)()
        Dim keys() As String = {"", "a", "ab", "ac", "b", "ba", "bc"}
        For i As Int32 = 0 To array_size_i(keys) - 1
            assertion.is_true(t.emplace(keys(i), i).second)
        Next

        assertion.equal(t.rbegin(), t.find("bc"))

        Dim forward As New vector(Of String)()
        Dim it As stringtrie(Of Int32).iterator = t.begin()
        While it <> t.end()
            If (+it).has_value Then
                forward.emplace_back(stringtrie(Of Int32).first(it))
            End If
            it += 1
        End While

        Dim backward As New vector(Of String)()
        it = t.rbegin()
        While it <> t.rend()
            If (+it).has_value Then
                backward.emplace_back(stringtrie(Of Int32).first(it))
            End If
            it -= 1
        End While

        assertion.equal(forward.size(), array_size(keys))
        assertion.equal(backward.size(), forward.size())
        For i As UInt32 = 0 To forward.size() - uint32_1
            assertion.equal(forward(i), keys(CInt(i)))
            assertion.equal(backward(i), forward(forward.size() - uint32_1 - i))
        Next
    End Sub

    Private Sub New()
    End Sub
End Class

Public Class trie_test
    Inherits repeat_case_wrapper

    Public Sub New()
        MyBase.New(New trie_case(True), CULng(1000000) << (If(isreleasebuild(), 2, 0)))
    End Sub
End Class

Public Class trie_specified_test
    Inherits commandline_specified_case_wrapper

    Public Sub New()
        MyBase.New(repeat(New trie_case(True), CULng(1000000000) << (If(isreleasebuild(), 2, 0))))
    End Sub
End Class
