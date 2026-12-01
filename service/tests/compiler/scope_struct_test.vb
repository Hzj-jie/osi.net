
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.compiler
Imports builders = osi.service.compiler.logic.builders

<test>
Public NotInheritable Class scope_struct_test
    <test>
    Private Shared Sub bstyle_inner_scope_struct_resolves_outer_scope_field()
        Using outer As New bstyle.scope()
            assertion.is_true(outer.structs().define(
                                  "Inner",
                                  vector.of(builders.parameter.non_ref("Integer", "x")),
                                  Sub(ByVal type As String, ByVal size As UInt32)
                                  End Sub))
            Using inner As bstyle.scope = outer.start_scope()
                assertion.is_true(inner.structs().define(
                                      "Outer",
                                      vector.of(builders.parameter.non_ref("Inner", "a")),
                                      Sub(ByVal type As String, ByVal size As UInt32)
                                      End Sub))
                Dim o As bstyle.scope.struct_def = Nothing
                assertion.is_true(inner.structs().resolve("Outer", "v", o))
                If assertion.is_not_null(o) Then
                    assertion.equal(o.nesteds().
                                      map(Function(ByVal p As builders.parameter) As String
                                              Return p.name
                                          End Function).
                                      collect_to(Of vector(Of String))(),
                                    vector.of("v.a"))
                    assertion.equal(o.primitives().
                                      map(Function(ByVal p As builders.parameter) As String
                                              Return p.name
                                          End Function).
                                      collect_to(Of vector(Of String))(),
                                    vector.of("v.a.x",
                                              "v.a.Inner__struct__type__id",
                                              "v.Outer__struct__type__id"))
                End If
            End Using
        End Using
    End Sub

    <test>
    Private Shared Sub b3style_inner_scope_struct_resolves_outer_scope_field()
        Using outer As New b3style.scope()
            assertion.is_true(outer.structs().define(
                                  "Inner",
                                  vector.of(builders.parameter.non_ref("Integer", "x")),
                                  Sub(ByVal type As String, ByVal size As UInt32)
                                  End Sub))
            Using inner As b3style.scope = outer.start_scope()
                assertion.is_true(inner.structs().define(
                                      "Outer",
                                      vector.of(builders.parameter.non_ref("Inner", "a")),
                                      Sub(ByVal type As String, ByVal size As UInt32)
                                      End Sub))
                Dim o As b3style.scope.struct_def = Nothing
                assertion.is_true(inner.structs().resolve("Outer", "v", o))
                If assertion.is_not_null(o) Then
                    assertion.equal(o.nesteds().
                                      map(Function(ByVal p As builders.parameter) As String
                                              Return p.name
                                          End Function).
                                      collect_to(Of vector(Of String))(),
                                    vector.of("v.a"))
                    assertion.equal(o.primitives().
                                      map(Function(ByVal p As builders.parameter) As String
                                              Return p.name
                                          End Function).
                                      collect_to(Of vector(Of String))(),
                                    vector.of("v.a.x",
                                              "v.a.::Inner__struct__type__id",
                                              "v.::Outer__struct__type__id"))
                End If
            End Using
        End Using
    End Sub

    <test>
    Private Shared Sub name_with_namespace_compare_and_equals_handle_null_wrong_type_and_default()
        Dim def_a As New bstyle.scope.name_with_namespace()
        Dim def_b As New bstyle.scope.name_with_namespace()
        assertion.equal(def_a.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(def_a.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.is_false(def_a.Equals(Nothing))
        assertion.is_false(def_a.Equals("wrong"))
        assertion.equal(def_a.CompareTo(def_b), 0)
        assertion.equal(def_a.CompareTo(DirectCast(def_b, Object)), 0)
        assertion.is_true(def_a.Equals(DirectCast(def_b, Object)))
        assertion.is_true(def_a.EqualsT(def_b))

        Dim a As bstyle.scope.name_with_namespace = bstyle.scope.name_with_namespace.of_global_namespace("alpha")
        Dim a2 As bstyle.scope.name_with_namespace = bstyle.scope.name_with_namespace.of_global_namespace("alpha")
        Dim b As bstyle.scope.name_with_namespace = bstyle.scope.name_with_namespace.of_global_namespace("beta")
        assertion.equal(a.CompareTo(DirectCast(Nothing, Object)), 1)
        assertion.equal(a.CompareTo(DirectCast("wrong", Object)), 1)
        assertion.is_false(a.Equals(Nothing))
        assertion.is_false(a.Equals("wrong"))
        assertion.equal(a.CompareTo(a2), 0)
        assertion.equal(a.CompareTo(DirectCast(a2, Object)), 0)
        assertion.is_true(a.Equals(DirectCast(a2, Object)))
        assertion.less(a.CompareTo(b), 0)
        assertion.more(b.CompareTo(a), 0)
        assertion.less(def_a.CompareTo(a), 0)
        assertion.more(a.CompareTo(def_a), 0)
    End Sub

    Private Sub New()
    End Sub
End Class
