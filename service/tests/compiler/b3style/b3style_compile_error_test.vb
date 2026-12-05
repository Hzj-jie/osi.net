
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt.attributes
Imports osi.service.compiler

<test>
Public NotInheritable Class b3style_compile_error_test
    Inherits compile_error_test_runner

    <test>
    Private Sub define_class_constructor_for_non_class()
        run(_b3style_test_data.errors_define_class_constructor_for_non_class,
            b3style.class_initializer.failed_to_build_constructor_message("int", "x"))
    End Sub

    <test>
    Private Sub duplicate_root_variable_reports_existing_type()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "int dup_var;", character.newline,
                                   "string dup_var;", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "dup_var", "has been defined already as ::Integer")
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
    Private Sub calling_delegate_shadowed_by_non_delegate_fails()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "void f() {}", character.newline,
                                   "void main() {", character.newline,
                                   "  func d;", character.newline,
                                   "  d = f;", character.newline,
                                   "  {", character.newline,
                                   "    int d = 42;", character.newline,
                                   "    d();", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "AnchorRef d is not defined.")
    End Sub

    <test>
    Private Sub duplicate_function_reports_existing_return_type()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "int dup_fn() { return 1; }", character.newline,
                                   "string dup_fn() { return ""a""; }", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "dup_fn", "has been defined already with return type ::Integer")
    End Sub

    <test>
    Private Sub void_function_returning_value_fails()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "void f() { return 1; }", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "Unexpected return value of", "f")
    End Sub

    <test>
    Private Sub typedef_rejects_invalid_escape_and_blank_strings()
        For Each bad As String In {
            "typedef ""\q"" Foo;",
            "typedef int ""\q"";",
            "typedef """" Foo;",
            "typedef ""   "" Foo;",
            "typedef int """";",
            "typedef int ""   "";"
        }
            Dim src As String = strcat("#include <b2style.h>", character.newline,
                                       bad, character.newline,
                                       "void main() {}", character.newline)
            run(str_bytes(src), "typedef type string")
        Next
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
    Private Sub delegate_with_undefined_template_param()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "delegate void D(MissingTemplate<int>);", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "MissingTemplate")
    End Sub

    <test>
    Private Sub delegate_assignment_rejects_mismatched_return_type()
        Dim to_string As String = strcat("#include <b2style.h>", character.newline,
                                         "delegate string cb(int);", character.newline,
                                         "int foo(int x) { return x; }", character.newline,
                                         "void main() {", character.newline,
                                         "  cb d;", character.newline,
                                         "  d = foo;", character.newline,
                                         "}", character.newline)
        run(str_bytes(to_string), "Return type", "does not match delegate", "d")

        Dim to_void As String = strcat("#include <b2style.h>", character.newline,
                                       "delegate void cb(int);", character.newline,
                                       "int foo(int x) { return x; }", character.newline,
                                       "void main() {", character.newline,
                                       "  cb d;", character.newline,
                                       "  d = foo;", character.newline,
                                       "}", character.newline)
        run(str_bytes(to_void), "Return type", "does not match delegate", "d")
    End Sub

    <test>
    Private Sub return_outside_function_in_top_level_ifdef_fails()
        For Each stmt As String In {"return;", "return 1;"}
            Dim src As String = strcat("#include <b2style.h>", character.newline,
                                       "#define A", character.newline,
                                       "#ifdef A", character.newline,
                                       stmt, character.newline,
                                       "#endif", character.newline,
                                       "void main() {}", character.newline)
            run(str_bytes(src), "Return statement is only allowed inside a function")
        Next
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
        run(str_bytes(strcat(header, "int f() { E e; return e; }", character.newline, "void main() {}", character.newline)),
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
                                          "void main() {}", character.newline)
        run(str_bytes(diff_types), "has been defined already")

        Dim same_types As String = strcat("#include <b2style.h>", character.newline,
                                          "struct A { int x; };", character.newline,
                                          "void f(A a, A a) {}", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(same_types), "has been defined already")
    End Sub

    <test>
    Private Sub duplicate_struct_member_and_redefinition_fail()
        Dim dup_member As String = strcat("#include <b2style.h>", character.newline,
                                          "struct S { int x; int x; };", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(dup_member), "Duplicate member", "x")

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

    Protected Overrides Function parse(ByVal content As String) As Boolean
        Return b3style.with_default_functions().compile(content, Nothing)
    End Function
End Class
