
Imports osi.root.constants
Imports osi.root.utils
Imports osi.root.utt

Public Class valuer_create_recursively_test
    Inherits [case]

    Private Class base_class
        Public Shared x As String
        Public s As String
    End Class

    Private Class inherit_class
        Inherits base_class
        Public Shared y As String
        Public t As String
    End Class

    Private Interface test_interface
    End Interface

    Public Overrides Function run() As Boolean
        Dim v As valuer(Of String) = Nothing
        assertion.is_true(valuer.create_recursively(Of inherit_class, String)("x", v))
        assertion.is_true(v.valid())
        v.set("abc")
        assertion.equal(v.get(), "abc")
        assertion.equal(base_class.x, "abc")

        assertion.is_true(valuer.create_recursively(Of inherit_class, String)("y", v))
        assertion.is_true(v.valid())
        v.set("def")
        assertion.equal(v.get(), "def")
        assertion.equal(inherit_class.y, "def")

        assertion.is_true(valuer.try_set_recursively(Of inherit_class, String)("x", "static_base"))
        assertion.equal(valuer.get_recursively(Of inherit_class, String)("x"), "static_base")
        assertion.equal(base_class.x, "static_base")

        valuer.set_recursively(Of inherit_class, String)("y", "static_derived")
        Dim got As String = Nothing
        assertion.is_true(valuer.try_get_recursively(Of inherit_class, String)("y", got))
        assertion.equal(got, "static_derived")
        assertion.equal(inherit_class.y, "static_derived")

        assertion.is_false(valuer.create_recursively(Of test_interface, String)("missing", v))
        assertion.is_null(v)

        Dim i As New inherit_class()
        assertion.is_true(valuer.create_recursively(i, "s", v))
        assertion.is_true(v.valid())
        v.set("abc")
        assertion.equal(v.get(), "abc")
        assertion.equal(i.s, "abc")

        assertion.is_true(valuer.create_recursively(i, "t", v))
        assertion.is_true(v.valid())
        v.set("def")
        assertion.equal(v.get(), "def")
        assertion.equal(i.t, "def")
        Return True
    End Function
End Class
