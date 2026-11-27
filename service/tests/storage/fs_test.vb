
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.storage

'TODO: fs_test
Public Class fs_test

End Class

<test>
Public NotInheritable Class path_name_test
    <test>
    Private Shared Sub path_operations()
        assertion.equal("/a".combine_path("b"), "/a/b")
        assertion.equal("/a/b".parent_path(), "/a")
        assertion.equal("/a/b".last_level_name(), "b")
        Dim p As String = "/a/./b/../c"
        p.normalize_path()
        assertion.equal(p, "/a/c")
    End Sub
End Class
