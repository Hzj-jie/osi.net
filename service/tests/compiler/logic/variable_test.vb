
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.compiler.logic

Namespace logic
    <test>
    Public NotInheritable Class variable_test
        <test>
        Private Shared Sub primitive()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.variable_type))
                Dim v As New vector(Of String)()
                Dim o As variable = Nothing
                assertion.is_true(variable.of("abc", v, o))
                assertion.equal(o.ToString(), "abs0")
                assertion.is_true(v.empty())
                assertion.equal(o.name, "abc")
                assertions.of(o.index).is_empty()
                assertions.of(o.size).equal(scope.current().types()(scope.type_t.variable_type))
                assertion.equal(o.type, scope.type_t.variable_type)
            End Using
        End Sub

        <test>
        Private Shared Sub heap_ptr()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.ptr_type))
                Dim v As New vector(Of String)()
                Dim o As variable = Nothing
                assertion.is_true(variable.of("abc", v, o))
                assertion.equal(o.ToString(), "abs0")
                assertion.is_true(v.empty())
                assertion.equal(o.name, "abc")
                assertions.of(o.index).is_empty()
                assertions.of(o.size).equal(sizeof_uint64)
                assertion.equal(o.type, scope.type_t.ptr_type)
            End Using
        End Sub

        <test>
        Private Shared Sub invalid_cases()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("i", scope.type_t.ptr_type))
                Dim v As New vector(Of String)()
                Dim o As variable = Nothing
                assertion.is_false(variable.of("missing", v, o))
                assertion.is_false(variable.of("abc]", v, o))
                assertion.is_false(variable.of("abc[i]x", v, o))
                assertion.is_false(variable.of("abc]d[i]", v, o))
                assertion.is_false(variable.of("abc[]", v, o))
                assertion.is_false(variable.of("abc[missing]", v, o))
                assertion.is_false(variable.of("missing[i]", v, o))
            End Using
        End Sub

        <test>
        Private Shared Sub heap()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("i", scope.type_t.ptr_type))
                Dim v As New vector(Of String)()
                Dim o As variable = Nothing
                assertion.is_true(variable.of("abc[i]", v, o))
                assertion.equal(o.ToString(), "habs2")
                assertion.array_equal(+v, {
                    "push",
                    "add abs2 abs0 abs1"})
                assertion.not_equal(o.name, "abc")
                assertions.of(o.size).equal(scope.current().types()(scope.type_t.variable_type))
                assertion.equal(o.type, scope.type_t.variable_type)

                assertions.of(o.index).has_value()
                assertion.equal((+o.index).name, "i")
                assertions.of((+o.index).index).is_empty()
                assertions.of((+o.index).size).equal(sizeof_uint64)
                assertion.equal((+o.index).type, scope.type_t.ptr_type)
            End Using
        End Sub

        <test>
        Private Shared Sub nested_heap()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("def", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("i", scope.type_t.ptr_type))
                Dim v As New vector(Of String)()
                Dim o As variable = Nothing
                assertion.is_true(variable.of("abc[def[i]]", v, o))
                assertion.equal(o.ToString(), "habs4")
                assertion.array_equal(+v, {
                    "push",
                    "add abs3 abs1 abs2",
                    "push",
                    "add abs4 abs0 habs3"})
                assertion.not_equal(o.name, "abc")
                assertions.of(o.size).equal(scope.current().types()(scope.type_t.variable_type))
                assertion.equal(o.type, scope.type_t.variable_type)

                assertions.of(o.index).has_value()
                assertion.not_equal((+o.index).name, "def")
                assertion.equal((+o.index).type, scope.type_t.variable_type)
                assertions.of((+o.index).size).equal(scope.current().types()(scope.type_t.variable_type))

                assertions.of((+o.index).index).has_value()
                assertion.equal((+(+o.index).index).name, "i")
                assertion.equal((+(+o.index).index).type, scope.type_t.ptr_type)
                assertions.of((+(+o.index).index).size).equal(sizeof_uint64)
            End Using
        End Sub

        <test>
        Private Shared Sub define_unknown_type_does_not_pollute_scope_or_emit_instructions()
            Dim v As New vector(Of String)()
            Using s As New scope()
                Dim err_log As String = error_event.capture_log(
                                            error_type.user,
                                            Sub()
                                                assertion.is_false(_define.export("foo", "unknown_type", v))
                                            End Sub)
                assertions.of(err_log).contains("Type unknown_type referred by target foo is undefined.")
                assertion.is_true(v.empty())
                assertion.is_false(s.variables().export("foo", Nothing))
            End Using
            assertion.is_true(v.empty())
        End Sub

        <test>
        Private Shared Sub define_duplicate_variable_reports_only_redefine_error()
            Dim v As New vector(Of String)()
            Using s As New scope()
                assertion.is_true(_define.export("x", scope.type_t.variable_type, v))
                assertion.equal(v.size(), uint32_1)
                Dim err_log As String = error_event.capture_log(
                                            error_type.user,
                                            Sub()
                                                assertion.is_false(_define.export("x", scope.type_t.variable_type, v))
                                            End Sub)
                assertions.of(err_log).contains("Variable x [")
                assertions.of(err_log).contains("redefined")
                assertions.of(err_log).not_contains("is undefined")
                assertion.equal(err_log.IndexOf("redefined"), err_log.LastIndexOf("redefined"))
                assertion.equal(v.size(), uint32_1)

                assertion.is_true(s.anchor_refs().decl("fn_t", scope.type_t.zero_type, {}))
                assertion.is_true(_define.export("fn", "fn_t", v))
                assertion.equal(v.size(), uint32_2)
                Dim fn_err_log As String = error_event.capture_log(
                                               error_type.user,
                                               Sub()
                                                   assertion.is_false(_define.export("fn", "fn_t", v))
                                               End Sub)
                assertions.of(fn_err_log).contains("Variable fn [")
                assertions.of(fn_err_log).contains("redefined")
                assertions.of(fn_err_log).not_contains("is undefined")
                assertion.equal(fn_err_log.IndexOf("redefined"), fn_err_log.LastIndexOf("redefined"))
                assertion.equal(v.size(), uint32_2)
            End Using
            assertion.array_equal(+v, {"push", "push", "pop", "pop"})
        End Sub

        <test>
        Private Shared Sub heap_invalid_base_does_not_leak_temp_or_instructions()
            Dim v As New vector(Of String)()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("i", scope.type_t.ptr_type))
                Dim o As variable = Nothing

                Dim empty_base_err As String = error_event.capture_log(
                    error_type.user,
                    Sub()
                        assertion.is_false(variable.of("[i]", v, o))
                    End Sub)
                assertions.of(empty_base_err).contains("[i]", "invalid")
                assertion.is_true(v.empty())

                Dim missing_base_err As String = error_event.capture_log(
                    error_type.user,
                    Sub()
                        assertion.is_false(variable.of("missing[i]", v, o))
                    End Sub)
                assertions.of(missing_base_err).contains("Variable missing is undefined.")
                assertion.is_true(v.empty())

                Dim nested_missing_err As String = error_event.capture_log(
                    error_type.user,
                    Sub()
                        assertion.is_false(variable.of("missing[abc[i]]", v, o))
                    End Sub)
                assertions.of(nested_missing_err).contains("Variable missing is undefined.")
                assertion.is_true(v.empty())

                ' Verify no stray temp variable was pushed into the scope.
                assertion.is_true(s.variables().define("next_var", scope.type_t.variable_type))
                assertion.is_true(variable.of("next_var", v, o))
                assertion.equal(o.ToString(), "abs2")
            End Using
            assertion.is_true(v.empty())
        End Sub

        <test>
        Private Shared Sub of_stack_validates_brackets_and_rejects_heap_vars()
            Using s As New scope()
                assertion.is_true(s.variables().define("abc", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("i", scope.type_t.ptr_type))
                Dim o As variable = Nothing
                assertion.is_true(variable.of_stack("abc", o))
                assertion.equal(o.name, "abc")
                assertions.of(o.index).is_empty()

                Dim undef_err As String = error_event.capture_log(
                    error_type.user,
                    Sub()
                        assertion.is_false(variable.of_stack("missing", o))
                    End Sub)
                assertions.of(undef_err).contains("Variable missing is undefined.")

                Dim heap_err As String = error_event.capture_log(
                    error_type.user,
                    Sub()
                        assertion.is_false(variable.of_stack("abc[i]", o))
                    End Sub)
                assertions.of(heap_err).contains("is not a variable on stack")

                For Each bad As String In {"abc]", "abc[0", "abc[0]x", "abc]b[0]", "[i]", "abc[]"}
                    Dim bad_err As String = error_event.capture_log(
                        error_type.user,
                        Sub()
                            assertion.is_false(variable.of_stack(bad, o), bad)
                        End Sub)
                    assertions.of(bad_err).contains("is invalid.")
                Next
            End Using
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
