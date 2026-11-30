
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class file_system_test
    <test>
    Private Shared Sub path_compare_does_not_mutate_inputs()
        Dim a As String = "a"
        Dim b As String = "b"
        Dim same_as_a As String = "./a"
        Dim r As path_compare_result = path_compare_result.both_invalid

        a.path_compare(b, r)
        assertion.equal(r, path_compare_result.left_small)
        assertion.equal(a, "a")
        assertion.equal(b, "b")

        b.path_compare(a, r)
        assertion.equal(r, path_compare_result.right_small)
        assertion.equal(b, "b")
        assertion.equal(a, "a")

        a.path_compare(same_as_a, r)
        assertion.equal(r, path_compare_result.equal)
        assertion.equal(a, "a")
        assertion.equal(same_as_a, "./a")

        assertion.equal(a.path_compare(same_as_a), 0)
        assertion.equal(a.path_compare(b), -1)
        assertion.equal(b.path_compare(a), 1)
        assertion.equal(a, "a")
        assertion.equal(b, "b")
        assertion.equal(same_as_a, "./a")

        assertion.is_true(a.path_same(same_as_a))
        assertion.is_false(a.path_same(b))
        assertion.equal(a, "a")
        assertion.equal(b, "b")
        assertion.equal(same_as_a, "./a")
    End Sub

    <test>
    Private Shared Sub path_compare_handles_invalid_paths()
        Dim valid As String = "valid_path"
        Dim invalid_null As String = Nothing
        Dim invalid_empty As String = ""
        Dim r As path_compare_result = path_compare_result.equal

        invalid_null.path_compare(valid, r)
        assertion.equal(r, path_compare_result.left_invalid)
        assertion.is_null(invalid_null)
        assertion.equal(valid, "valid_path")
        assertion.equal(invalid_null.path_compare(valid), -1)
        assertion.is_false(invalid_null.path_same(valid))

        valid.path_compare(invalid_null, r)
        assertion.equal(r, path_compare_result.right_invalid)
        assertion.equal(valid, "valid_path")
        assertion.is_null(invalid_null)
        assertion.equal(valid.path_compare(invalid_null), 1)
        assertion.is_false(valid.path_same(invalid_null))

        invalid_null.path_compare(invalid_empty, r)
        assertion.equal(r, path_compare_result.both_invalid)
        assertion.is_null(invalid_null)
        assertion.equal(invalid_empty, "")
        assertion.equal(invalid_null.path_compare(invalid_empty), 0)
        assertion.is_true(invalid_null.path_same(invalid_empty))
    End Sub

    Private Sub New()
    End Sub
End Class
