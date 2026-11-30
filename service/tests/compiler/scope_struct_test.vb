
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
                                              "v.a.Inner__struct__type__id",
                                              "v.Outer__struct__type__id"))
                End If
            End Using
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
