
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

    Private Sub New()
    End Sub
End Class
