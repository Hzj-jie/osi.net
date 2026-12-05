
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.compiler

Public MustInherit Class b2style_compile_error_test_runner
    Inherits compile_error_test_runner

    <test>
    Private Sub dollar_in_number()
        run(_b2style_test_data.errors_dollar_in_number, "nlexer", "$")
    End Sub

    <test>
    Private Sub include_needs_wraps()
        run(_b2style_test_data.errors_include_needs_wraps,
            syntaxer.debug_str("abc", "raw-name"),
            syntaxer.debug_str(".", "dot"),
            syntaxer.debug_str("h", "raw-name"))
    End Sub

    <test>
    Private Sub three_pluses()
        ' TODO: It's possible to move the longest match to the "i++ >>> + <<<" if the syntaxer_rule does not consider
        ' "i++;" but "i++" to be a sentence.
        run(_b2style_test_data.errors_three_pluses,
            syntaxer.debug_str("void", "raw-name"),
            syntaxer.debug_str("main", "raw-name"),
            syntaxer.debug_str("i", "raw-name"),
            syntaxer.debug_str("++", "self-inc"),
            syntaxer.debug_str("+", "add"))
    End Sub

    <test>
    Private Sub value_clause_struct_type_mismatch()
        run(_b2style_test_data.errors_value_clause_struct_type_mismatch, "S2", "s", "S1")
    End Sub

    <test>
    Private Sub value_clause_struct_type_mismatch2()
        run(_b2style_test_data.errors_value_clause_struct_type_mismatch2, "S2", "s", "S1")
    End Sub

    <test>
    Private Sub function_return_struct_type_mismatch()
        run(_b2style_test_data.errors_function_return_struct_type_mismatch, "S2", "f", "S1")
    End Sub

    <test>
    Private Sub function_name_ends_with_dot()
        run(_b2style_test_data.errors_function_name_ends_with_dot,
            syntaxer.debug_str("c", "raw-name"),
            syntaxer.debug_str(".", "dot"))
    End Sub

    <test>
    Private Sub missing_ending_quota()
        run(_b2style_test_data.errors_missing_ending_quota, "[nlexer]", """")
    End Sub

    <test>
    Private Sub undefined_value_clause()
        run(_b2style_test_data.errors_undefined_value_clause, "this_is_an_undefined_value_clause")
    End Sub

    <test>
    Private Sub reinterpret_cast_unknown_variable()
        run(_b2style_test_data.errors_reinterpret_cast_unknown_variable, "this_is_an_unknown_variable")
    End Sub

    <test>
    Private Sub reinterpret_cast_unknown_type()
        run(_b2style_test_data.errors_reinterpret_cast_unknown_type, "this_is_an_unknown_type")
    End Sub

    <test>
    Private Sub reinterpret_cast_heap_with_index()
        run(_b2style_test_data.errors_reinterpret_cast_heap_with_index, "s[0]")
    End Sub

    <test>
    Private Sub template_without_type_parameter()
        run(_b2style_test_data.errors_template_without_type_parameter, "ThisTemplateHasNoTypeParameter")
    End Sub

    <test>
    Private Sub class_initializer_for_non_class()
        run(_b2style_test_data.errors_class_initializer_for_non_class, "ooops_this_is_not_a_class")
    End Sub

    <test>
    Private Sub duplicate_template_type_paramters()
        run(_b2style_test_data.errors_duplicate_template_type_parameters, "T, T")
    End Sub

    <test>
    Private Sub duplicate_struct_heap_declaration()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "struct S {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  S dup_arr[2];", character.newline,
                                   "  S dup_arr[2];", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "dup_arr")
    End Sub

    <test>
    Private Sub struct_heap_declaration_with_struct_length()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "struct S {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  S bad_len;", character.newline,
                                   "  S arr[bad_len];", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "bad_len")
    End Sub

    <test>
    Private Sub invalid_string_escape()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void main() {", character.newline,
                                   "  ::b2style::std_out(""\q"");", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "\q")
    End Sub

    <test>
    Private Sub reinterpret_cast_primitive_to_struct()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "struct SomeStruct {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  int v;", character.newline,
                                   "  reinterpret_cast(v, SomeStruct);", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "v", "SomeStruct")
    End Sub

    <test>
    Private Sub reinterpret_cast_struct_to_primitive()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "struct SomeStruct {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  SomeStruct s;", character.newline,
                                   "  reinterpret_cast(s, int);", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "s")
    End Sub

    <test>
    Private Sub reinterpret_cast_mismatched_struct_fields()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "struct S1 {", character.newline,
                                   "  int a;", character.newline,
                                   "};", character.newline,
                                   "struct S2 {", character.newline,
                                   "  int b;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  S1 s;", character.newline,
                                   "  reinterpret_cast(s, S2);", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "s.b")
    End Sub

    <test>
    Private Sub reinterpret_cast_to_undefined_type_without_use()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "void main() {", character.newline,
                                   "  int x;", character.newline,
                                   "  reinterpret_cast(x, UndefinedType);", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "UndefinedType")
    End Sub

    <test>
    Private Sub three_duplicate_class_fields()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "class C {", character.newline,
                                   "  int x;", character.newline,
                                   "  int x;", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "Duplicate variable", "x")
    End Sub

    <test>
    Private Sub three_duplicate_class_methods()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "class C {", character.newline,
                                   "  void f() {}", character.newline,
                                   "  void f() {}", character.newline,
                                   "  void f() {}", character.newline,
                                   "};", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "Duplicate function", "f")
    End Sub

    <test>
    Private Sub undefined_nested_template_argument()
        Dim type_src As String = strcat("#include <b2style.h>", character.newline,
                                        "template<T> class Outer { T x; };", character.newline,
                                        "void main() { Outer<MissingTemplate<int>> x; }", character.newline)
        run(str_bytes(type_src), "MissingTemplate")

        Dim fn_src As String = strcat("#include <b2style.h>", character.newline,
                                      "template<T> void fn() {}", character.newline,
                                      "void main() { fn<MissingTemplate<int>>(); }", character.newline)
        run(str_bytes(fn_src), "MissingTemplate")
    End Sub

    <test>
    Private Sub class_inheriting_undefined_template()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "class Derived : MissingBase<int> {};", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "MissingBase")
    End Sub

    <test>
    Private Sub heap_struct_name_rejected_in_undefine_dealloc_and_casts()
        Dim header As String = strcat("#include <b2style.h>", character.newline,
                                      "struct S { int x; };", character.newline,
                                      "void main() {", character.newline,
                                      "  S arr[2];", character.newline)
        run(str_bytes(strcat(header, "  undefine(arr[0].x);", character.newline, "}", character.newline)), "arr")
        run(str_bytes(strcat(header, "  dealloc(arr[0].x);", character.newline, "}", character.newline)), "arr")
        run(str_bytes(strcat(header, "  static_cast(arr[0].x, int);", character.newline, "}", character.newline)),
            "Cannot static_cast heap element")
        run(str_bytes(strcat(header, "  reinterpret_cast(arr[0].x, int);", character.newline, "}", character.newline)),
            "Cannot reinterpret_cast heap element")
    End Sub

    <test>
    Private Sub out_of_order_typedef_cycle_fails()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "typedef B C;", character.newline,
                                   "typedef A B;", character.newline,
                                   "typedef C A;", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "Cycle typedefs detected")
    End Sub

    <test>
    Private Sub empty_struct_rejected_as_primitive_target()
        Dim header As String = strcat("#include <b2style.h>", character.newline,
                                      "struct E {};", character.newline)
        run(str_bytes(strcat(header, "void main() { E e; int x = e; }", character.newline)),
            "Failed to retrieve a primitive-type target from the r-value, received a struct?")
        run(str_bytes(strcat(header, "void main() { E e; bool b = e; }", character.newline)),
            "Failed to retrieve a primitive-type target from the r-value, received a struct?")
        run(str_bytes(strcat(header, "int f() { E e; return e; }", character.newline, "void main() { int r = f(); }", character.newline)),
            "do not expect a struct to be returned")
        run(str_bytes(strcat(header, "void main() { E e; if (e) {} }", character.newline)),
            "Condition of if cannot be a struct.")
        run(str_bytes(strcat(header, "void main() { E e; while (e) {} }", character.newline)),
            "Condition of while cannot be a struct.")
        run(str_bytes(strcat(header, "void main() { E e; for (; e; ) {} }", character.newline)),
            "Condition of for-loop cannot be a struct.")
        run(str_bytes(strcat(header, "void main() { E e; int a[e]; }", character.newline)),
            "Index or length of a heap declaration cannot be a struct.")
        run(str_bytes(strcat(header, "void main() { E e; int a[1]; int x = a[e]; }", character.newline)),
            "Index or length of a heap declaration cannot be a struct.")
    End Sub

    <test>
    Private Sub duplicate_struct_parameter_names_fail()
        Dim diff_types As String = strcat("#include <b2style.h>", character.newline,
                                          "struct A { int x; };", character.newline,
                                          "struct B { int y; };", character.newline,
                                          "void f(A a, B a) {}", character.newline,
                                          "void main() { A x; B y; f(x, y); }", character.newline)
        run(str_bytes(diff_types), "has been defined already")

        Dim same_types As String = strcat("#include <b2style.h>", character.newline,
                                          "struct A { int x; };", character.newline,
                                          "void f(A a, A a) {}", character.newline,
                                          "void main() { A x; A y; f(x, y); }", character.newline)
        run(str_bytes(same_types), "has been defined already")
    End Sub

    <test>
    Private Sub duplicate_struct_member_and_redefinition_fail()
        Dim dup_member As String = strcat("#include <b2style.h>", character.newline,
                                          "struct S { int x; int x; };", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(dup_member), "struct", "x")

        Dim dup_struct As String = strcat("#include <b2style.h>", character.newline,
                                          "struct S { int x; };", character.newline,
                                          "struct S { int y; };", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(dup_struct), "Struct type", "has been defined already")
    End Sub

    <test>
    Private Sub static_cast_requires_type_ptr_for_struct_conversions()
        Dim header As String = strcat("#include <b2style.h>", character.newline,
                                      "struct S { int x; };", character.newline)
        run(str_bytes(strcat(header, "void main() { int int_var; static_cast(int_var, S); }", character.newline)),
            "Cannot static_cast", "source must be")
        run(str_bytes(strcat(header, "void main() { string string_var; static_cast(string_var, S); }", character.newline)),
            "Cannot static_cast", "source must be")
        run(str_bytes(strcat(header, "void main() { S struct_var; static_cast(struct_var, int); }", character.newline)),
            "Cannot static_cast struct", "target must be")
        run(str_bytes(strcat(header, "void main() { S struct_var; static_cast(struct_var, string); }", character.newline)),
            "Cannot static_cast struct", "target must be")
        run(str_bytes(strcat(header, "void main() { S struct_var; static_cast(struct_var, UndefinedType); }", character.newline)),
            "Cannot static_cast struct", "target must be")
    End Sub

    Protected Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class b2style_compile_error_test
    Inherits b2style_compile_error_test_runner

    Protected Overrides Function parse(ByVal content As String) As Boolean
        Return b2style.with_default_functions().compile(content, Nothing)
    End Function

    <test>
    Private Sub cycle_typedef()
        run(_b2style_test_data.errors_cycle_typedef, "CYCLE_TYPEDEF__A", "CYCLE_TYPEDEF__C")
    End Sub

    <test>
    Private Sub reinterpret_cast_without_type_id()
        run(_b2style_test_data.errors_reinterpret_cast_without_type_id, "s.S2__struct__type__id")
    End Sub

    <test>
    Private Sub duplicate_root_variable_reports_existing_type()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "int dup_var;", character.newline,
                                   "string dup_var;", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "dup_var", "has been defined already as ::int")
    End Sub

    Private Sub New()
    End Sub
End Class
