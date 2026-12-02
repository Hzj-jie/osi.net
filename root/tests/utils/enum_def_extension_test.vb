
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class enum_def_extension_test
    Private Enum mixed_case_enum
        FooBar = 1
        BazQux = 2
        lower_only = 3
    End Enum

    Private Enum alias_case_enum
        Alpha = 1
        AlphaAlias = 1
        Beta = 2
    End Enum

    <test>
    Private Shared Sub string_map_preserves_original_and_lowercased_names()
        Dim m As unordered_map(Of String, mixed_case_enum) = enum_def(Of mixed_case_enum).string_map()
        Dim it As unordered_map(Of String, mixed_case_enum).iterator = Nothing

        it = m.find("foobar")
        If assertion.not_equal(it, m.end()) Then
            assertion.equal((+it).second, mixed_case_enum.FooBar)
        End If
        it = m.find("FooBar")
        If assertion.not_equal(it, m.end()) Then
            assertion.equal((+it).second, mixed_case_enum.FooBar)
        End If

        it = m.find("bazqux")
        If assertion.not_equal(it, m.end()) Then
            assertion.equal((+it).second, mixed_case_enum.BazQux)
        End If
        it = m.find("BazQux")
        If assertion.not_equal(it, m.end()) Then
            assertion.equal((+it).second, mixed_case_enum.BazQux)
        End If

        it = m.find("lower_only")
        If assertion.not_equal(it, m.end()) Then
            assertion.equal((+it).second, mixed_case_enum.lower_only)
        End If

        Dim pairs() As pair(Of mixed_case_enum, String) = enum_def(Of mixed_case_enum).string_pairs()
        assertion.equal(array_size_i(pairs), 3)
        Dim seen_foo_bar As Boolean = False
        Dim seen_baz_qux As Boolean = False
        Dim seen_lower As Boolean = False
        For i As Int32 = 0 To array_size_i(pairs) - 1
            Select Case pairs(i).first
                Case mixed_case_enum.FooBar
                    assertion.equal(pairs(i).second, "FooBar")
                    seen_foo_bar = True
                Case mixed_case_enum.BazQux
                    assertion.equal(pairs(i).second, "BazQux")
                    seen_baz_qux = True
                Case mixed_case_enum.lower_only
                    assertion.equal(pairs(i).second, "lower_only")
                    seen_lower = True
                Case Else
                    assertion.is_true(False)
            End Select
        Next
        assertion.is_true(seen_foo_bar)
        assertion.is_true(seen_baz_qux)
        assertion.is_true(seen_lower)
    End Sub

    <test>
    Private Shared Sub alias_enum_exposes_all_names_in_pairs_strings_and_map()
        Dim pairs() As pair(Of alias_case_enum, String) = enum_def(Of alias_case_enum).string_pairs()
        assertion.equal(array_size_i(pairs), 3)
        Dim seen_alpha As Boolean = False
        Dim seen_alias As Boolean = False
        Dim seen_beta As Boolean = False
        For i As Int32 = 0 To array_size_i(pairs) - 1
            Select Case pairs(i).second
                Case "Alpha"
                    assertion.equal(pairs(i).first, alias_case_enum.Alpha)
                    seen_alpha = True
                Case "AlphaAlias"
                    assertion.equal(pairs(i).first, alias_case_enum.AlphaAlias)
                    seen_alias = True
                Case "Beta"
                    assertion.equal(pairs(i).first, alias_case_enum.Beta)
                    seen_beta = True
                Case Else
                    assertion.is_true(False, pairs(i).second)
            End Select
        Next
        assertion.is_true(seen_alpha)
        assertion.is_true(seen_alias)
        assertion.is_true(seen_beta)

        Dim names() As String = enum_def(Of alias_case_enum).strings()
        assertion.equal(array_size_i(names), 3)
        assertion.is_true(System.Array.IndexOf(names, "Alpha") >= 0)
        assertion.is_true(System.Array.IndexOf(names, "AlphaAlias") >= 0)
        assertion.is_true(System.Array.IndexOf(names, "Beta") >= 0)

        Dim m As unordered_map(Of String, alias_case_enum) = enum_def(Of alias_case_enum).string_map()
        For Each key As String In {"Alpha", "alpha", "AlphaAlias", "alphaalias"}
            Dim it As unordered_map(Of String, alias_case_enum).iterator = m.find(key)
            If assertion.not_equal(it, m.end(), key) Then
                assertion.equal((+it).second, alias_case_enum.Alpha, key)
            End If
        Next
        For Each key As String In {"Beta", "beta"}
            Dim it As unordered_map(Of String, alias_case_enum).iterator = m.find(key)
            If assertion.not_equal(it, m.end(), key) Then
                assertion.equal((+it).second, alias_case_enum.Beta, key)
            End If
        Next
    End Sub

    Private Sub New()
    End Sub
End Class
