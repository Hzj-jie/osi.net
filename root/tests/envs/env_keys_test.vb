
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.envs
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class env_keys_test
    <test>
    Private Shared Sub generates_all_variants_without_mutating_input_array()
        Dim pieces() As String = {"FoO", "bAr"}
        Dim expected() As String = {
            "foobar",
            "FOOBAR",
            "FooBar",
            "foo_bar",
            "FOO_BAR",
            "Foo_Bar",
            "foo-bar",
            "FOO-BAR",
            "Foo-Bar"
        }
        assertion.array_equal(env_keys(pieces), expected)
        assertion.array_equal(pieces, New String() {"FoO", "bAr"})

        Dim other() As String = {"bAr"}
        assertion.array_equal("FoO".env_keys(other), expected)
        assertion.array_equal(other, New String() {"bAr"})
    End Sub

    Private Sub New()
    End Sub
End Class
