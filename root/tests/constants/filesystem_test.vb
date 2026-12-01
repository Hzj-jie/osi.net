
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class filesystem_test
    <test>
    Private Shared Sub replace_file_extension_preserves_parent_dots_and_dotfiles()
        assertion.equal("a.txt".replace_file_extension("bin"), "a.bin")
        assertion.equal(".txt".replace_file_extension("new"), ".txt.new")
        assertion.equal("/tmp/.txt".replace_file_extension("new"), "/tmp/.txt.new")
        assertion.equal("C:\dir\.txt".replace_file_extension("new"), "C:\dir\.txt.new")
        assertion.equal("/tmp/.hidden.txt".replace_file_extension("new"), "/tmp/.hidden.new")
        assertion.equal("/tmp/v1.0/foo".replace_file_extension("txt"), "/tmp/v1.0/foo.txt")
        assertion.equal("C:\v1.0\foo".replace_file_extension("txt"), "C:\v1.0\foo.txt")
        assertion.equal("../foo".replace_file_extension("txt"), "../foo.txt")
        assertion.equal("/tmp/v1.0/foo.bar".replace_file_extension("txt"), "/tmp/v1.0/foo.txt")
        assertion.equal("".replace_file_extension("txt"), ".txt")
        assertion.equal(DirectCast(Nothing, String).replace_file_extension("txt"), ".txt")
    End Sub

    Private Sub New()
    End Sub
End Class
