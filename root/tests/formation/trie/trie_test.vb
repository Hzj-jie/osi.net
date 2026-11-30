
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
