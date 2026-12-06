
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.template
Imports osi.root.utils
Imports osi.root.utt

Public NotInheritable Class pather_test
    Inherits [case]

    Private NotInheritable Class case_result
        Public ReadOnly splitted As vector(Of String)
        Public ReadOnly normalized As String
        Public ReadOnly parent As String
        Public ReadOnly name As String

        Public Sub New(ByVal splitted As vector(Of String),
                       ByVal normalized As String,
                       ByVal parent As String,
                       ByVal name As String)
            Me.splitted = splitted
            Me.normalized = normalized
            Me.parent = parent
            Me.name = name
        End Sub
    End Class

    Private Shared ReadOnly cases As vector(Of pair(Of String, case_result))
    Private Shared ReadOnly p As pather

    Private Shared Sub add_case(ByVal path As String,
                                ByVal normalized As String,
                                ByVal parent As String,
                                ByVal name As String,
                                ByVal v() As String)
        Dim r As New vector(Of String)()
        r.emplace_back(v)
        cases.emplace_back(pair.emplace_of(path, New case_result(r, normalized, parent, name)))
    End Sub

    Shared Sub New()
        p = pather.default

        cases = New vector(Of pair(Of String, case_result))()

        add_case("/",
                 "/",
                 Nothing,
                 Nothing,
                 {""})
        add_case("c:\windows\",
                 "c:/windows",
                 "c:",
                 "windows",
                 {"c:",
                  "windows"})
        add_case("c:\windows\.\",
                 "c:/windows",
                 "c:",
                 "windows",
                 {"c:",
                  "windows"})
        add_case("c:\windows\.",
                 "c:/windows",
                 "c:",
                 "windows",
                 {"c:",
                  "windows"})
        add_case("c:\windows\..\abc.txt",
                 "c:/abc.txt",
                 "c:",
                 "abc.txt",
                 {"c:",
                  "abc.txt"})
        add_case("..\windows\",
                 "../windows",
                 "..",
                 "windows",
                 {"..",
                  "windows"})
        add_case("..\windows\.",
                 "../windows",
                 "..",
                 "windows",
                 {"..",
                  "windows"})
        add_case(".\windows\",
                 "./windows",
                 ".",
                 "windows",
                 {".",
                  "windows"})
        add_case("/dev/../dev/./mnt/",
                 "/dev/mnt",
                 "/dev",
                 "mnt",
                 {"",
                  "dev",
                  "mnt"})
        add_case("./dev/../dev/./mnt",
                 "./dev/mnt",
                 "./dev",
                 "mnt",
                 {".",
                  "dev",
                  "mnt"})
        add_case("/dev/../dev/././././/mnt/",
                 "/dev/mnt",
                 "/dev",
                 "mnt",
                 {"",
                  "dev",
                  "mnt"})
        add_case("./dev/../bin/../usr//local/././sbin/*",
                 "./usr/local/sbin/*",
                 "./usr/local/sbin",
                 "*",
                 {".",
                  "usr",
                  "local",
                  "sbin",
                  "*"})
        add_case("../..",
                 "../..",
                 "../../..",
                 "..",
                 {"..",
                  ".."})
        add_case("/..",
                 "/",
                 Nothing,
                 Nothing,
                 {""})
        add_case("/a/../../b",
                 "/b",
                 "/",
                 "b",
                 {"",
                  "b"})
        add_case("a/..",
                 ".",
                 "..",
                 Nothing,
                 {"."})
        add_case("./..",
                 "..",
                 "../..",
                 "..",
                 {".."})
    End Sub

    Private Shared Function run_cases() As Boolean
        For i As UInt32 = 0 To cases.size() - uint32_1
            Dim r1 As ref(Of String) = Nothing
            Dim r2 As ref(Of vector(Of String)) = Nothing
            Dim r3 As String = Nothing

            r1 = New ref(Of String)()
            assertion.is_true(p(cases(i).first, r1), cases(i).first)
            assertion.equal(+r1, cases(i).second.normalized, cases(i).first)

            r2 = New ref(Of vector(Of String))()
            assertion.is_true(p(cases(i).first, r2), cases(i).first)
            assertion.equal(+r2, cases(i).second.splitted, cases(i).first)

            If cases(i).second.parent Is Nothing Then
                assertion.is_false(p.parent_path(cases(i).first, Nothing), cases(i).first)
            Else
                r3 = Nothing
                assertion.is_true(p.parent_path(cases(i).first, r3), cases(i).first)
                assertion.equal(r3, cases(i).second.parent, cases(i).first)
            End If

            If cases(i).second.name Is Nothing Then
                assertion.is_false(p.last_level_name(cases(i).first, Nothing), cases(i).first)
            Else
                r3 = Nothing
                assertion.is_true(p.last_level_name(cases(i).first, r3), cases(i).first)
                assertion.equal(r3, cases(i).second.name, cases(i).first)
            End If
        Next
        Return True
    End Function

    Private Shared Function directory_name_cases() As Boolean
        assertion.equal(p.directory_name("/a/"), "/a/")
        assertion.equal(p.directory_name("/a"), "/a/")
        assertion.equal(p.directory_name("a"), "a/")
        assertion.equal(p.directory_name("\a\"), "\a\")
        assertion.equal(p.directory_name("\a"), "\a/")
        assertion.equal(p.directory_name("a/"), "a/")
        assertion.equal(p.directory_name("a\"), "a\")
        assertion.equal(p.directory_name(""), "")
        Return True
    End Function

    Private Shared Function relative_path_cases() As Boolean
        Dim r As Action(Of String, String, String) = Sub(ByVal root As String, ByVal path As String, ByVal exp As String)
                                                         Dim o As String = Nothing
                                                         assertion.is_true(p.relative_path(root, path, o))
                                                         assertion.equal(o, exp)
                                                     End Sub

        r("c:", "c:\a\b/c.txt", "a/b/c.txt")
        r("c:/a\", "c:\a\b/c.txt", "b/c.txt")
        r("c:\", "d:\a\b\c.txt", "d:/a/b/c.txt")
        r("/", "/", "")
        r("/a", "/a", "")
        r("/a/", "/a", "")
        r("/a/b/..", "/a/.", "")
        r("c:/a\", "c:\a", "")
        r("c:", "c:\", "")
        r("/a", "/ab/c", "/ab/c")

        Dim kept As String = "keep"
        assertion.is_false(p.relative_path("", "/a", kept))
        assertion.equal(kept, "keep")
        assertion.is_false(p.relative_path("/a", "", kept))
        assertion.equal(kept, "keep")
        assertion.is_false(p.relative_path(Nothing, "/a", kept))
        assertion.equal(kept, "keep")
        assertion.is_false(p.relative_path("/a", Nothing, kept))
        assertion.equal(kept, "keep")

        Dim soft_hyphen As Char = ChrW(&HAD)
        r("/a" + soft_hyphen + soft_hyphen + "b", "/ab/c", "/ab/c")
        r("/a" + soft_hyphen + soft_hyphen + "b", "/ab/c/defg", "/ab/c/defg")
        r("/a" + soft_hyphen + "b", "/a" + soft_hyphen + "b/c", "c")

        Return True
    End Function

    Private Shared Function normalize_and_split_reuse_and_aliasing_cases() As Boolean
        Dim o As vector(Of String) = vector.of("stale1", "stale2", "stale3")
        assertion.is_true(p.split("/..", o))
        assertion.equal(o, vector.of(""))

        o = vector.of("stale1", "stale2")
        assertion.is_true(p.split("a/..", o))
        assertion.equal(o, vector.of("."))

        o = vector.of("stale1", "stale2")
        assertion.is_true(p.split("./..", o))
        assertion.equal(o, vector.of(".."))

        o = vector.of("stale1", "stale2")
        assertion.is_true(p.split("/c/d", o))
        assertion.equal(o, vector.of("", "c", "d"))

        o = vector.of("stale1", "stale2")
        assertion.is_true(p.normalize({"", "x", "..", "y"}, o))
        assertion.equal(o, vector.of("", "y"))

        Dim aliased1 As vector(Of String) = vector.of("", "a", "b", "..", "c")
        assertion.is_true(p.normalize(aliased1, aliased1))
        assertion.equal(aliased1, vector.of("", "a", "c"))

        Dim aliased2 As vector(Of String) = vector.of("a", "..")
        assertion.is_true(p.normalize(aliased2, aliased2))
        assertion.equal(aliased2, vector.of("."))

        Dim sentinel As vector(Of String) = vector.of("keep")
        o = sentinel
        assertion.is_false(p.normalize(DirectCast(Nothing, String()), o))
        assertion.reference_equal(o, sentinel)
        assertion.is_false(p.normalize(New String() {}, o))
        assertion.reference_equal(o, sentinel)
        assertion.is_false(p.normalize(DirectCast(Nothing, vector(Of String)), o))
        assertion.reference_equal(o, sentinel)
        assertion.is_false(p.normalize(New vector(Of String)(), o))
        assertion.reference_equal(o, sentinel)
        Return True
    End Function

    Private NotInheritable Class double_colon_separators
        Inherits _strings

        Private Shared ReadOnly r() As String = {"::"}

        Protected Overrides Function at() As String()
            Return r
        End Function
    End Class

    Private NotInheritable Class double_colon_pather
        Inherits pather(Of double_colon_separators,
                           pather.default_this_level_paths,
                           pather.default_parent_level_paths)

        Public Shared Shadows ReadOnly [default] As double_colon_pather = New double_colon_pather()

        Private Sub New()
        End Sub
    End Class

    Private Shared Function multi_char_separator_cases() As Boolean
        Dim mp As double_colon_pather = double_colon_pather.default
        assertion.equal(mp.directory_name("a::"), "a::")
        assertion.equal(mp.directory_name("a:"), "a:::")
        assertion.equal(mp.directory_name("::"), "::")
        assertion.equal(mp.directory_name(""), "")
        assertion.equal(mp.directory_name("a"), "a::")

        Dim r As Action(Of String, String, String) = Sub(ByVal root As String, ByVal path As String, ByVal exp As String)
                                                         Dim o As String = Nothing
                                                         assertion.is_true(mp.relative_path(root, path, o))
                                                         assertion.equal(o, exp)
                                                     End Sub
        r("::", "::a", "a")
        r("::a", "::a::b", "b")
        r("::a", "::ab::c", "::ab::c")
        r("::a::", "::a", "")
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Return run_cases() AndAlso
               directory_name_cases() AndAlso
               relative_path_cases() AndAlso
               normalize_and_split_reuse_and_aliasing_cases() AndAlso
               multi_char_separator_cases()
    End Function
End Class
