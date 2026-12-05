
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.compiler

<test>
Public NotInheritable Class bstyle_compile_error_test
    Inherits compile_error_test_runner

    <test>
    Private Sub errors_dot_is_disallowed_as_the_end_of_name()
        run(_bstyle_test_data.errors_dot_is_disallowed_as_the_end_of_name,
            "[syntaxer]",
            syntaxer.debug_str("x", "raw-name"),
            syntaxer.debug_str(".", "dot"))
    End Sub

    <test>
    Private Sub invalid_string_escape()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "void print(string i) {", character.newline,
                                   "  string temp;", character.newline,
                                   "  logic ""interrupt stdout i temp"";", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  print(""\q"");", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "\q")
    End Sub

    <test>
    Private Sub reinterpret_cast_invalid_struct_and_type()
        Dim p2s As String = strcat("#include <bstyle.h>", character.newline,
                                   "struct SomeStruct {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  int v;", character.newline,
                                   "  reinterpret_cast(v, SomeStruct);", character.newline,
                                   "}", character.newline)
        run(str_bytes(p2s), "v", "SomeStruct")

        Dim s2p As String = strcat("#include <bstyle.h>", character.newline,
                                   "struct SomeStruct {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  SomeStruct s;", character.newline,
                                   "  reinterpret_cast(s, int);", character.newline,
                                   "}", character.newline)
        run(str_bytes(s2p), "s")

        Dim undef As String = strcat("#include <bstyle.h>", character.newline,
                                     "void main() {", character.newline,
                                     "  int x;", character.newline,
                                     "  reinterpret_cast(x, UndefinedType);", character.newline,
                                     "}", character.newline)
        run(str_bytes(undef), "UndefinedType")
    End Sub

    <test>
    Private Sub calling_delegate_shadowed_by_non_delegate_fails()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "void f() {}", character.newline,
                                   "void main() {", character.newline,
                                   "  func d;", character.newline,
                                   "  d = f;", character.newline,
                                   "  {", character.newline,
                                   "    int d;", character.newline,
                                   "    d = 42;", character.newline,
                                   "    d();", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        run(str_bytes(src), "AnchorRef d is not defined.")
    End Sub

    <test>
    Private Sub duplicate_function_reports_existing_return_type()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "int dup_fn() { int r; return r; }", character.newline,
                                   "string dup_fn() { string r; return r; }", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "dup_fn", "has been defined already with return type Integer")
    End Sub

    <test>
    Private Sub void_function_returning_value_fails()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "void f() { return 1; }", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "Unexpected return value of", "f")
    End Sub

    <test>
    Private Sub static_cast_rejects_undefined_and_heap_element()
        Dim undef As String = strcat("#include <bstyle.h>", character.newline,
                                     "void main() {", character.newline,
                                     "  static_cast(missing_var, type_ptr);", character.newline,
                                     "}", character.newline)
        run(str_bytes(undef), "missing_var")

        Dim heap_elem As String = strcat("#include <bstyle.h>", character.newline,
                                         "struct Pair { int a; };", character.newline,
                                         "void main() {", character.newline,
                                         "  type_ptr p[1];", character.newline,
                                         "  static_cast(p[0], Pair);", character.newline,
                                         "}", character.newline)
        run(str_bytes(heap_elem), "Cannot static_cast heap element")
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
            Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                       bad, character.newline,
                                       "void main() {}", character.newline)
            run(str_bytes(src), "typedef type string")
        Next
    End Sub

    <test>
    Private Sub delegate_assignment_rejects_mismatched_return_type()
        Dim to_string As String = strcat("#include <bstyle.h>", character.newline,
                                         "delegate string cb(int);", character.newline,
                                         "int foo(int x) { return x; }", character.newline,
                                         "void main() {", character.newline,
                                         "  cb d;", character.newline,
                                         "  d = foo;", character.newline,
                                         "}", character.newline)
        run(str_bytes(to_string), "Return type", "does not match delegate", "d")

        Dim to_void As String = strcat("#include <bstyle.h>", character.newline,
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
            Dim src As String = strcat("#include <bstyle.h>", character.newline,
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
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "typedef B C;", character.newline,
                                   "typedef A B;", character.newline,
                                   "typedef C A;", character.newline,
                                   "void main() {}", character.newline)
        run(str_bytes(src), "Cycle typedefs detected")
    End Sub

    <test>
    Private Sub empty_struct_rejected_as_primitive_target()
        Dim header As String = strcat("#include <bstyle.h>", character.newline,
                                      "struct E {};", character.newline)
        run(str_bytes(strcat(header, "void main() { E e; int x; x = e; }", character.newline)),
            "Failed to retrieve a primitive-type target from the r-value, received a struct?")
        run(str_bytes(strcat(header, "void main() { E e; bool b; b = e; }", character.newline)),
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
        run(str_bytes(strcat(header, "void main() { E e; int a[1]; int x; x = a[e]; }", character.newline)),
            "Index or length of a heap declaration cannot be a struct.")
    End Sub

    <test>
    Private Sub duplicate_struct_parameter_names_fail()
        Dim diff_types As String = strcat("#include <bstyle.h>", character.newline,
                                          "struct A { int x; };", character.newline,
                                          "struct B { int y; };", character.newline,
                                          "void f(A a, B a) {}", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(diff_types), "has been defined already")

        Dim same_types As String = strcat("#include <bstyle.h>", character.newline,
                                          "struct A { int x; };", character.newline,
                                          "void f(A a, A a) {}", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(same_types), "has been defined already")
    End Sub

    <test>
    Private Sub duplicate_struct_member_and_redefinition_fail()
        Dim dup_member As String = strcat("#include <bstyle.h>", character.newline,
                                          "struct S { int x; int x; };", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(dup_member), "Duplicate member", "x")

        Dim dup_struct As String = strcat("#include <bstyle.h>", character.newline,
                                          "struct S { int x; };", character.newline,
                                          "struct S { int y; };", character.newline,
                                          "void main() {}", character.newline)
        run(str_bytes(dup_struct), "Struct type", "has been defined already")
    End Sub

    <test>
    Private Sub static_cast_requires_type_ptr_for_struct_conversions()
        Dim header As String = strcat("#include <bstyle.h>", character.newline,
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

    <test>
    Private Sub nonexistent_include_fails()
        run(str_bytes(strcat("#include <nonexistent_include_header.h>", character.newline,
                             "void main() {}", character.newline)),
            "Cannot find include file")
    End Sub

    Protected Overrides Function parse(ByVal content As String) As Boolean
        Return bstyle.with_default_functions().compile(content, Nothing)
    End Function

    Private Sub New()
    End Sub
End Class
