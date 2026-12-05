
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.interpreter.primitive
Imports osi.service.compiler.logic
Imports osi.service.math

Namespace logic
    <test>
    Public NotInheritable Class importer_test
        Private Shared Function make_case(ByVal ParamArray lines() As String) As String
            assert(Not isemptyarray(lines))
            Dim v As New vector(Of String)()
            assert(v.emplace_back(lines))
            Return v.str(newline.incode())
        End Function

        Private Shared Function make_case(ByVal result()() As Byte,
                                          ByVal ParamArray lines() As String) As pair(Of String, Byte()())
            Return pair.emplace_of(make_case(lines), result)
        End Function

        <test>
        Private Shared Function import_empty() As Boolean
            For Each s As String In {Nothing,
                                     "",
                                     "   ",
                                     vbTab & vbCrLf,
                                     "## comment",
                                     "## comment" & vbLf & "   ",
                                     "## comment" & vbCrLf & "   "}
                Dim e As executor = Nothing
                assertion.is_false(New importer().import(s, e))
                assertion.is_null(e)
            Next
            Return True
        End Function

        Private Shared ReadOnly importable_cases() As String = {
                make_case("define v type*"),
                make_case("type int 4",
                          "define v int",
                          "define s int",
                          "sizeof s v")
            }

        <test>
        Private Shared Function importable() As Boolean
            For i As UInt32 = 0 To array_size(importable_cases) - uint32_1
                Dim e As executor = Nothing
                assertion.is_true(New importer().import(importable_cases(CInt(i)), e))
                assertion.is_not_null(e)
            Next
            Return True
        End Function

        Private Shared ReadOnly not_importable_cases() As String = {
                make_case("define v type*",
                          "define v type*"),
                make_case("unknown"),
                make_case("define v unknown_type",
                          "add v v v"),
                make_case("type int 4",
                          "define len int",
                          "define_heap a unknown_type len")
            }

        <test>
        Private Shared Function not_importable() As Boolean
            For i As UInt32 = 0 To array_size(not_importable_cases) - uint32_1
                Dim e As executor = Nothing
                assertion.is_false(New importer().import(not_importable_cases(CInt(i)), e))
                assertion.is_null(e)
            Next
            Return True
        End Function

        Private Shared ReadOnly cases() As pair(Of String, Byte()()) = {
                make_case({(New big_uint(1000)).as_bytes(),
                           (New big_uint(1)).as_bytes(),
                           (New big_uint(1000)).as_bytes(),
                           (New big_uint(500500)).as_bytes(),
                           bool_bytes(False)},
                          "type int 4",
                          "type bool 1",
                          "define upper_bound int",
                          "copy_const upper_bound i1000",
                          "define 1 int",
                          "copy_const 1 i1",
                          "define i type*",
                          "define result type*",
                          "copy_const i i0",
                          "define continue bool",
                          "less continue i upper_bound",
                          "while_then continue { ",
                          "add i i 1",
                          "add result result i",
                          "less continue i upper_bound",
                          "}")
            }

        <test>
        Private Shared Function execute_cases() As Boolean
            For i As UInt32 = 0 To array_size(cases) - uint32_1
                Dim e As executor = Nothing
                If Not assertion.is_true(New importer().import(cases(CInt(i)).first, e)) OrElse
                   Not assertion.is_not_null(e) Then
                    Return False
                End If
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                For j As UInt32 = 0 To array_size(cases(CInt(i)).second) - uint32_1
                    Dim x() As Byte = Nothing
                    Try
                        x = +e.access(data_ref.abs(j))
                    Catch ex As executor_stop_error
                        assertion.is_true(False, ex)
                        Continue For
                    End Try
                    assertion.array_equal(x, cases(CInt(i)).second(CInt(j)))
                Next
            Next
            Return True
        End Function

        <test>
        Private Shared Sub float_compare_or_equal_uses_fequal()
            Dim code As String = make_case(
                "type bool 1",
                "define uninit type*",
                "define zero type*",
                strcat("copy_const zero ", (New data_block(big_udec.parse("0.0").as_bytes())).ToString()),
                "define one_half type*",
                strcat("copy_const one_half ", (New data_block(big_udec.parse("1.5").as_bytes())).ToString()),
                "define le bool",
                "define ge bool",
                "define le_rev bool",
                "define ge_rev bool",
                "define le_gt bool",
                "define ge_gt bool",
                "float_less_or_equal le uninit zero",
                "float_more_or_equal ge uninit zero",
                "float_less_or_equal le_rev zero uninit",
                "float_more_or_equal ge_rev zero uninit",
                "float_less_or_equal le_gt one_half zero",
                "float_more_or_equal ge_gt one_half zero")
            Dim e As executor = Nothing
            If Not assertion.is_true(New importer().import(code, e)) OrElse
               Not assertion.is_not_null(e) Then
                Return
            End If
            e.execute()
            assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
            assertion.is_true(e.access_as_bool(data_ref.abs(3)))
            assertion.is_true(e.access_as_bool(data_ref.abs(4)))
            assertion.is_true(e.access_as_bool(data_ref.abs(5)))
            assertion.is_true(e.access_as_bool(data_ref.abs(6)))
            assertion.is_false(e.access_as_bool(data_ref.abs(7)))
            assertion.is_true(e.access_as_bool(data_ref.abs(8)))
        End Sub

        <test>
        Private Shared Sub compare_or_equal_with_aliased_result()
            Dim one_half As String = (New data_block(big_udec.parse("1.5").as_bytes())).ToString()
            Dim code As String = make_case(
                "type int 4",
                "define a int",
                "define b int",
                "copy_const a i1",
                "copy_const b i1",
                "less_or_equal a a b",
                "define c int",
                "define d int",
                "copy_const c i1",
                "copy_const d i1",
                "more_or_equal c d c",
                "define e int",
                "copy_const e i1",
                "less_or_equal e e e",
                "define f1 type*",
                "define f2 type*",
                strcat("copy_const f1 ", one_half),
                strcat("copy_const f2 ", one_half),
                "float_less_or_equal f1 f1 f2",
                "define f3 type*",
                "define f4 type*",
                strcat("copy_const f3 ", one_half),
                strcat("copy_const f4 ", one_half),
                "float_more_or_equal f4 f3 f4",
                "define g int",
                "define h int",
                "copy_const g i2",
                "copy_const h i1",
                "less_or_equal g g h",
                "define m int",
                "define n int",
                "copy_const m i1",
                "copy_const n i2",
                "less_or_equal m m n")
            Dim e As executor = Nothing
            If Not assertion.is_true(New importer().import(code, e)) OrElse
               Not assertion.is_not_null(e) Then
                Return
            End If
            e.execute()
            assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
            assertion.is_true(e.access_as_bool(data_ref.abs(0)))
            assertion.is_true(e.access_as_bool(data_ref.abs(2)))
            assertion.is_true(e.access_as_bool(data_ref.abs(4)))
            assertion.is_true(e.access_as_bool(data_ref.abs(5)))
            assertion.is_true(e.access_as_bool(data_ref.abs(8)))
            assertion.is_false(e.access_as_bool(data_ref.abs(9)))
            assertion.is_true(e.access_as_bool(data_ref.abs(11)))
        End Sub

        <test>
        Private Shared Sub undefine_heap_then_redeclare_preserves_transferred_block()
            Dim code_stack_redeclare As String = make_case(
                "type int 4",
                "define len int",
                "copy_const len i2",
                "define idx int",
                "copy_const idx i0",
                "define outer int",
                "define read_back int",
                "start_scope {",
                "define_heap a int len",
                "copy_const a[idx] i123",
                "copy outer a",
                "undefine a",
                "define a int",
                "copy_const a i456",
                "}",
                "copy read_back outer[idx]",
                "dealloc_heap outer")
            Dim e1 As executor = Nothing
            If assertion.is_true(New importer().import(code_stack_redeclare, e1)) AndAlso
               assertion.is_not_null(e1) Then
                e1.execute()
                assertion.is_false(e1.halt(), lazier.of(AddressOf e1.halt_error))
                assertion.array_equal(+e1.access(data_ref.abs(3)), int32_bytes(123))
            End If

            Dim code_heap_redeclare As String = make_case(
                "type int 4",
                "define len int",
                "copy_const len i2",
                "define idx int",
                "copy_const idx i0",
                "define outer int",
                "define read_back int",
                "start_scope {",
                "define_heap a int len",
                "copy_const a[idx] i789",
                "copy outer a",
                "undefine a",
                "define_heap a int len",
                "copy_const a[idx] i321",
                "}",
                "copy read_back outer[idx]",
                "dealloc_heap outer")
            Dim e2 As executor = Nothing
            If assertion.is_true(New importer().import(code_heap_redeclare, e2)) AndAlso
               assertion.is_not_null(e2) Then
                e2.execute()
                assertion.is_false(e2.halt(), lazier.of(AddressOf e2.halt_error))
                assertion.array_equal(+e2.access(data_ref.abs(3)), int32_bytes(789))
                assertion.equal(assertion.catch_thrown(Of executor_stop_error)(
                                    Sub()
                                        direct_cast(Of simulator)(e2).access_heap(CULng(1) << 32)
                                    End Sub).error_type,
                                executor.error_type.heap_access_out_of_boundary)
            End If
        End Sub

        <test>
        Private Shared Sub redefine_undefined_type_fails()
            Dim code As String = make_case(
                "type int 4",
                "define x int",
                "redefine x UndefinedType")
            Dim e As executor = Nothing
            Dim err_log As String = error_event.capture_log(
                                        error_type.user,
                                        Sub()
                                            assertion.is_false(New importer().import(code, e))
                                        End Sub)
            assertions.of(err_log).contains("UndefinedType")
        End Sub

        <test>
        Private Shared Sub typed_parameters_rejects_odd_token_count()
            For Each bad As String In {
                make_case("type int 4", "callee f int ( int ) { }"),
                make_case("type int 4", "callee f int ( int a int ) { }"),
                make_case("type int 4", "callee f int ( a ) { }"),
                make_case("type int 4", "callee f int ( a int b ) { }"),
                make_case("type int 4", "callee f int ( a ) { }", "define y int")
            }
                Dim e As executor = Nothing
                assertion.is_false(New importer().import(bad, e), bad)
                assertion.is_null(e, bad)
            Next

            Dim ok As executor = Nothing
            assertion.is_true(New importer().import(make_case("type int 4", "callee f int ( a int ) { }"), ok))
            assertion.is_not_null(ok)
        End Sub

        <test>
        Private Shared Sub stack_var_operators_reject_malformed_brackets_and_heap_vars()
            For Each bad As String In {"a]", "a[0", "a[0]x", "a]b[0]", "[i]", "a[]"}
                For Each stmt As String In {strcat("undefine ", bad),
                                            strcat("redefine ", bad, " int"),
                                            strcat("dealloc_heap ", bad)}
                    Dim e As executor = Nothing
                    Dim err_log As String = error_event.capture_log(
                        error_type.user,
                        Sub()
                            assertion.is_false(New importer().import(make_case("type int 4",
                                                                               "define len int",
                                                                               "define i int",
                                                                               "define_heap a int len",
                                                                               stmt),
                                                                     e),
                                               stmt)
                        End Sub)
                    assertion.is_null(e, stmt)
                    assertions.of(err_log).contains("is invalid.")
                Next
            Next

            For Each stmt As String In {"undefine a[i]", "redefine a[i] int", "dealloc_heap a[i]"}
                Dim e As executor = Nothing
                Dim err_log As String = error_event.capture_log(
                    error_type.user,
                    Sub()
                        assertion.is_false(New importer().import(make_case("type int 4",
                                                                           "define len int",
                                                                           "define i int",
                                                                           "define_heap a int len",
                                                                           stmt),
                                                                 e),
                                           stmt)
                    End Sub)
                assertion.is_null(e, stmt)
                assertions.of(err_log).contains("is not a variable on stack")
            Next
        End Sub

        <test>
        Private Shared Sub import_preserves_output_vector_on_partial_failure()
            Dim imp As New importer()
            Dim empty_out As New vector(Of instruction_gen)()
            assertion.is_false(imp.import(vector.of("type", "int", "4", "unknown"), empty_out))
            assertion.is_true(empty_out.empty())
            assertion.is_false(imp.import(make_case("type int 4", "unknown"), empty_out))
            assertion.is_true(empty_out.empty())

            Dim existing_out As New vector(Of instruction_gen)()
            assertion.is_true(imp.import("define keep type*", existing_out))
            assertion.equal(existing_out.size(), uint32_1)
            Dim first As instruction_gen = existing_out(0)

            assertion.is_false(imp.import(vector.of("type", "int", "4", "unknown"), existing_out))
            assertion.equal(existing_out.size(), uint32_1)
            assertion.reference_equal(existing_out(0), first)

            assertion.is_false(imp.import(make_case("type int 4", "unknown"), existing_out))
            assertion.equal(existing_out.size(), uint32_1)
            assertion.reference_equal(existing_out(0), first)

            assertion.is_true(imp.import(make_case("type int 4", "define x int"), existing_out))
            assertion.equal(existing_out.size(), CUInt(3))
            assertion.reference_equal(existing_out(0), first)
        End Sub

        <test>
        Private Shared Sub type_define_reserves_zero_and_max_int32_and_allows_custom_variable_sizes()
            Using s As New scope()
                Dim t As scope.type_t = s.types()
                Dim sz As UInt32 = uint32_0

                For Each bad As pair(Of String, UInt32) In {
                    pair.emplace_of("empty", uint32_0),
                    pair.emplace_of("var_exact", CUInt(max_int32))
                }
                    assertion.is_false(t.define(bad.first, bad.second), bad.first)
                    assertion.is_false(t.retrieve(bad.first, sz), bad.first)
                Next

                assertion.is_true(t.define("t_one", uint32_1))
                assertion.is_false(t.define("t_one", uint32_1))
                assertion.is_true(t.retrieve("t_one", sz))
                assertion.equal(sz, uint32_1)
                assertion.is_false(scope.type_t.is_variable_size(sz))

                Dim max_fixed As UInt32 = CUInt(max_int32) - uint32_1
                assertion.is_true(t.define("t_max", max_fixed))
                assertion.is_false(t.define("t_max", max_fixed))
                assertion.is_true(t.retrieve("t_max", sz))
                assertion.equal(sz, max_fixed)
                assertion.is_false(scope.type_t.is_variable_size(sz))

                For Each custom_var As pair(Of String, UInt32) In {
                    pair.emplace_of("var_plus_one", CUInt(max_int32) + uint32_1),
                    pair.emplace_of("var_biguint", max_uint32 - uint32_1),
                    pair.emplace_of("var_max", max_uint32)
                }
                    assertion.is_true(t.define(custom_var.first, custom_var.second), custom_var.first)
                    assertion.is_false(t.define(custom_var.first, custom_var.second), custom_var.first)
                    assertion.is_true(t.retrieve(custom_var.first, sz), custom_var.first)
                    assertion.equal(sz, custom_var.second)
                    assertion.is_true(scope.type_t.is_variable_size(sz), custom_var.first)
                Next
            End Using

            For Each bad_src As String In {
                "type empty 0",
                "type huge 2147483647"
            }
                Dim e As executor = Nothing
                assertion.is_false(New importer().import(bad_src, e), bad_src)
                assertion.is_null(e, bad_src)
            Next

            For Each ok_src As String In {
                make_case("type custom_var 2147483648", "define v custom_var"),
                make_case("type biguint 4294967294", "define v biguint"),
                make_case("type max_var 4294967295", "define v max_var")
            }
                Dim e As executor = Nothing
                assertion.is_true(New importer().import(ok_src, e), ok_src)
                assertion.is_not_null(e, ok_src)
            Next
        End Sub

        <test>
        Private Shared Sub inline_comments_preserve_line_breaks_as_separators()
            For Each ok_src As String In {
                "type int 4##comment" & vbLf & "define x int",
                "type int 4##comment" & vbCrLf & "define x int",
                "type int 4" & vbLf & "define x int##eof",
                "type int 4##c1" & vbLf & "##c2" & vbLf & "define x int",
                "type int 4##c1" & vbCrLf & "##c2" & vbCrLf & "define x int##eof"
            }
                Dim e As executor = Nothing
                assertion.is_true(New importer().import(ok_src, e), ok_src)
                assertion.is_not_null(e, ok_src)
            Next

            Dim exec_src As String = "type int 4##t" & vbLf &
                                     "define x int##d" & vbCrLf &
                                     "copy_const x i42##eof"
            Dim exec As executor = Nothing
            If assertion.is_true(New importer().import(exec_src, exec)) AndAlso
               assertion.is_not_null(exec) Then
                exec.execute()
                assertion.is_false(exec.halt(), lazier.of(AddressOf exec.halt_error))
                assertion.array_equal(+exec.access(data_ref.abs(0)), int32_bytes(42))
            End If

            For Each comment_only As String In {
                "##only",
                "##c1" & vbLf & "##c2",
                "##c1" & vbCrLf & "##c2" & vbCrLf
            }
                Dim e As executor = Nothing
                assertion.is_false(New importer().import(comment_only, e), comment_only)
                assertion.is_null(e, comment_only)
            Next
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
