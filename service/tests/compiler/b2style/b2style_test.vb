
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.compiler
Imports osi.service.interpreter.primitive
Imports osi.service.resource

Public MustInherit Class b2style_test_runner_b3style_supported
    Protected MustOverride Function parse(ByVal io As console_io.test_wrapper,
                                          ByVal content As String,
                                          ByRef o As executor) As Boolean

    <test>
    Private Sub case1()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.case1.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "Hello World")
    End Sub

    <test>
    Private Sub case2()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.case2.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strncat("", "False", 100))
    End Sub

    <test>
    Private Sub bool_and_bool()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.bool_and_bool.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "TrueFalseFalseFalseTrueTrueTrueFalse")
    End Sub

    <test>
    Private Sub str_unescape()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.str_unescape.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("abc", character.tab, "def", character.newline))
    End Sub

    <test>
    Private Sub _1_to_100()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data._1_to_100.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("5050", character.newline))
    End Sub

    <test>
    Private Sub self_add()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.self_add.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "101101102")
    End Sub

    <test>
    Private Sub biguint()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.biguint.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "429496729642949672961")
    End Sub

    <test>
    Private Sub another_1_to_100()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.another_1_to_100.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("5050", character.newline))
    End Sub

    <test>
    Private Sub loaded_method()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.loaded_method.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strncat("", "False", 100))
    End Sub

    <test>
    Private Sub while_1_to_100()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.while_1_to_100.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("5050", character.newline))
    End Sub

    <command_line_specified>
    <test>
    Private Sub pi_integral_0_1()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.pi_integral_0_1.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("3.304518326248318338508394330371205830216509246678390049350471115"))
        '                                    3.14159265
    End Sub

    <test>
    Private Sub shift()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.shift.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "40040012")
    End Sub

    <test>
    Private Sub include()
        Dim io As New console_io.test_wrapper("abc")
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.include.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abcEOF")
    End Sub

    <test>
    Private Sub include2()
        Dim io As New console_io.test_wrapper("def")
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.include2.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "defEoF")
    End Sub

    <test>
    Private Sub ifndef()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.ifndef.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "good")
    End Sub

    <test>
    Private Sub namespaces()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.namespaces.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("a::b::f1", character.newline,
                                            "a::f2", character.newline,
                                            "a::b::f2", character.newline,
                                            "a::f3", character.newline,
                                            "a::c::f4", character.newline))
    End Sub

    <test>
    Private Sub multiline_string()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.multiline_string.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        ' I hate different newline characters.
        assertion.equal(io.output().Replace(newline.incode(), character.newline),
                        strcat("a", character.newline,
                               "    b", character.newline,
                               "    c", character.newline,
                               "    d"))
    End Sub

    <test>
    Private Sub comments()
        Dim io As New console_io.test_wrapper("good")
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.comments.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "good")
    End Sub

    <test>
    Private Sub typedef()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.typedef.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abc")
    End Sub

    <test>
    Private Sub legacy_biguint_to_str()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.legacy_biguint_to_str.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "4294967296429496729610")
    End Sub

    <test>
    Private Sub heap_declaration()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.heap_declaration.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
    End Sub

    <test>
    Private Sub struct_function_ref()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.struct_function_ref.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "100abc")
    End Sub

    <test>
    Private Sub __i__()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.__i__.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "3_8_19_20_21_22")
    End Sub

    <test>
    Private Sub for_loop()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.for_loop.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "495099001485019800")
    End Sub

    <test>
    Private Sub i__()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.i__.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(Convert.ToInt32(io.output()(0)), 1)
    End Sub

    <test>
    Private Sub i__2()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.i__2.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(Convert.ToInt32(io.output()(0)), 1)
        assertion.equal(Convert.ToInt32(io.output()(1)), 2)
        assertion.equal(Convert.ToInt32(io.output()(2)), 3)
        assertion.equal(Convert.ToInt32(io.output()(3)), 4)
    End Sub

    <test>
    Private Sub __i()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.__i.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(Convert.ToInt32(io.output()(0)), 1)
        assertion.equal(Convert.ToInt32(io.output()(1)), 2)
        assertion.equal(Convert.ToInt32(io.output()(2)), 3)
        assertion.equal(Convert.ToInt32(io.output()(3)), 4)
    End Sub

    <test>
    Private Sub heap_function_ref()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.heap_function_ref.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(),
                        streams.range_closed(1, 100).
                                map(Function(ByVal x As Int32) As String
                                        Return strcat(x, character.newline)
                                    End Function).
                                collect_by(stream(Of String).collectors.to_str("")).
                                ToString())
    End Sub

    <test>
    Private Sub nested_paragraph()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.nested_paragraph.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("hello world",
                                            character.newline,
                                            "hello again world",
                                            character.newline,
                                            "hello again again world"))
    End Sub

    <test>
    Private Sub function_with_global_namespace()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.function_with_global_namespace.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "f::f")
    End Sub

    <test>
    Private Sub nested_heap_access()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.nested_heap_access.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "234")
    End Sub

    <test>
    Private Sub heap_ptr_to_int64()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.heap_ptr_to_int64.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "0 4294967296 8589934592")
    End Sub

    <test>
    Private Sub unused_functions_should_be_removed()
        Dim bstyle_str As String = Nothing
        assertion.is_true(b2style.parse(_b2style_test_data.case1.as_text(), bstyle_str))
        ' b2style does not handle overload itself, so b2style::std_out(ufloat) and b2style::ufloat_to_str are included
        ' in the output.
        assertions.of(bstyle_str).not_contains("b2style__ufloat__from")
        Dim logic_str As String = Nothing
        assertion.is_true(bstyle.parse(bstyle_str, logic_str))
        assertions.of(logic_str).not_contains("b2style__ufloat")
    End Sub

    <test>
    Private Sub empty_struct()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.empty_struct.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "f3ff2")
    End Sub

    <test>
    Private Sub delegate_()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.[delegate].as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abc")
    End Sub

    <test>
    Private Sub delegate2()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.delegate2.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "31")
    End Sub

    <test>
    Private Sub struct_in_namespace()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.struct_in_namespace.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "100")
    End Sub

    <test>
    Private Sub [class]()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.[class].as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "200100")
    End Sub

    <test>
    Private Sub nested_class()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.nested_class.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "100200")
    End Sub

    <test>
    Private Sub class_in_namespace()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.class_in_namespace.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "123")
    End Sub

    <test>
    Private Sub class_constructor()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.class_constructor.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "10012002")
    End Sub

    <test>
    Private Sub negative_int()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.negative_int.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "-1-2-3")
    End Sub

    <test>
    Private Sub ufloat_std_out()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.ufloat_std_out.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "1.1")
    End Sub

    <test>
    Private Sub ufloat_operators()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.ufloat_operators.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "1.10.5")
    End Sub

    <test>
    Private Sub while_0_to_1()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.while_0_to_1.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strcat("50.5", character.newline))
    End Sub

    <test>
    Private Sub calculate_pi_bbp()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.calculate_pi_bbp.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "3.1415926535897932384626433832795028841971693993751058209749445923")
        '                             3.1415926535897932384626433832795028841971693993751058209749445923
    End Sub

    <test>
    Private Sub function_ref()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.function_ref.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "12345677")
    End Sub

    <test>
    Private Sub class_inheritance()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.class_inheritance.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "3f21f2")
    End Sub

    <test>
    Private Sub lots_of_semi_colons()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.lots_of_semi_colons.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "100")
    End Sub

    <test>
    Private Sub test_assert()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.test_assert.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertions.of(io.output().Split(character.newline)).equal(
            b2style_self_test.failure + b2style_self_test.no_extra_inforamtion,
            b2style_self_test.success + b2style_self_test.no_extra_inforamtion,
            b2style_self_test.total_assertions + "2",
            "")
    End Sub

    <test>
    Private Sub assert_()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.assert_.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "This assertion should not pass.")
    End Sub

    <test>
    Private Sub assert_with_statement()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.assert_with_statement.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "assert ( __STATEMENT__ , i < 100 , ""line 8"" ) ;: line 8")
    End Sub

    <test>
    Private Sub heap()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.heap.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abcdefghi100")
    End Sub

    <test>
    Private Sub class_on_heap()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.class_on_heap.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), streams.range(0, 100).
                                             map(Function(ByVal x As Int32) As String
                                                     Return strcat(x, " ", x, " ", x)
                                                 End Function).
                                             collect_by(stream(Of String).collectors.to_str(character.newline)).
                                             Append(character.newline).
                                             ToString())
    End Sub

    <test>
    Private Sub for_loop_omitted_condition()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void run_count() {", character.newline,
                                   "  for (int i = 0; ; i++) {", character.newline,
                                   "    if (i == 5) {", character.newline,
                                   "      b2style::std_out(i);", character.newline,
                                   "      return;", character.newline,
                                   "    }", character.newline,
                                   "    b2style::std_out(i);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void run_empty() {", character.newline,
                                   "  for (; ; ) {", character.newline,
                                   "    b2style::std_out(""_done"");", character.newline,
                                   "    return;", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  run_count();", character.newline,
                                   "  run_empty();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "012345_done")
    End Sub

    <test>
    Private Sub heap_element_loop_condition()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void loop_ref(bool& flag) {", character.newline,
                                   "  while (flag) {", character.newline,
                                   "    b2style::std_out(""r"");", character.newline,
                                   "    flag = false;", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  bool a[4];", character.newline,
                                   "  a[0] = true;", character.newline,
                                   "  a[1] = true;", character.newline,
                                   "  a[2] = true;", character.newline,
                                   "  a[3] = false;", character.newline,
                                   "  int i = 0;", character.newline,
                                   "  while (a[i]) {", character.newline,
                                   "    b2style::std_out(i);", character.newline,
                                   "    i++;", character.newline,
                                   "  }", character.newline,
                                   "  b2style::std_out(""_"");", character.newline,
                                   "  int b[4];", character.newline,
                                   "  b[0] = 3;", character.newline,
                                   "  b[1] = 2;", character.newline,
                                   "  b[2] = 0;", character.newline,
                                   "  b[3] = 1;", character.newline,
                                   "  for (int j = 0; b[j]; j++) {", character.newline,
                                   "    b2style::std_out(b[j]);", character.newline,
                                   "  }", character.newline,
                                   "  if (a[0]) {", character.newline,
                                   "    b2style::std_out(""_"");", character.newline,
                                   "  }", character.newline,
                                   "  b2style::std_out(b[0]);", character.newline,
                                   "  bool f = true;", character.newline,
                                   "  loop_ref(f);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "012_32_3r")
    End Sub

    <test>
    Private Sub static_cast_nested_struct_roundtrip()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct Inner {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "struct Outer {", character.newline,
                                   "  Inner a;", character.newline,
                                   "};", character.newline,
                                   "void inspect(type_ptr p) {", character.newline,
                                   "  static_cast(p, Outer);", character.newline,
                                   "  Inner j;", character.newline,
                                   "  j = p[0].a;", character.newline,
                                   "  b2style::std_out(j.x);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Outer s[2];", character.newline,
                                   "  s[0].a.x = 12;", character.newline,
                                   "  s[1].a.x = 34;", character.newline,
                                   "  static_cast(s, type_ptr);", character.newline,
                                   "  static_cast(s, Outer);", character.newline,
                                   "  Inner i;", character.newline,
                                   "  i = s[0].a;", character.newline,
                                   "  b2style::std_out(i.x);", character.newline,
                                   "  i = s[1].a;", character.newline,
                                   "  b2style::std_out(i.x);", character.newline,
                                   "  static_cast(s, type_ptr);", character.newline,
                                   "  inspect(s);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "123412")
    End Sub

    <test>
    Private Sub undefine_and_redeclare_variable()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void main() {", character.newline,
                                   "  int x = 1;", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "  undefine(x);", character.newline,
                                   "  int x = 2;", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "  undefine(x);", character.newline,
                                   "  string x = ""ok"";", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "12ok")
    End Sub

    <test>
    Private Sub empty_ifdef_ifndef_branches()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#define DEFINED_FLAG", character.newline,
                                   "#ifdef DEFINED_FLAG", character.newline,
                                   "#endif", character.newline,
                                   "#ifdef UNDEFINED_FLAG", character.newline,
                                   "#endif", character.newline,
                                   "#ifndef UNDEFINED_FLAG", character.newline,
                                   "#endif", character.newline,
                                   "#ifndef DEFINED_FLAG", character.newline,
                                   "#endif", character.newline,
                                   "#ifdef DEFINED_FLAG", character.newline,
                                   "#else", character.newline,
                                   "#endif", character.newline,
                                   "#ifdef UNDEFINED_FLAG", character.newline,
                                   "#else", character.newline,
                                   "#endif", character.newline,
                                   "void main() {", character.newline,
                                   "  #ifdef DEFINED_FLAG", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef UNDEFINED_FLAG", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifndef UNDEFINED_FLAG", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifndef DEFINED_FLAG", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef DEFINED_FLAG", character.newline,
                                   "  #else", character.newline,
                                   "    b2style::std_out(""bad1"");", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef UNDEFINED_FLAG", character.newline,
                                   "    b2style::std_out(""bad2"");", character.newline,
                                   "  #else", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef DEFINED_FLAG", character.newline,
                                   "    b2style::std_out(""ok1"");", character.newline,
                                   "  #else", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef UNDEFINED_FLAG", character.newline,
                                   "  #else", character.newline,
                                   "    b2style::std_out(""ok2"");", character.newline,
                                   "  #endif", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ok1ok2")
    End Sub

    <test>
    Private Sub braceless_if_else_class_method_calls()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class C {", character.newline,
                                   "  int v;", character.newline,
                                   "  void f() {", character.newline,
                                   "    b2style::std_out(""f"");", character.newline,
                                   "  }", character.newline,
                                   "  void g() {", character.newline,
                                   "    b2style::std_out(""g"");", character.newline,
                                   "  }", character.newline,
                                   "  int get() {", character.newline,
                                   "    return this.v;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  C a;", character.newline,
                                   "  a.v = 42;", character.newline,
                                   "  int x = 0;", character.newline,
                                   "  if (true) a.f();", character.newline,
                                   "  if (true) x = a.get();", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "  if (false) a.f();", character.newline,
                                   "  else a.g();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "f42g")
    End Sub

    <test>
    Private Sub qualified_namespace_declarations()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace a::b {", character.newline,
                                   "  ::void f() {", character.newline,
                                   "    ::b2style::std_out(""ab"");", character.newline,
                                   "  }", character.newline,
                                   "  namespace ::x::y {", character.newline,
                                   "    ::void g() {", character.newline,
                                   "      ::b2style::std_out(""xy"");", character.newline,
                                   "    }", character.newline,
                                   "  }", character.newline,
                                   "  namespace c::d {", character.newline,
                                   "    ::void h() {", character.newline,
                                   "      ::b2style::std_out(""abcd"");", character.newline,
                                   "    }", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  a::b::f();", character.newline,
                                   "  x::y::g();", character.newline,
                                   "  a::b::c::d::h();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abxyabcd")
    End Sub

    <test>
    Private Sub string_literal_escaped_trailing_quotes()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void main() {", character.newline,
                                   "  ::b2style::std_out(""\"""");", character.newline,
                                   "  ::b2style::std_out(""|"");", character.newline,
                                   "  ::b2style::std_out(""\""hello\"""");", character.newline,
                                   "  ::b2style::std_out(""|"");", character.newline,
                                   "  ::b2style::std_out("""");", character.newline,
                                   "  ::b2style::std_out(""|"");", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(),
                        strcat(character.quote, "|", character.quote, "hello", character.quote, "||"))
    End Sub

    <test>
    Private Sub duplicate_define_is_idempotent()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#define FOO", character.newline,
                                   "#define FOO", character.newline,
                                   "#define B2STYLE", character.newline,
                                   "#define B3STYLE", character.newline,
                                   "void main() {", character.newline,
                                   "  #ifdef FOO", character.newline,
                                   "    b2style::std_out(""A"");", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef B2STYLE", character.newline,
                                   "    b2style::std_out(""B"");", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef B3STYLE", character.newline,
                                   "    b2style::std_out(""C"");", character.newline,
                                   "  #endif", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABC")
    End Sub

    <test>
    Private Sub class_inheritance_in_and_across_namespaces()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace N {", character.newline,
                                   "  class B {", character.newline,
                                   "    ::int x;", character.newline,
                                   "    ::void show() {", character.newline,
                                   "      ::b2style::std_out(this.x);", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "  class C : B {", character.newline,
                                   "    ::int y;", character.newline,
                                   "    ::void sum() {", character.newline,
                                   "      ::b2style::std_out(this.x + this.y);", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "class D : N::B {", character.newline,
                                   "  int z;", character.newline,
                                   "  void show_d() {", character.newline,
                                   "    b2style::std_out(this.x + this.z);", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "namespace M {", character.newline,
                                   "  class E : ::N::B {", character.newline,
                                   "    ::int w;", character.newline,
                                   "    ::void show_e() {", character.newline,
                                   "      ::b2style::std_out(this.x + this.w);", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::C c;", character.newline,
                                   "  c.x = 3;", character.newline,
                                   "  c.y = 4;", character.newline,
                                   "  c.sum();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(c, N::B);", character.newline,
                                   "  c.show();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  D d;", character.newline,
                                   "  d.x = 10;", character.newline,
                                   "  d.z = 5;", character.newline,
                                   "  d.show_d();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(d, N::B);", character.newline,
                                   "  d.show();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  M::E e;", character.newline,
                                   "  e.x = 20;", character.newline,
                                   "  e.w = 6;", character.newline,
                                   "  e.show_e();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(e, N::B);", character.newline,
                                   "  e.show();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "7,3,15,10,26,20")
    End Sub

    <test>
    Private Sub static_cast_multiple_and_in_namespace()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace ns {", character.newline,
                                   "  struct Pair {", character.newline,
                                   "    ::int a;", character.newline,
                                   "    ::int b;", character.newline,
                                   "  };", character.newline,
                                   "  ::void inspect(::type_ptr p1, ::type_ptr p2) {", character.newline,
                                   "    static_cast(p1, Pair);", character.newline,
                                   "    static_cast(p2, Pair);", character.newline,
                                   "    Pair x1;", character.newline,
                                   "    x1 = p1[0];", character.newline,
                                   "    Pair x2;", character.newline,
                                   "    x2 = p2[0];", character.newline,
                                   "    ::b2style::std_out(x1.a);", character.newline,
                                   "    ::b2style::std_out(x1.b);", character.newline,
                                   "    ::b2style::std_out(x2.a);", character.newline,
                                   "    ::b2style::std_out(x2.b);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  ns::Pair p1[1];", character.newline,
                                   "  p1[0].a = 1;", character.newline,
                                   "  p1[0].b = 2;", character.newline,
                                   "  ns::Pair p2[1];", character.newline,
                                   "  p2[0].a = 3;", character.newline,
                                   "  p2[0].b = 4;", character.newline,
                                   "  static_cast(p1, type_ptr);", character.newline,
                                   "  static_cast(p2, type_ptr);", character.newline,
                                   "  static_cast(p1, ns::Pair);", character.newline,
                                   "  static_cast(p2, ns::Pair);", character.newline,
                                   "  b2style::std_out(p1[0].a);", character.newline,
                                   "  b2style::std_out(p1[0].b);", character.newline,
                                   "  b2style::std_out(p2[0].a);", character.newline,
                                   "  b2style::std_out(p2[0].b);", character.newline,
                                   "  static_cast(p1, type_ptr);", character.newline,
                                   "  static_cast(p2, type_ptr);", character.newline,
                                   "  ns::inspect(p1, p2);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "12341234")
    End Sub

    <test>
    Private Sub heap_struct_name_namespace_and_expression_index()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace ns {", character.newline,
                                   "  struct Pair {", character.newline,
                                   "    ::int a;", character.newline,
                                   "    ::int b;", character.newline,
                                   "  };", character.newline,
                                   "  Pair gp[3];", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    Pair p[3];", character.newline,
                                   "    ::int i = 0;", character.newline,
                                   "    ::int idx = 2;", character.newline,
                                   "    p[0].a = 1;", character.newline,
                                   "    p[i + 1].a = 2;", character.newline,
                                   "    p[idx].b = 3;", character.newline,
                                   "    gp[0].a = 4;", character.newline,
                                   "    gp[i + 1].b = 5;", character.newline,
                                   "    ::b2style::std_out(p[0].a);", character.newline,
                                   "    ::b2style::std_out(p[i + 1].a);", character.newline,
                                   "    ::b2style::std_out(p[idx].b);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  ns::run();", character.newline,
                                   "  int i = 0;", character.newline,
                                   "  b2style::std_out(ns::gp[0].a);", character.newline,
                                   "  b2style::std_out(ns::gp[i + 1].b);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "12345")
    End Sub

    <test>
    Private Sub heap_struct_function_call_namespace_and_expression_index()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace ns {", character.newline,
                                   "  class Box {", character.newline,
                                   "    ::int v;", character.newline,
                                   "    ::int get() { return this.v; }", character.newline,
                                   "    ::void set(::int x) { this.v = x; }", character.newline,
                                   "  };", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    Box arr[3];", character.newline,
                                   "    ::int i = 0;", character.newline,
                                   "    ::int idx = 2;", character.newline,
                                   "    arr[0].set(1);", character.newline,
                                   "    arr[i + 1].set(2);", character.newline,
                                   "    arr[idx].set(3);", character.newline,
                                   "    ::b2style::std_out(arr[0].get());", character.newline,
                                   "    ::b2style::std_out(arr[i + 1].get());", character.newline,
                                   "    ::b2style::std_out(arr[idx].get());", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  ns::run();", character.newline,
                                   "  ns::Box g[2];", character.newline,
                                   "  int i = 0;", character.newline,
                                   "  g[i + 1].set(9);", character.newline,
                                   "  b2style::std_out(g[i + 1].get());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "1239")
    End Sub

    <test>
    Private Sub class_template_method_global_and_namespace()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class Box {", character.newline,
                                   "  template <T>", character.newline,
                                   "  T echo(T x) { return x; }", character.newline,
                                   "};", character.newline,
                                   "namespace N {", character.newline,
                                   "  class NBox {", character.newline,
                                   "    template <T>", character.newline,
                                   "    T id(T x) { return x; }", character.newline,
                                   "  };", character.newline,
                                   "  NBox gnb;", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    NBox lnb;", character.newline,
                                   "    ::b2style::std_out(lnb.id<::int>(10));", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(gnb.id<::string>(""ok""));", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Box b;", character.newline,
                                   "  b2style::std_out(b.echo<int>(7));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(b.echo<string>(""hi""));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  N::run();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(N::gnb.id<int>(42));", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "7,hi,10,ok,42")
    End Sub

    <test>
    Private Sub delegate_with_struct_params_ref_and_return()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct Inner { int a; };", character.newline,
                                   "struct Outer { Inner inner; int b; };", character.newline,
                                   "typedef Outer OuterAlias;", character.newline,
                                   "delegate OuterAlias Transform(OuterAlias);", character.newline,
                                   "delegate void Mutate(OuterAlias&);", character.newline,
                                   "Outer flip(Outer x) {", character.newline,
                                   "  Outer r;", character.newline,
                                   "  r.inner.a = x.b;", character.newline,
                                   "  r.b = x.inner.a;", character.newline,
                                   "  return r;", character.newline,
                                   "}", character.newline,
                                   "void bump(Outer& x) {", character.newline,
                                   "  x.inner.a = x.inner.a + 10;", character.newline,
                                   "  x.b = x.b + 20;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Outer o;", character.newline,
                                   "  o.inner.a = 1;", character.newline,
                                   "  o.b = 2;", character.newline,
                                   "  Transform f;", character.newline,
                                   "  f = flip;", character.newline,
                                   "  Outer res;", character.newline,
                                   "  res = f(o);", character.newline,
                                   "  b2style::std_out(res.inner.a);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(res.b);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  Mutate m;", character.newline,
                                   "  m = bump;", character.newline,
                                   "  m(res);", character.newline,
                                   "  b2style::std_out(res.inner.a);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(res.b);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "2,1,12,21")
    End Sub

    <test>
    Private Sub static_cast_namespace_global_struct()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace ns {", character.newline,
                                   "  struct Pair {", character.newline,
                                   "    ::int a;", character.newline,
                                   "    ::int b;", character.newline,
                                   "  };", character.newline,
                                   "  Pair gp[1];", character.newline,
                                   "  ::void roundtrip() {", character.newline,
                                   "    gp[0].a = 12;", character.newline,
                                   "    gp[0].b = 34;", character.newline,
                                   "    static_cast(gp, ::type_ptr);", character.newline,
                                   "    static_cast(gp, Pair);", character.newline,
                                   "    ::b2style::std_out(gp[0].a);", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(gp[0].b);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  ns::roundtrip();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "12,34")
    End Sub

    <test>
    Private Sub class_template_methods_with_ref_params_and_inheritance()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class Base {", character.newline,
                                   "  int bias;", character.newline,
                                   "  template <T> void add_ref(T& x, T d) {", character.newline,
                                   "    x = x + d + this.bias;", character.newline,
                                   "  }", character.newline,
                                   "  template <T, U> T pair_add(T& x, U y) {", character.newline,
                                   "    x = x + y;", character.newline,
                                   "    return x;", character.newline,
                                   "  }", character.newline,
                                   "  template <T> overridable T bump_ref(T& x) {", character.newline,
                                   "    x = x + this.bias;", character.newline,
                                   "    return x;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "namespace ns {", character.newline,
                                   "  class NsBase {", character.newline,
                                   "    ::int scale;", character.newline,
                                   "    template <T> ::void bump(T& x, T d) {", character.newline,
                                   "      x = x + d + this.scale;", character.newline,
                                   "    }", character.newline,
                                   "    template <T> overridable T take(T& x) {", character.newline,
                                   "      x = x + 1;", character.newline,
                                   "      return x;", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Base b;", character.newline,
                                   "  b.bias = 10;", character.newline,
                                   "  int v = 1;", character.newline,
                                   "  b.add_ref<int>(v, 2);", character.newline,
                                   "  b2style::std_out(v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(b.pair_add<int, int>(v, 4));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(b.bump_ref<int>(v));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  ns::NsBase nb;", character.newline,
                                   "  nb.scale = 5;", character.newline,
                                   "  int nv = 2;", character.newline,
                                   "  nb.bump<int>(nv, 3);", character.newline,
                                   "  b2style::std_out(nv);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(nb.take<int>(nv));", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "13,17,27,10,11")

        ' Verify derived-class forwarding preserves T/T&/U without namespace qualification and emits template args.
        ' End-to-end compilation stops at the pre-existing duplicate template name error (template_name_of omits
        ' parameter types, see class-template-func-compile-only.txt).
        Dim cases(,) As String = {
            {
                "template <T> void inc_ref(T& x) { x = x + 1; }",
                "( :: Derived & this , T & i0 ) { reinterpret_cast ( this , :: Base ) ; :: inc_ref < T > ( this , i0 ) ; }"
            },
            {
                "template <T> overridable T bump_ref(T& x) { return x; }",
                "template < T > T :: bump_ref ( :: Derived & this , T & i0 ) { reinterpret_cast ( this , :: Base ) ; return :: bump_ref < T > ( this , i0 ) ; }"
            },
            {
                "template <T, U> T conv_ref(U& x) { return x; }",
                "template < T , U > T :: conv_ref ( :: Derived & this , U & i0 ) { reinterpret_cast ( this , :: Base ) ; return :: conv_ref < T , U > ( this , i0 ) ; }"
            }
        }
        For i As Int32 = 0 To cases.GetLength(0) - 1
            Dim derived_src As String = strcat("#include <b2style.h>", character.newline,
                                               "class Base {", character.newline,
                                               "  int bias;", character.newline,
                                               "  ", cases(i, 0), character.newline,
                                               "};", character.newline,
                                               "class Derived : Base {", character.newline,
                                               "  int extra;", character.newline,
                                               "};", character.newline,
                                               "void main() {}", character.newline)
            Dim log As String = error_event.capture_log(
                error_type.user,
                Sub()
                    Dim de As executor = Nothing
                    assertion.is_false(parse(New console_io.test_wrapper(), derived_src, de))
                End Sub)
            assertions.of(log).contains("has been defined already.")
            assertions.of(log).contains(cases(i, 1))
        Next
    End Sub

    <test>
    Private Sub inherited_class_methods_with_multiple_params()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class Base {", character.newline,
                                   "  int bias;", character.newline,
                                   "  void add_into(int a, int& out_sum) {", character.newline,
                                   "    out_sum = this.bias + a;", character.newline,
                                   "  }", character.newline,
                                   "  int sum3(int a, int b, int c) {", character.newline,
                                   "    return this.bias + a + b + c;", character.newline,
                                   "  }", character.newline,
                                   "  overridable void scale_into(int a, int b, int& out_val) {", character.newline,
                                   "    out_val = this.bias + a * b;", character.newline,
                                   "  }", character.newline,
                                   "  overridable int mix2(int a, int& b) {", character.newline,
                                   "    b = b + a;", character.newline,
                                   "    return this.bias + b;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "class Derived : Base {", character.newline,
                                   "  int extra;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  Derived d;", character.newline,
                                   "  d.bias = 10;", character.newline,
                                   "  int s = 0;", character.newline,
                                   "  d.add_into(5, s);", character.newline,
                                   "  int total = d.sum3(1, 2, 3);", character.newline,
                                   "  int v = 0;", character.newline,
                                   "  d.scale_into(3, 4, v);", character.newline,
                                   "  int r = 2;", character.newline,
                                   "  int m = d.mix2(7, r);", character.newline,
                                   "  b2style::std_out(s);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(total);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(m);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(r);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "15,16,22,19,9")
    End Sub

    <test>
    Private Sub namespace_qualified_delegate_assignments()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate int Op(int);", character.newline,
                                   "int global_fn(int x) { return x + 100; }", character.newline,
                                   "namespace N {", character.newline,
                                   "  ::int fn1(::int x) { return x + 1; }", character.newline,
                                   "  ::int fn2(::int x) { return x + 2; }", character.newline,
                                   "  namespace Sub {", character.newline,
                                   "    ::int fn3(::int x) { return x + 3; }", character.newline,
                                   "  }", character.newline,
                                   "  ::void run_rel() {", character.newline,
                                   "    ::Op r = Sub::fn3;", character.newline,
                                   "    ::b2style::std_out(r(10));", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "namespace M {", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    ::Op g = ::global_fn;", character.newline,
                                   "    ::b2style::std_out(g(5));", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    g = ::N::fn2;", character.newline,
                                   "    ::b2style::std_out(g(5));", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Op f = N::fn1;", character.newline,
                                   "  b2style::std_out(f(10));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  f = ::N::fn2;", character.newline,
                                   "  b2style::std_out(f(10));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  f = ::global_fn;", character.newline,
                                   "  b2style::std_out(f(10));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  M::run();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  N::run_rel();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11,12,110,105,7,13")
    End Sub

    <test>
    Private Sub reinterpret_cast_delegate_types()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate int Fn1(int);", character.newline,
                                   "delegate int Fn2(int, int);", character.newline,
                                   "int inc(int x) { return x + 1; }", character.newline,
                                   "int add2(int a, int b) { return a + b; }", character.newline,
                                   "void main() {", character.newline,
                                   "  int x = 0;", character.newline,
                                   "  {", character.newline,
                                   "    reinterpret_cast(x, Fn1);", character.newline,
                                   "    x = inc;", character.newline,
                                   "  }", character.newline,
                                   "  b2style::std_out(x(4));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(x, Fn2);", character.newline,
                                   "  x = add2;", character.newline,
                                   "  b2style::std_out(x(3, 7));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(x, int);", character.newline,
                                   "  x = 9;", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "5,10,9")

        Dim invalid As String = strcat("#include <b2style.h>", character.newline,
                                       "delegate int Fn1(int);", character.newline,
                                       "int inc(int x) { return x + 1; }", character.newline,
                                       "void main() {", character.newline,
                                       "  Fn1 d = inc;", character.newline,
                                       "  reinterpret_cast(d, int);", character.newline,
                                       "  int r = d(1);", character.newline,
                                       "}", character.newline)
        error_event.capture_log(
            error_type.user,
            Sub()
                Dim bad As executor = Nothing
                assertion.is_false(parse(New console_io.test_wrapper(), invalid, bad))
            End Sub)
    End Sub

    <test>
    Private Sub single_statement_control_flow_scopes_and_destructors()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#define KEEP_LOCAL", character.newline,
                                   "class Tracker {", character.newline,
                                   "  int id;", character.newline,
                                   "  void construct(int id) {", character.newline,
                                   "    this.id = id;", character.newline,
                                   "    ::b2style::std_out(""+"");", character.newline,
                                   "    ::b2style::std_out(id);", character.newline,
                                   "  }", character.newline,
                                   "  void destruct() {", character.newline,
                                   "    ::b2style::std_out(""-"");", character.newline,
                                   "    ::b2style::std_out(this.id);", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "bool step(int& w) {", character.newline,
                                   "  b2style::std_out(""s"");", character.newline,
                                   "  w = w + 1;", character.newline,
                                   "  return w <= 2;", character.newline,
                                   "}", character.newline,
                                   "void bump(int& i) {", character.newline,
                                   "  b2style::std_out(""i"");", character.newline,
                                   "  i = i + 1;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  if (true) int x = 1;", character.newline,
                                   "  else int x = 2;", character.newline,
                                   "  int x = 9;", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "  if (false) int ec = 1;", character.newline,
                                   "  else if (true) int ec = 2;", character.newline,
                                   "  else int ec = 3;", character.newline,
                                   "  int ec = 8;", character.newline,
                                   "  b2style::std_out(ec);", character.newline,
                                   "  if (false) Tracker t(1);", character.newline,
                                   "  b2style::std_out(""|"");", character.newline,
                                   "  if (true) Tracker t(2);", character.newline,
                                   "  b2style::std_out(""|"");", character.newline,
                                   "  if (false) Tracker t(3);", character.newline,
                                   "  else Tracker t(4);", character.newline,
                                   "  b2style::std_out(""|"");", character.newline,
                                   "  int w = 0;", character.newline,
                                   "  while (step(w)) Tracker t(w);", character.newline,
                                   "  b2style::std_out(""|"");", character.newline,
                                   "  for (int i = 0; i < 2; bump(i)) Tracker t(i);", character.newline,
                                   "  b2style::std_out(""|"");", character.newline,
                                   "  for (int i = 0; i < 2; ++i) int i = 99;", character.newline,
                                   "  #ifdef KEEP_LOCAL", character.newline,
                                   "    int kept = 7;", character.newline,
                                   "  #endif", character.newline,
                                   "  b2style::std_out(kept);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "98|+2-2|+4-4|s+1-1s+2-2s|+0-0i+1-1i|7")

        Dim leaked As String = strcat("#include <b2style.h>", character.newline,
                                      "void main() {", character.newline,
                                      "  if (true) int x = 1;", character.newline,
                                      "  int y = x;", character.newline,
                                      "}", character.newline)
        error_event.capture_log(
            error_type.user,
            Sub()
                Dim bad As executor = Nothing
                assertion.is_false(parse(New console_io.test_wrapper(), leaked, bad))
            End Sub)
    End Sub

    <test>
    Private Sub statement_position_unary_operators()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct Counter { int v; };", character.newline,
                                   "namespace b2style {", character.newline,
                                   "  ::void self_inc_pre(::Counter& c) { c.v = c.v + 1; }", character.newline,
                                   "  ::void self_inc_post(::Counter& c) { c.v = c.v + 10; }", character.newline,
                                   "  ::void self_dec_pre(::Counter& c) { c.v = c.v - 1; }", character.newline,
                                   "  ::void self_dec_post(::Counter& c) { c.v = c.v - 10; }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Counter c;", character.newline,
                                   "  c.v = 0;", character.newline,
                                   "  ++c;", character.newline,
                                   "  c++;", character.newline,
                                   "  --c;", character.newline,
                                   "  c--;", character.newline,
                                   "  for (; c.v < 3; ++c) {}", character.newline,
                                   "  for (; c.v < 23; c++) {}", character.newline,
                                   "  int x = 5;", character.newline,
                                   "  ++x;", character.newline,
                                   "  x++;", character.newline,
                                   "  --x;", character.newline,
                                   "  x--;", character.newline,
                                   "  int sum = 0;", character.newline,
                                   "  for (int i = 0; i < 3; ++i) sum = sum + i;", character.newline,
                                   "  for (int j = 0; j < 3; j++) sum = sum + j;", character.newline,
                                   "  int after = x + sum;", character.newline,
                                   "  b2style::std_out(c.v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(after);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "23,5,11")
    End Sub

    <test>
    Private Sub inherited_void_methods_in_namespace()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace N {", character.newline,
                                   "  typedef ::void void;", character.newline,
                                   "  class Base {", character.newline,
                                   "    ::int total;", character.newline,
                                   "    void bump0() { this.total = this.total + 1; }", character.newline,
                                   "    void bump1(::int a) { this.total = this.total + a; }", character.newline,
                                   "    void bump2(::int a, ::int& out_v) {", character.newline,
                                   "      this.total = this.total + a;", character.newline,
                                   "      out_v = this.total;", character.newline,
                                   "    }", character.newline,
                                   "    ::type0 bump_t0() { this.total = this.total + 10; }", character.newline,
                                   "  };", character.newline,
                                   "  class Derived : Base {", character.newline,
                                   "    ::int extra;", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::Derived d;", character.newline,
                                   "  d.total = 0;", character.newline,
                                   "  d.bump0();", character.newline,
                                   "  d.bump1(4);", character.newline,
                                   "  int captured = 0;", character.newline,
                                   "  d.bump2(7, captured);", character.newline,
                                   "  d.bump_t0();", character.newline,
                                   "  b2style::std_out(d.total);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(captured);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "22,12")
        End If
    End Sub

    <test>
    Private Sub heap_struct_function_call_nested_fields()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class Leaf {", character.newline,
                                   "  int v;", character.newline,
                                   "  void set(int x) { this.v = x; }", character.newline,
                                   "  int get() { return this.v; }", character.newline,
                                   "};", character.newline,
                                   "struct Mid { Leaf b; };", character.newline,
                                   "struct Outer { Leaf inner; Mid a; };", character.newline,
                                   "namespace ns {", character.newline,
                                   "  ::Outer garr[2];", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    ::Outer larr[2];", character.newline,
                                   "    ::int i = 0;", character.newline,
                                   "    larr[i + 1].inner.set(11);", character.newline,
                                   "    larr[i + 1].a.b.set(22);", character.newline,
                                   "    garr[0].inner.set(33);", character.newline,
                                   "    garr[i + 1].a.b.set(44);", character.newline,
                                   "    ::b2style::std_out(larr[1].inner.get());", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(larr[1].a.b.get());", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Outer arr[2];", character.newline,
                                   "  int idx = 1;", character.newline,
                                   "  arr[idx].inner.set(5);", character.newline,
                                   "  arr[idx].a.b.set(9);", character.newline,
                                   "  b2style::std_out(arr[idx].inner.get());", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(arr[idx].a.b.get());", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  ns::run();", character.newline,
                                   "  b2style::std_out(ns::garr[0].inner.get());", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(ns::garr[idx].a.b.get());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "5,9,11,22,33,44")
    End Sub

    <test>
    Private Sub root_scope_statement()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "string s = __STATEMENT__;", character.newline,
                                   "void main() {", character.newline,
                                   "  b2style::std_out(s);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "string s = __STATEMENT__ ;")
        End If
    End Sub

    <test>
    Private Sub shadowed_delegate_preserves_outer_variable_signature()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate int D(int);", character.newline,
                                   "int id_int(int x) {", character.newline,
                                   "  return x;", character.newline,
                                   "}", character.newline,
                                   "string id_str(string s) {", character.newline,
                                   "  return s;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  D outer_d = id_int;", character.newline,
                                   "  {", character.newline,
                                   "    delegate string D(string);", character.newline,
                                   "    D inner_d = id_str;", character.newline,
                                   "    b2style::std_out(outer_d(42));", character.newline,
                                   "    b2style::std_out("","");", character.newline,
                                   "    b2style::std_out(inner_d(""ok""));", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42,ok")
        End If
    End Sub

    <test>
    Private Sub aliased_self_method_call_and_ref_arg()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void add_into(int& a, int b) {", character.newline,
                                   "  a = a + b;", character.newline,
                                   "}", character.newline,
                                   "class Box {", character.newline,
                                   "  int v;", character.newline,
                                   "  void merge(Box other) {", character.newline,
                                   "    this.v = this.v + other.v;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  int x = 21;", character.newline,
                                   "  add_into(x, x);", character.newline,
                                   "  Box b;", character.newline,
                                   "  b.v = 15;", character.newline,
                                   "  b.merge(b);", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(b.v);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42,30")
        End If
    End Sub

    <test>
    Private Sub struct_copy_heap_index_self_aliasing()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct Pair { int x; int y; };", character.newline,
                                   "void main() {", character.newline,
                                   "  Pair a[3];", character.newline,
                                   "  a[0].x = 1; a[0].y = 10;", character.newline,
                                   "  a[1].x = 2; a[1].y = 20;", character.newline,
                                   "  a[2].x = 0; a[2].y = 30;", character.newline,
                                   "  Pair s;", character.newline,
                                   "  s.x = 0; s.y = 99;", character.newline,
                                   "  for (int i = 0; i < 4; i++) {", character.newline,
                                   "    s = a[s.x];", character.newline,
                                   "    b2style::std_out(s.y);", character.newline,
                                   "    b2style::std_out("","");", character.newline,
                                   "  }", character.newline,
                                   "  a[0].x = 0; a[0].y = 99;", character.newline,
                                   "  a[1].x = 2; a[1].y = 40;", character.newline,
                                   "  a[2].x = 1; a[2].y = 50;", character.newline,
                                   "  a[a[0].x] = a[1];", character.newline,
                                   "  b2style::std_out(a[0].x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(a[0].y);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(a[2].y);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "10,20,30,10,2,40,50")
        End If
    End Sub

    <test>
    Private Sub post_inc_dec_fits_int_and_long_wraparound()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <assert.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "void main() {", character.newline,
                                   "  int x = -1;", character.newline,
                                   "  int p = x++;", character.newline,
                                   "  ::assert(p == -1, ""int post inc prev"");", character.newline,
                                   "  ::assert(x == 0, ""int post inc cur"");", character.newline,
                                   "  int y = 0;", character.newline,
                                   "  int q = y--;", character.newline,
                                   "  ::assert(q == 0, ""int post dec prev"");", character.newline,
                                   "  ::assert(y == -1, ""int post dec cur"");", character.newline,
                                   "  long lmax = ::to_long(18446744073709551615L);", character.newline,
                                   "  long lx = lmax;", character.newline,
                                   "  long lp = lx++;", character.newline,
                                   "  ::assert(lp == lmax, ""long post inc prev"");", character.newline,
                                   "  ::assert(lx == ::to_long(0), ""long post inc cur"");", character.newline,
                                   "  long ly = ::to_long(0);", character.newline,
                                   "  long lref = ::to_long(0);", character.newline,
                                   "  --lref;", character.newline,
                                   "  long lq = ly--;", character.newline,
                                   "  ::assert(lq == ::to_long(0), ""long post dec prev"");", character.newline,
                                   "  ::assert(ly == lref, ""long post dec cur"");", character.newline,
                                   "  long ld = lmax;", character.newline,
                                   "  long ldq = ld--;", character.newline,
                                   "  ::assert(ldq == lmax, ""long max post dec prev"");", character.newline,
                                   "  ::assert(ld == ::to_long(18446744073709551614L), ""long max post dec cur"");", character.newline,
                                   "  b2style::std_out(""ok"");", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ok")
        End If
    End Sub

    <test>
    Private Sub bottom_up_typedef_chain_resolves()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "typedef B C;", character.newline,
                                   "typedef int B;", character.newline,
                                   "void main() {", character.newline,
                                   "  C x = 42;", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42")
        End If
    End Sub

    <test>
    Private Sub empty_struct_copy_return_and_param_still_work()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct E {};", character.newline,
                                   "E make_e() {", character.newline,
                                   "  E e;", character.newline,
                                   "  return e;", character.newline,
                                   "}", character.newline,
                                   "void take_e(E x) {", character.newline,
                                   "  b2style::std_out(""ok"");", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  E e;", character.newline,
                                   "  E e2 = e;", character.newline,
                                   "  e2 = make_e();", character.newline,
                                   "  take_e(e2);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ok")
        End If
    End Sub

    <test>
    Private Sub include_once_canonicalizes_equivalent_paths()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(
               io,
               strcat("#include <b2style.h>", character.newline,
                      "#include <./b2style.h>", character.newline,
                      "#include ""b2style/../b2style.h""", character.newline,
                      "#include <b2style/stdio.h>", character.newline,
                      "#include <b2style/./stdio.h>", character.newline,
                      "void main() {", character.newline,
                      "  b2style::std_out(""ok"");", character.newline,
                      "}", character.newline),
               e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ok")
        End If
    End Sub

    Protected Sub New()
    End Sub
End Class

Public MustInherit Class b2style_test_runner
    Inherits b2style_test_runner_b3style_supported

    <test>
    Private Sub class_function_with_namespace()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.class_function_with_namespace.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "100200")
    End Sub

    <test>
    Private Sub delegate_ref()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.delegate_ref.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "100101")
    End Sub

    <test>
    Private Sub delegate_template()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.delegate_template.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "2abc1")
    End Sub

    <test>
    Private Sub function_ptr()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.function_ptr.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "10199")
    End Sub

    <test>
    Private Sub nested_template()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.nested_template.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "C")
    End Sub

    <test>
    Private Sub primitive_template()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.primitive_template.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "101101.11")
    End Sub

    <test>
    Private Sub reinterpret_cast()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.reinterpret_cast.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "-100100")
    End Sub

    <test>
    Private Sub reinterpret_cast_heap()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.reinterpret_cast_heap.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "-1010")
    End Sub

    <test>
    Private Sub reinterpret_cast_nested_struct_redefines_nested_type()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "struct InnerA {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "struct InnerB {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "struct OuterA {", character.newline,
                                   "  InnerA i;", character.newline,
                                   "};", character.newline,
                                   "struct OuterB {", character.newline,
                                   "  InnerB i;", character.newline,
                                   "};", character.newline,
                                   "void f(InnerA& a) {", character.newline,
                                   "  b2style::std_out(""A"");", character.newline,
                                   "  b2style::std_out(a.x);", character.newline,
                                   "}", character.newline,
                                   "void f(InnerB& b) {", character.newline,
                                   "  b2style::std_out(""B"");", character.newline,
                                   "  b2style::std_out(b.x);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  OuterA o;", character.newline,
                                   "  o.i.x = 7;", character.newline,
                                   "  f(o.i);", character.newline,
                                   "  InnerB__struct__type__id__type o.i.InnerB__struct__type__id;", character.newline,
                                   "  OuterB__struct__type__id__type o.OuterB__struct__type__id;", character.newline,
                                   "  reinterpret_cast(o, OuterB);", character.newline,
                                   "  f(o.i);", character.newline,
                                   "  reinterpret_cast(o, OuterA);", character.newline,
                                   "  f(o.i);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "A7B7A7")
    End Sub

    <test>
    Private Sub template()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.template.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "DE")
    End Sub

    <test>
    Private Sub template_with_different_length()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.template_with_different_length.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "12abc")
    End Sub

    <test>
    Private Sub template_wont_be_extended_twice()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.template_wont_be_extended_twice.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "24")
    End Sub

    <test>
    Private Sub template_inheritance_and_nested_templates_in_namespace()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace N {", character.newline,
                                   "  template <T>", character.newline,
                                   "  class TB {", character.newline,
                                   "    T v;", character.newline,
                                   "    ::void show_tb() {", character.newline,
                                   "      ::b2style::std_out(this.v);", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "  class TC : TB<::int> {", character.newline,
                                   "    ::int extra;", character.newline,
                                   "    ::void show_tc() {", character.newline,
                                   "      ::b2style::std_out(this.v + this.extra);", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "  template <T>", character.newline,
                                   "  class Inner {", character.newline,
                                   "    T x;", character.newline,
                                   "  };", character.newline,
                                   "  template <T>", character.newline,
                                   "  class Outer {", character.newline,
                                   "    T inner;", character.newline,
                                   "  };", character.newline,
                                   "  ::void use_nested() {", character.newline,
                                   "    Outer<Inner<::int>> o;", character.newline,
                                   "    o.inner.x = 99;", character.newline,
                                   "    ::b2style::std_out(o.inner.x);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::TC tc;", character.newline,
                                   "  tc.v = 30;", character.newline,
                                   "  tc.extra = 7;", character.newline,
                                   "  tc.show_tc();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(tc, N::TB<int>);", character.newline,
                                   "  tc.show_tb();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  N::use_nested();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  N::Outer<N::Inner<int>> o2;", character.newline,
                                   "  o2.inner.x = 88;", character.newline,
                                   "  b2style::std_out(o2.inner.x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "37,30,99,88")
    End Sub

    <test>
    Private Sub vector_destructor()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.vector_destructor.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(assertion.catch_thrown(Of executor_stop_error) _
                                                  (Sub()
                                                       direct_cast(Of simulator)(e).access_heap(0)
                                                   End Sub).error_type,
                        executor.error_type.heap_access_out_of_boundary)
    End Sub

    <test>
    Private Sub std_vector_construct_zero_reserve_and_destruct()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <assert.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#include <std/vector>", character.newline,
                                   "void main() {", character.newline,
                                   "  std::vector<int> v(0);", character.newline,
                                   "  ::assert(v.size() == 0, ""init size"");", character.newline,
                                   "  ::assert(v.capacity() == 0, ""init cap"");", character.newline,
                                   "  v.reserve(0);", character.newline,
                                   "  ::assert(v.capacity() == 0, ""reserve 0"");", character.newline,
                                   "  for (int i = 0; i < 6; i++) {", character.newline,
                                   "    v.push_back((i * 10) + 1);", character.newline,
                                   "  }", character.newline,
                                   "  ::assert(v.size() == 6, ""size after push"");", character.newline,
                                   "  int cap = v.capacity();", character.newline,
                                   "  ::assert(cap >= 6, ""cap after push"");", character.newline,
                                   "  v.reserve(2);", character.newline,
                                   "  v.reserve(0);", character.newline,
                                   "  v.reserve(cap);", character.newline,
                                   "  ::assert(v.capacity() == cap, ""reserve noop cap"");", character.newline,
                                   "  ::assert(v.size() == 6, ""reserve noop size"");", character.newline,
                                   "  v.reserve(20);", character.newline,
                                   "  ::assert(v.capacity() == 20, ""reserve grow cap"");", character.newline,
                                   "  ::assert(v.size() == 6, ""reserve grow size"");", character.newline,
                                   "  for (int i = 0; i < 6; i++) {", character.newline,
                                   "    ::assert(v.get(i) == ((i * 10) + 1), ""elem intact"");", character.newline,
                                   "  }", character.newline,
                                   "  v.destruct();", character.newline,
                                   "  ::assert(v.size() == 0, ""destruct size"");", character.newline,
                                   "  ::assert(v.capacity() == 0, ""destruct cap"");", character.newline,
                                   "  v.push_back(77);", character.newline,
                                   "  ::assert(v.size() == 1, ""reuse size"");", character.newline,
                                   "  ::assert(v.get(0) == 77, ""reuse elem"");", character.newline,
                                   "  b2style::std_out(""ok"");", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ok")
        End If
    End Sub

    <test>
    Private Sub global_template_instantiated_from_namespace()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "template <T> class Box {", character.newline,
                                   "  T v;", character.newline,
                                   "  T get() { return this.v; }", character.newline,
                                   "};", character.newline,
                                   "template <T> T id(T x) { return x; }", character.newline,
                                   "namespace N {", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    ::Box<::int> b;", character.newline,
                                   "    b.v = ::id<::int>(42);", character.newline,
                                   "    ::b2style::std_out(b.get());", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::run();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  Box<int> g;", character.newline,
                                   "  g.v = id<int>(7);", character.newline,
                                   "  b2style::std_out(g.get());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42,7")
        End If
    End Sub

    <test>
    Private Sub template_instantiated_in_inner_scope_remains_visible_globally()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "template <T> class Box {", character.newline,
                                   "  T v;", character.newline,
                                   "  T get() { return this.v; }", character.newline,
                                   "};", character.newline,
                                   "void helper() {", character.newline,
                                   "  Box<int> b;", character.newline,
                                   "  b.v = 11;", character.newline,
                                   "  b2style::std_out(b.get());", character.newline,
                                   "}", character.newline,
                                   "class Derived : Box<int> {", character.newline,
                                   "  int extra;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  helper();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  Derived d;", character.newline,
                                   "  d.v = 22;", character.newline,
                                   "  d.extra = 33;", character.newline,
                                   "  b2style::std_out(d.get());", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(d.extra);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  Box<int> b2;", character.newline,
                                   "  b2.v = 44;", character.newline,
                                   "  b2style::std_out(b2.get());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "11,22,33,44")
        End If
    End Sub

    <test>
    Private Sub class_inheritance_across_namespaces_normalizes_member_types()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class GlobalBase {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "namespace N {", character.newline,
                                   "  class Derived : ::GlobalBase {", character.newline,
                                   "    ::int y;", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "namespace A {", character.newline,
                                   "  struct Inner {", character.newline,
                                   "    ::int v;", character.newline,
                                   "  };", character.newline,
                                   "  class Base {", character.newline,
                                   "    Inner a;", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "class GlobalDerived : A::Base {", character.newline,
                                   "};", character.newline,
                                   "namespace B {", character.newline,
                                   "  class NsDerived : ::A::Base {", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::Derived nd;", character.newline,
                                   "  nd.x = 1;", character.newline,
                                   "  nd.y = 2;", character.newline,
                                   "  GlobalDerived gd;", character.newline,
                                   "  gd.a.v = 3;", character.newline,
                                   "  B::NsDerived bd;", character.newline,
                                   "  bd.a.v = 4;", character.newline,
                                   "  b2style::std_out(nd.x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(nd.y);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(gd.a.v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(bd.a.v);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "1,2,3,4")
        End If
    End Sub

    <test>
    Private Sub cross_namespace_override_of_template_class_method()
        ' End-to-end compilation of derived template methods stops at the pre-existing duplicate template name error
        ' (template_name_of omits parameter types), so verify cross-namespace override matching via class_def.
        Dim base_node As typed_node = Nothing
        assertion.is_true(b2style.nlp().parse(
            strcat("class Base {", character.newline,
                   "  ::int bias;", character.newline,
                   "  template <T> overridable T echo(T x) { return x; }", character.newline,
                   "  template <T> overridable T bump(T& x) { x = x + this.bias; return x; }", character.newline,
                   "  template <T> overridable T keep(T x) { return x; }", character.newline,
                   "};", character.newline),
            root:=base_node))
        Dim derived_node As typed_node = Nothing
        assertion.is_true(b2style.nlp().parse(
            strcat("class Derived : ::A::Base {", character.newline,
                   "  template <T> override T echo(T x) { return x + this.bias; }", character.newline,
                   "  template <T> override T bump(T& x) { x = x + (this.bias * 2); return x; }", character.newline,
                   "};", character.newline),
            root:=derived_node))
        Using s As New b2style.scope()
            Dim base_def As b2style.scope.class_def = Nothing
            Using s.current_namespace().define("::A")
                base_def = (New b2style.scope.class_def("Base")).with_funcs(base_node.child().child())
            End Using
            Using s.current_namespace().define("::B")
                Dim temps As vector(Of tuple(Of String, b2style.scope.class_def.function_def)) =
                    (New b2style.scope.class_def("Derived")).
                        with_funcs(derived_node.child().child()).
                        inherit_from(base_def).
                        temps().
                        collect_to(Of vector(Of tuple(Of String, b2style.scope.class_def.function_def)))()
                assertion.equal(temps.size(), CUInt(3))
                assertions.of(temps(0).second().content).contains("echo")
                assertions.of(temps(0).second().content).not_contains("reinterpret_cast")
                assertions.of(temps(1).second().content).contains("bump")
                assertions.of(temps(1).second().content).not_contains("reinterpret_cast")
                assertions.of(temps(2).second().content).contains("keep", "reinterpret_cast", "return")
            End Using
        End Using

        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(
               io,
               strcat("#include <b2style.h>", character.newline,
                      "#include <b2style/stdio.h>", character.newline,
                      "typedef string T;", character.newline,
                      "class C {", character.newline,
                      "  template <T> T id(T x) { return x; }", character.newline,
                      "  template <T> void inc(T& x) { x = x + 1; }", character.newline,
                      "};", character.newline,
                      "void main() {", character.newline,
                      "  C c;", character.newline,
                      "  int n = 41;", character.newline,
                      "  c.inc<int>(n);", character.newline,
                      "  b2style::std_out(c.id<int>(n));", character.newline,
                      "}", character.newline),
               e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42")
        End If

        assertions.of(error_event.capture_log(
            error_type.user,
            Sub()
                assertion.is_false(parse(
                    New console_io.test_wrapper(),
                    strcat("#include <b2style.h>", character.newline,
                           "class Dup {", character.newline,
                           "  template <T, T> T f(T x) { return x; }", character.newline,
                           "};", character.newline,
                           "void main() {}", character.newline),
                    Nothing))
            End Sub)).contains("T, T")
    End Sub

    <test>
    Private Sub cross_namespace_inheritance_normalizes_template_type_args()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(
               io,
               strcat("#include <b2style.h>", character.newline,
                      "#include <b2style/stdio.h>", character.newline,
                      "template <T> class Box {", character.newline,
                      "  T item;", character.newline,
                      "};", character.newline,
                      "template <T, U> class Pair {", character.newline,
                      "  T first;", character.newline,
                      "  U second;", character.newline,
                      "};", character.newline,
                      "namespace A {", character.newline,
                      "  struct Inner {", character.newline,
                      "    ::int v;", character.newline,
                      "  };", character.newline,
                      "  class Base {", character.newline,
                      "    ::Box<Inner> b;", character.newline,
                      "    ::Pair<Inner, ::Box<Inner>> p;", character.newline,
                      "    ::Box<Inner> get_box() { return this.b; }", character.newline,
                      "    ::void set_box(::Box<Inner>& x) { this.b = x; }", character.newline,
                      "    overridable ::int score(::Box<Inner> x) { return x.item.v + this.b.item.v; }", character.newline,
                      "  };", character.newline,
                      "}", character.newline,
                      "class GlobalDerived : A::Base {", character.newline,
                      "};", character.newline,
                      "namespace B {", character.newline,
                      "  struct Inner {", character.newline,
                      "    ::string wrong;", character.newline,
                      "  };", character.newline,
                      "  class NsDerived : ::A::Base {", character.newline,
                      "    override ::int score(::Box<::A::Inner> x) { return (x.item.v * 10) + this.b.item.v; }", character.newline,
                      "  };", character.newline,
                      "}", character.newline,
                      "void main() {", character.newline,
                      "  Box<A::Inner> arg;", character.newline,
                      "  arg.item.v = 3;", character.newline,
                      "  GlobalDerived gd;", character.newline,
                      "  gd.set_box(arg);", character.newline,
                      "  gd.p.first.v = 4;", character.newline,
                      "  gd.p.second.item.v = 5;", character.newline,
                      "  Box<A::Inner> gb = gd.get_box();", character.newline,
                      "  B::NsDerived nd;", character.newline,
                      "  nd.set_box(arg);", character.newline,
                      "  nd.p.first.v = 6;", character.newline,
                      "  nd.p.second.item.v = 7;", character.newline,
                      "  Box<A::Inner> nb = nd.get_box();", character.newline,
                      "  arg.item.v = 2;", character.newline,
                      "  b2style::std_out(gb.item.v);", character.newline,
                      "  b2style::std_out("","");", character.newline,
                      "  b2style::std_out(gd.p.first.v);", character.newline,
                      "  b2style::std_out("","");", character.newline,
                      "  b2style::std_out(gd.p.second.item.v);", character.newline,
                      "  b2style::std_out("","");", character.newline,
                      "  b2style::std_out(gd.score(arg));", character.newline,
                      "  b2style::std_out("";"");", character.newline,
                      "  b2style::std_out(nb.item.v);", character.newline,
                      "  b2style::std_out("","");", character.newline,
                      "  b2style::std_out(nd.p.first.v);", character.newline,
                      "  b2style::std_out("","");", character.newline,
                      "  b2style::std_out(nd.p.second.item.v);", character.newline,
                      "  b2style::std_out("","");", character.newline,
                      "  b2style::std_out(nd.score(arg));", character.newline,
                      "}", character.newline),
               e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "3,4,5,5;3,6,7,23")
        End If

        Dim tpl_node As typed_node = Nothing
        assertion.is_true(b2style.nlp().parse(
            strcat("class TplBase {", character.newline,
                   "  template <T> ::Pair<Inner, T> wrap(::Box<T>& x, T y) { ::Pair<Inner, T> r; return r; }", character.newline,
                   "};", character.newline),
            root:=tpl_node))
        Using s As New b2style.scope()
            Using s.current_namespace().define("::A")
                Dim temps As vector(Of tuple(Of String, b2style.scope.class_def.function_def)) =
                    (New b2style.scope.class_def("TplBase")).
                        with_funcs(tpl_node.child().child()).
                        temps().
                        collect_to(Of vector(Of tuple(Of String, b2style.scope.class_def.function_def)))()
                assertion.equal(temps.size(), uint32_1)
                assertions.of(temps(0).second().content).contains("::Pair<::A::Inner,T>", "::Box<T>&", "T y")
            End Using
        End Using
    End Sub

    Protected Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class b2style_test
    Inherits b2style_test_runner

    Protected Overrides Function parse(ByVal io As console_io.test_wrapper,
                                       ByVal content As String,
                                       ByRef o As executor) As Boolean
        Return b2style.with_functions(New interrupts(+io)).compile(content, o)
    End Function

    <test>
    Private Sub nlp_parsable()
        assertion.is_true(nlp.of_file(b2style.nlexer_rule, b2style.syntaxer_rule, Nothing))
    End Sub

    ' TODO: This test is very slow in b3style_b2style_b3style_test due to the rule matching performance.
    ' 3 seconds vs 10 minutes.
    <test>
    Private Sub order_of_operators()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.order_of_operators.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "15")
        ' TODO:
        ' Expected:
        ' 1 + 6 + 4 - 30912
        ' =-30901
        ' Actually:
        ' 1 + (2 * (3 + (4 - (5 * 6 * 7 * 8 * ( 9 / ( 10 * (11 + 12)))))))
        ' =1 + (2 * (3 + 4))
        ' =15
        ' But it may not be handled by b2style.
    End Sub

    ' This test triggers a compiler error on b3style.
    <test>
    Private Sub reinterpret_cast_to_a_different_class_type()
        Dim e As executor = Nothing
        assertion.is_true(parse(New console_io.test_wrapper(),
                                _b2style_test_data.reinterpret_cast_to_a_different_class_type.as_text(),
                                e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
    End Sub

    ' b3style uses ::type0 instead of type0, etc.
    <test>
    Private Sub __func__()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _b2style_test_data.__func__.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output().Trim(), String.Join(character.newline,
            "type0 main([])",
            "type0 std_out:C__struct__type__id__type([this.C__struct__type__id: C__struct__type__id__type&])",
            "type0 N__print([])",
            "type0 N__f2:Integer:String([N__x: Integer, N__s: String])"))
    End Sub

    Private Sub New()
    End Sub
End Class
