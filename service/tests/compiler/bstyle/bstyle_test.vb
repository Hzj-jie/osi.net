
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.template
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.automata
Imports osi.service.compiler
Imports osi.service.interpreter.primitive
Imports osi.service.resource

Public MustInherit Class bstyle_test_runner
    Protected MustOverride Function parse(ByVal io As console_io.test_wrapper,
                                          ByVal content As String,
                                          ByRef o As executor) As Boolean

    <test>
    Private Sub case1()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.case1.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "Hello World")
    End Sub

    <test>
    Private Sub case2()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.case2.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), strncat("", "False", 100))
    End Sub

    <test>
    Private Sub global_variable()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.global_variable.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "TrueFalse")
    End Sub

    <test>
    Private Sub overload_function()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.overload_function.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "TrueFalseFalseTrue")
    End Sub

    <test>
    Private Sub single_level_struct()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.single_level_struct.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "dabc")
    End Sub

    <test>
    Private Sub nested_struct()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.nested_struct.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "dd")
    End Sub

    <test>
    Private Sub function_struct()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.function_struct.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abcdef")
    End Sub

    <test>
    Private Sub return_struct()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.return_struct.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abcdef")
    End Sub

    <test>
    Private Sub call_struct_on_heap()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.call_struct_on_heap.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "abcd")
    End Sub

    <test>
    Private Sub for_loop()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.for_loop.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), character.newline)
    End Sub

    <test>
    Private Sub empty_struct_overloads()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.empty_struct_overloads.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "DE")
    End Sub

    <test>
    Private Sub delegate_()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.[delegate].as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "fg")
    End Sub

    <test>
    Private Sub statement()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, _bstyle_test_data.statement.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "std_out ( __STATEMENT__ ) ;string s = __STATEMENT__ ;")
    End Sub

    <test>
    Private Sub for_loop_omitted_condition()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "void inc(int& x) {", character.newline,
                                   "  int one = 1;", character.newline,
                                   "  logic ""add x x one"";", character.newline,
                                   "}", character.newline,
                                   "bool eq(int x, int y) {", character.newline,
                                   "  bool r;", character.newline,
                                   "  logic ""equal r x y"";", character.newline,
                                   "  return r;", character.newline,
                                   "}", character.newline,
                                   "void run_count() {", character.newline,
                                   "  for (int i = 0; ; inc(i)) {", character.newline,
                                   "    if (eq(i, 5)) {", character.newline,
                                   "      putchar(100);", character.newline,
                                   "      return;", character.newline,
                                   "    }", character.newline,
                                   "    putchar(65);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void run_empty() {", character.newline,
                                   "  for (; ; ) {", character.newline,
                                   "    putchar(66);", character.newline,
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
        assertion.equal(io.output(), "AAAAAdB")
    End Sub

    <test>
    Private Sub heap_element_loop_condition()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "void inc(int& x) {", character.newline,
                                   "  int one = 1;", character.newline,
                                   "  logic ""add x x one"";", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  bool a[4];", character.newline,
                                   "  a[0] = true;", character.newline,
                                   "  a[1] = true;", character.newline,
                                   "  a[2] = true;", character.newline,
                                   "  a[3] = false;", character.newline,
                                   "  int i = 0;", character.newline,
                                   "  while (a[i]) {", character.newline,
                                   "    putchar(65);", character.newline,
                                   "    inc(i);", character.newline,
                                   "  }", character.newline,
                                   "  int b[4];", character.newline,
                                   "  b[0] = 2;", character.newline,
                                   "  b[1] = 1;", character.newline,
                                   "  b[2] = 0;", character.newline,
                                   "  b[3] = 5;", character.newline,
                                   "  for (int j = 0; b[j]; inc(j)) {", character.newline,
                                   "    putchar(66);", character.newline,
                                   "  }", character.newline,
                                   "  if (a[0]) {", character.newline,
                                   "    putchar(67);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "AAABBC")
    End Sub

    <test>
    Private Sub undefine_and_redeclare_nested_struct()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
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
                                   "  o.m.l.x = 65;", character.newline,
                                   "  putchar(o.m.l.x);", character.newline,
                                   "  undefine(o);", character.newline,
                                   "  Outer o;", character.newline,
                                   "  o.m.l.x = 66;", character.newline,
                                   "  putchar(o.m.l.x);", character.newline,
                                   "  Leaf s;", character.newline,
                                   "  s.x = 67;", character.newline,
                                   "  putchar(s.x);", character.newline,
                                   "  undefine(s);", character.newline,
                                   "  Leaf s;", character.newline,
                                   "  s.x = 68;", character.newline,
                                   "  putchar(s.x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABCD")
    End Sub

    <test>
    Private Sub static_cast_nested_struct_roundtrip()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "struct Inner {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "struct Outer {", character.newline,
                                   "  Inner a;", character.newline,
                                   "};", character.newline,
                                   "void inspect(type_ptr p) {", character.newline,
                                   "  static_cast(p, Outer);", character.newline,
                                   "  Inner j;", character.newline,
                                   "  j = p.a[0];", character.newline,
                                   "  putchar(j.x);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Outer s[2];", character.newline,
                                   "  s.a.x[0] = 65;", character.newline,
                                   "  s.a.x[1] = 66;", character.newline,
                                   "  static_cast(s, type_ptr);", character.newline,
                                   "  static_cast(s, Outer);", character.newline,
                                   "  Inner i;", character.newline,
                                   "  i = s.a[0];", character.newline,
                                   "  putchar(i.x);", character.newline,
                                   "  i = s.a[1];", character.newline,
                                   "  putchar(i.x);", character.newline,
                                   "  static_cast(s, type_ptr);", character.newline,
                                   "  inspect(s);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABA")
    End Sub

    <test>
    Private Sub string_literal_escaped_trailing_quotes()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "void print(string i) {", character.newline,
                                   "  string temp;", character.newline,
                                   "  logic ""interrupt stdout i temp"";", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  print(""\"""");", character.newline,
                                   "  print(""|"");", character.newline,
                                   "  print(""\""hello\"""");", character.newline,
                                   "  print(""|"");", character.newline,
                                   "  print("""");", character.newline,
                                   "  print(""|"");", character.newline,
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
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "#define FOO", character.newline,
                                   "#define FOO", character.newline,
                                   "#define BSTYLE", character.newline,
                                   "#define B3STYLE", character.newline,
                                   "void main() {", character.newline,
                                   "  #ifdef FOO", character.newline,
                                   "    putchar(65);", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef BSTYLE", character.newline,
                                   "    putchar(66);", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef B3STYLE", character.newline,
                                   "    putchar(67);", character.newline,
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
    Private Sub struct_reusing_typedef_alias_preserves_primitive_type()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "typedef int INT;", character.newline,
                                   "struct INT {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  INT i;", character.newline,
                                   "  i.x = 65;", character.newline,
                                   "  int a;", character.newline,
                                   "  a = 66;", character.newline,
                                   "  putchar(i.x);", character.newline,
                                   "  putchar(a);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "AB")
    End Sub

    <test>
    Private Sub undefine_and_redeclare_delegate_and_shadowing_local()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "void f1() { putchar(65); }", character.newline,
                                   "void f2() { putchar(66); }", character.newline,
                                   "void main() {", character.newline,
                                   "  func d;", character.newline,
                                   "  d = f1;", character.newline,
                                   "  d();", character.newline,
                                   "  undefine(d);", character.newline,
                                   "  func d;", character.newline,
                                   "  d = f2;", character.newline,
                                   "  d();", character.newline,
                                   "  {", character.newline,
                                   "    int d;", character.newline,
                                   "    d = 67;", character.newline,
                                   "    putchar(d);", character.newline,
                                   "    undefine(d);", character.newline,
                                   "  }", character.newline,
                                   "  d();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABCB")
    End Sub

    <test>
    Private Sub delegate_reusing_typedef_alias_preserves_primitive_type()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "typedef int F;", character.newline,
                                   "delegate void F(int);", character.newline,
                                   "void emit(int x) { putchar(x); }", character.newline,
                                   "void main() {", character.newline,
                                   "  F fn;", character.newline,
                                   "  fn = emit;", character.newline,
                                   "  int a;", character.newline,
                                   "  a = 65;", character.newline,
                                   "  fn(a);", character.newline,
                                   "  a = 66;", character.newline,
                                   "  putchar(a);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "AB")
    End Sub

    <test>
    Private Sub static_cast_multiple_in_same_scope()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "struct Pair {", character.newline,
                                   "  int a;", character.newline,
                                   "  int b;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  Pair p1[1];", character.newline,
                                   "  p1.a[0] = 65;", character.newline,
                                   "  p1.b[0] = 66;", character.newline,
                                   "  Pair p2[1];", character.newline,
                                   "  p2.a[0] = 67;", character.newline,
                                   "  p2.b[0] = 68;", character.newline,
                                   "  static_cast(p1, type_ptr);", character.newline,
                                   "  static_cast(p2, type_ptr);", character.newline,
                                   "  static_cast(p1, Pair);", character.newline,
                                   "  static_cast(p2, Pair);", character.newline,
                                   "  putchar(p1.a[0]);", character.newline,
                                   "  putchar(p1.b[0]);", character.newline,
                                   "  putchar(p2.a[0]);", character.newline,
                                   "  putchar(p2.b[0]);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABCD")
    End Sub

    <test>
    Private Sub inner_scope_delegate_shadows_outer_typedef()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "typedef int F;", character.newline,
                                   "void emit(int x) { putchar(x); }", character.newline,
                                   "void in_func() {", character.newline,
                                   "  delegate void F(int);", character.newline,
                                   "  typedef F FAlias;", character.newline,
                                   "  FAlias fn;", character.newline,
                                   "  fn = emit;", character.newline,
                                   "  int v;", character.newline,
                                   "  v = 65;", character.newline,
                                   "  fn(v);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  in_func();", character.newline,
                                   "  F outer_f;", character.newline,
                                   "  outer_f = 66;", character.newline,
                                   "  putchar(outer_f);", character.newline,
                                   "  typedef int G;", character.newline,
                                   "  {", character.newline,
                                   "    delegate void G(int);", character.newline,
                                   "    G fn;", character.newline,
                                   "    fn = emit;", character.newline,
                                   "    int v;", character.newline,
                                   "    v = 67;", character.newline,
                                   "    fn(v);", character.newline,
                                   "  }", character.newline,
                                   "  G outer_g;", character.newline,
                                   "  outer_g = 68;", character.newline,
                                   "  putchar(outer_g);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABCD")
    End Sub

    <test>
    Private Sub delegate_with_struct_params_ref_and_return()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "struct Inner { int a; };", character.newline,
                                   "struct Outer { Inner inner; int b; };", character.newline,
                                   "typedef Outer OuterAlias;", character.newline,
                                   "delegate OuterAlias Transform(OuterAlias);", character.newline,
                                   "delegate void SwapFields(OuterAlias&);", character.newline,
                                   "Outer flip(Outer x) {", character.newline,
                                   "  Outer r;", character.newline,
                                   "  r.inner.a = x.b;", character.newline,
                                   "  r.b = x.inner.a;", character.newline,
                                   "  return r;", character.newline,
                                   "}", character.newline,
                                   "void swap_fields(Outer& x) {", character.newline,
                                   "  int t;", character.newline,
                                   "  t = x.inner.a;", character.newline,
                                   "  x.inner.a = x.b;", character.newline,
                                   "  x.b = t;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Outer o;", character.newline,
                                   "  o.inner.a = 65;", character.newline,
                                   "  o.b = 66;", character.newline,
                                   "  Transform f;", character.newline,
                                   "  f = flip;", character.newline,
                                   "  Outer res;", character.newline,
                                   "  res = f(o);", character.newline,
                                   "  putchar(res.inner.a);", character.newline,
                                   "  putchar(res.b);", character.newline,
                                   "  SwapFields sf;", character.newline,
                                   "  sf = swap_fields;", character.newline,
                                   "  sf(res);", character.newline,
                                   "  putchar(res.inner.a);", character.newline,
                                   "  putchar(res.b);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "BAAB")
    End Sub

    <test>
    Private Sub call_delegate_member_on_struct()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "delegate int Pick(int, int);", character.newline,
                                   "delegate void Emit(int);", character.newline,
                                   "struct S { Pick fn; Emit emit; };", character.newline,
                                   "int pick_second(int a, int b) {", character.newline,
                                   "  return b;", character.newline,
                                   "}", character.newline,
                                   "void out_char(int x) {", character.newline,
                                   "  putchar(x);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  S s;", character.newline,
                                   "  s.fn = pick_second;", character.newline,
                                   "  s.emit = out_char;", character.newline,
                                   "  int c;", character.newline,
                                   "  c = s.fn(65, 66);", character.newline,
                                   "  s.emit(c);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "B")
    End Sub

    <test>
    Private Sub reinterpret_cast_delegate_types()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "delegate int Fn1(int);", character.newline,
                                   "delegate int Fn2(int, int);", character.newline,
                                   "int id(int x) { return x; }", character.newline,
                                   "int pick_second(int a, int b) { return b; }", character.newline,
                                   "void main() {", character.newline,
                                   "  int x;", character.newline,
                                   "  {", character.newline,
                                   "    reinterpret_cast(x, Fn1);", character.newline,
                                   "    x = id;", character.newline,
                                   "  }", character.newline,
                                   "  putchar(x(65));", character.newline,
                                   "  reinterpret_cast(x, Fn2);", character.newline,
                                   "  x = pick_second;", character.newline,
                                   "  putchar(x(65, 66));", character.newline,
                                   "  reinterpret_cast(x, int);", character.newline,
                                   "  x = 67;", character.newline,
                                   "  putchar(x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABC")

        Dim invalid As String = strcat("#include <bstyle.h>", character.newline,
                                       "delegate int Fn1(int);", character.newline,
                                       "int id(int x) { return x; }", character.newline,
                                       "void main() {", character.newline,
                                       "  Fn1 d;", character.newline,
                                       "  d = id;", character.newline,
                                       "  reinterpret_cast(d, int);", character.newline,
                                       "  int r;", character.newline,
                                       "  r = d(65);", character.newline,
                                       "}", character.newline)
        error_event.capture_log(
            error_type.user,
            Sub()
                Dim bad As executor = Nothing
                assertion.is_false(parse(New console_io.test_wrapper(), invalid, bad))
            End Sub)
    End Sub

    <test>
    Private Sub single_statement_control_flow_scopes()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "#define KEEP_LOCAL", character.newline,
                                   "void main() {", character.newline,
                                   "  if (true) int x = 1;", character.newline,
                                   "  else int x = 2;", character.newline,
                                   "  int x;", character.newline,
                                   "  x = 65;", character.newline,
                                   "  putchar(x);", character.newline,
                                   "  while (false) int y = 1;", character.newline,
                                   "  int y;", character.newline,
                                   "  y = 66;", character.newline,
                                   "  putchar(y);", character.newline,
                                   "  for (int i = 0; false; ) int z = 1;", character.newline,
                                   "  int z;", character.newline,
                                   "  z = 67;", character.newline,
                                   "  putchar(z);", character.newline,
                                   "  #ifdef KEEP_LOCAL", character.newline,
                                   "    int kept;", character.newline,
                                   "    kept = 68;", character.newline,
                                   "  #endif", character.newline,
                                   "  putchar(kept);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABCD")

        Dim leaked As String = strcat("#include <bstyle.h>", character.newline,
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
    Private Sub heap_declaration_shadowing_size_variable()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "int gn;", character.newline,
                                   "void main() {", character.newline,
                                   "  gn = 3;", character.newline,
                                   "  {", character.newline,
                                   "    int gn[gn];", character.newline,
                                   "    gn[0] = 65;", character.newline,
                                   "    gn[2] = 66;", character.newline,
                                   "    putchar(gn[0]);", character.newline,
                                   "    putchar(gn[2]);", character.newline,
                                   "  }", character.newline,
                                   "  int n;", character.newline,
                                   "  n = 3;", character.newline,
                                   "  {", character.newline,
                                   "    int n[n];", character.newline,
                                   "    n[0] = 67;", character.newline,
                                   "    n[2] = 68;", character.newline,
                                   "    putchar(n[0]);", character.newline,
                                   "    putchar(n[2]);", character.newline,
                                   "  }", character.newline,
                                   "  int a[1];", character.newline,
                                   "  a[0] = 2;", character.newline,
                                   "  {", character.newline,
                                   "    int a[a[0]];", character.newline,
                                   "    a[0] = 69;", character.newline,
                                   "    a[1] = 70;", character.newline,
                                   "    putchar(a[0]);", character.newline,
                                   "    putchar(a[1]);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABCDEF")
    End Sub

    <test>
    Private Sub empty_inline_logic()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "logic """";", character.newline,
                                   "void main() {", character.newline,
                                   "  logic """";", character.newline,
                                   "  putchar(79);", character.newline,
                                   "  putchar(75);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "OK")
        End If
    End Sub

    <test>
    Private Sub root_scope_statement()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "void std_out(string i) {", character.newline,
                                   "  string tmp;", character.newline,
                                   "  logic ""interrupt stdout i tmp"";", character.newline,
                                   "}", character.newline,
                                   "string s = __STATEMENT__;", character.newline,
                                   "void main() {", character.newline,
                                   "  std_out(s);", character.newline,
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
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "delegate int D(int);", character.newline,
                                   "int id_int(int x) {", character.newline,
                                   "  return x;", character.newline,
                                   "}", character.newline,
                                   "string id_str(string s) {", character.newline,
                                   "  return s;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  D outer_d;", character.newline,
                                   "  outer_d = id_int;", character.newline,
                                   "  {", character.newline,
                                   "    delegate string D(string);", character.newline,
                                   "    D inner_d;", character.newline,
                                   "    inner_d = id_str;", character.newline,
                                   "    int v;", character.newline,
                                   "    v = outer_d(65);", character.newline,
                                   "    putchar(v);", character.newline,
                                   "    string t;", character.newline,
                                   "    t = inner_d(""B"");", character.newline,
                                   "    string tmp;", character.newline,
                                   "    logic ""interrupt stdout t tmp"";", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "AB")
        End If
    End Sub

    <test>
    Private Sub aliased_ref_and_value_argument_preserves_value()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "void add_into(int& a, int b) {", character.newline,
                                   "  logic ""add a a b"";", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  int x;", character.newline,
                                   "  x = 33;", character.newline,
                                   "  add_into(x, x);", character.newline,
                                   "  putchar(x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "B")
        End If
    End Sub

    <test>
    Private Sub struct_heap_declaration_shadowing_length()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "struct S { int v; };", character.newline,
                                   "struct Pair { int x; int y; };", character.newline,
                                   "void main() {", character.newline,
                                   "  int n;", character.newline,
                                   "  n = 3;", character.newline,
                                   "  {", character.newline,
                                   "    S n[n];", character.newline,
                                   "    n.v[2] = 65;", character.newline,
                                   "    putchar(n.v[2]);", character.newline,
                                   "  }", character.newline,
                                   "  Pair a;", character.newline,
                                   "  a.x = 3;", character.newline,
                                   "  a.y = 99;", character.newline,
                                   "  {", character.newline,
                                   "    Pair a[a.x];", character.newline,
                                   "    a.x[0] = 66;", character.newline,
                                   "    a.y[2] = 67;", character.newline,
                                   "    putchar(a.x[0]);", character.newline,
                                   "    putchar(a.y[2]);", character.newline,
                                   "    a.x[0] = 3;", character.newline,
                                   "    {", character.newline,
                                   "      Pair a[a.x[0]];", character.newline,
                                   "      a.x[2] = 68;", character.newline,
                                   "      a.y[2] = 69;", character.newline,
                                   "      putchar(a.x[2]);", character.newline,
                                   "      putchar(a.y[2]);", character.newline,
                                   "    }", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ABCDE")
        End If
    End Sub

    <test>
    Private Sub struct_copy_heap_index_self_aliasing()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "struct Pair { int x; int y; };", character.newline,
                                   "void main() {", character.newline,
                                   "  Pair a[3];", character.newline,
                                   "  a.x[0] = 1;", character.newline,
                                   "  a.y[0] = 65;", character.newline,
                                   "  a.x[1] = 2;", character.newline,
                                   "  a.y[1] = 66;", character.newline,
                                   "  a.x[2] = 0;", character.newline,
                                   "  a.y[2] = 67;", character.newline,
                                   "  Pair s;", character.newline,
                                   "  s.x = 0;", character.newline,
                                   "  s.y = 88;", character.newline,
                                   "  int i;", character.newline,
                                   "  i = 0;", character.newline,
                                   "  int limit;", character.newline,
                                   "  limit = 6;", character.newline,
                                   "  bool cond;", character.newline,
                                   "  logic ""less cond i limit"";", character.newline,
                                   "  while (cond) {", character.newline,
                                   "    s = a[s.x];", character.newline,
                                   "    putchar(s.y);", character.newline,
                                   "    logic ""add i i @@prefixes@constants@int_1"";", character.newline,
                                   "    logic ""less cond i limit"";", character.newline,
                                   "  }", character.newline,
                                   "  a.x[0] = 0;", character.newline,
                                   "  a.y[0] = 88;", character.newline,
                                   "  a.x[1] = 2;", character.newline,
                                   "  a.y[1] = 68;", character.newline,
                                   "  a.x[2] = 1;", character.newline,
                                   "  a.y[2] = 69;", character.newline,
                                   "  a[a.x[0]] = a[1];", character.newline,
                                   "  putchar(a.y[0]);", character.newline,
                                   "  putchar(a.y[2]);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(io, src, e)) AndAlso assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ABCABCDE")
        End If
    End Sub

    <test>
    Private Sub include_once_canonicalizes_equivalent_paths()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(parse(
               io,
               strcat("#include <bstyle.h>", character.newline,
                      "#include <./bstyle.h>", character.newline,
                      "#include ""bstyle/../bstyle.h""", character.newline,
                      "#include <bstyle/int.h>", character.newline,
                      "#include <bstyle/./int.h>", character.newline,
                      "#include <stdio.h>", character.newline,
                      "void main() {", character.newline,
                      "  putchar(65);", character.newline,
                      "}", character.newline),
               e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "A")
        End If
    End Sub

    Protected Sub New()
    End Sub
End Class

<test>
Public NotInheritable Class bstyle_test
    Inherits bstyle_test_runner

    Protected Overrides Function parse(ByVal io As console_io.test_wrapper,
                                       ByVal content As String,
                                       ByRef o As executor) As Boolean
        Return bstyle.with_functions(New interrupts(+io)).compile(content, o)
    End Function

    <test>
    Private Sub nlp_parsable()
        assertion.is_true(nlp.of_file(bstyle.nlexer_rule, bstyle.syntaxer_rule, Nothing))
    End Sub

    <test>
    Private Sub real__file__()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        Using bstyle.parse_wrapper.with_current_file("real__file__.txt")
            assertion.is_true(bstyle.with_functions(New interrupts(+io)).
                                     compile(_bstyle_test_data.real__file__.as_text(), e))
        End Using
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "real__file__.txt")
    End Sub

    <test>
    Private Sub predefined_def()
        Dim e As executor = Nothing
        assertion.is_true(bstyle.with_default_functions().compile(_bstyle_test_data.predefined_def.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
    End Sub

    ' b3style treat f.f() as f(f) / class function.
    <test>
    Private Sub func_name_with_dot()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(bstyle.with_functions(New interrupts(+io)).
                                 compile(_bstyle_test_data.func_name_with_dot.as_text(), e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output().Length(), 2)
        assertion.equal(Convert.ToInt32(io.output()(0)), 1)
        assertion.equal(Convert.ToInt32(io.output()(1)), 2)
    End Sub

    <test>
    Private Sub delegate_assignment_heap_and_non_function_rvalues()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "void fa() { putchar(65); }", character.newline,
                                   "void fb() { putchar(66); }", character.newline,
                                   "func get_fb() {", character.newline,
                                   "  func r;", character.newline,
                                   "  r = fb;", character.newline,
                                   "  return r;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  func d1;", character.newline,
                                   "  func d2;", character.newline,
                                   "  func ds[2];", character.newline,
                                   "  d2 = fa;", character.newline,
                                   "  ds[0] = fa;", character.newline,
                                   "  ds[1] = d2;", character.newline,
                                   "  d1 = get_fb();", character.newline,
                                   "  d1();", character.newline,
                                   "  d1 = ds[0];", character.newline,
                                   "  d1();", character.newline,
                                   "  ds[1] = get_fb();", character.newline,
                                   "  d1 = ds[1];", character.newline,
                                   "  d1();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "BAB")
    End Sub

    <test>
    Private Sub bottom_up_typedef_chain_resolves()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "typedef B C;", character.newline,
                                   "typedef int B;", character.newline,
                                   "void main() {", character.newline,
                                   "  C x;", character.newline,
                                   "  x = 65;", character.newline,
                                   "  putchar(x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "A")
    End Sub

    <test>
    Private Sub empty_struct_copy_return_and_param_still_work()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "struct E {};", character.newline,
                                   "E make_e() {", character.newline,
                                   "  E e;", character.newline,
                                   "  return e;", character.newline,
                                   "}", character.newline,
                                   "void take_e(E x) {", character.newline,
                                   "  putchar(75);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  E e;", character.newline,
                                   "  E e2;", character.newline,
                                   "  e2 = e;", character.newline,
                                   "  e2 = make_e();", character.newline,
                                   "  take_e(e2);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "K")
    End Sub

    <test>
    Private Sub static_cast_typedef_type_ptr_roundtrip()
        Dim src As String = strcat("#include <bstyle.h>", character.newline,
                                   "#include <stdio.h>", character.newline,
                                   "typedef type_ptr my_ptr;", character.newline,
                                   "struct Pair { int a; int b; };", character.newline,
                                   "void main() {", character.newline,
                                   "  Pair s[1];", character.newline,
                                   "  s.a[0] = 65;", character.newline,
                                   "  s.b[0] = 66;", character.newline,
                                   "  static_cast(s, my_ptr);", character.newline,
                                   "  static_cast(s, Pair);", character.newline,
                                   "  putchar(s.a[0]);", character.newline,
                                   "  putchar(s.b[0]);", character.newline,
                                   "  static_cast(s, my_ptr);", character.newline,
                                   "  my_ptr p;", character.newline,
                                   "  p = s;", character.newline,
                                   "  static_cast(p, Pair);", character.newline,
                                   "  putchar(p.a[0]);", character.newline,
                                   "  putchar(p.b[0]);", character.newline,
                                   "  static_cast(p, my_ptr);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(parse(io, src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABAB")
    End Sub

    Private Sub New()
    End Sub
End Class
