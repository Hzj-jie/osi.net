
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.compiler
Imports osi.service.interpreter.primitive
Imports osi.service.resource

<test>
Public NotInheritable Class b3style_test
    <test>
    Private Shared Sub __func__()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(_b3style_test_data.__func__.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output().Trim(), String.Join(character.newline,
            "::type0 main([])",
            "::type0 ::N::print([])",
            "::type0 ::N::f2:::Integer:::String([x: ::Integer, s: ::String])"))
    End Sub

    <test>
    Private Shared Sub class_destruct_in_declaration()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(
                          _b3style_test_data.destruction_in_declaration.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), String.Concat("construct", "finish", "destruct"))
    End Sub

    <test>
    Private Shared Sub class_destruct_in_definition()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(
                          _b3style_test_data.destruction_in_definition.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), String.Concat("create", "construct", "finish", "destruct"))
    End Sub

    <test>
    Private Shared Sub plain_struct_declaration_emits_no_user_error()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "struct S {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  S s;", character.newline,
                                   "  s.x = 7;", character.newline,
                                   "}", character.newline)
        Dim e As executor = Nothing
        Dim err_log As String = error_event.capture_log(
                                    error_type.user,
                                    Sub()
                                        assertion.is_true(b3style.with_default_functions().compile(src, e))
                                    End Sub)
        assertion.is_not_null(e)
        assertion.equal(err_log, "")
        e.assert_execute_without_errors()
    End Sub

    <test>
    Private Shared Sub undefine_and_redeclare_nested_struct()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct Leaf {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "struct Mid {", character.newline,
                                   "  Leaf l;", character.newline,
                                   "};", character.newline,
                                   "struct Outer {", character.newline,
                                   "  Mid m;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  Outer o;", character.newline,
                                   "  o.m.l.x = 11;", character.newline,
                                   "  b2style::std_out(o.m.l.x);", character.newline,
                                   "  undefine(o);", character.newline,
                                   "  Outer o;", character.newline,
                                   "  o.m.l.x = 22;", character.newline,
                                   "  b2style::std_out(o.m.l.x);", character.newline,
                                   "  Leaf s;", character.newline,
                                   "  s.x = 33;", character.newline,
                                   "  b2style::std_out(s.x);", character.newline,
                                   "  undefine(s);", character.newline,
                                   "  Leaf s;", character.newline,
                                   "  s.x = 44;", character.newline,
                                   "  b2style::std_out(s.x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11223344")
    End Sub

    Private Sub New()
    End Sub
End Class
