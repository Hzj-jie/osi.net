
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

    <test>
    Private Shared Sub delegate_assignment_global_heap_and_rvalues()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "func global_d;", character.newline,
                                   "void fa() { b2style::std_out(""A""); }", character.newline,
                                   "void fb() { b2style::std_out(""B""); }", character.newline,
                                   "func get_fb() {", character.newline,
                                   "  func r;", character.newline,
                                   "  r = fb;", character.newline,
                                   "  return r;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  global_d = fa;", character.newline,
                                   "  func d1;", character.newline,
                                   "  d1 = global_d;", character.newline,
                                   "  d1();", character.newline,
                                   "  d1 = get_fb();", character.newline,
                                   "  d1();", character.newline,
                                   "  func ds[2];", character.newline,
                                   "  ds[0] = fa;", character.newline,
                                   "  ds[1] = d1;", character.newline,
                                   "  func x;", character.newline,
                                   "  x = ds[0];", character.newline,
                                   "  x();", character.newline,
                                   "  x = ds[1];", character.newline,
                                   "  x();", character.newline,
                                   "  global_d = get_fb();", character.newline,
                                   "  x = global_d;", character.newline,
                                   "  x();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "ABABB")
    End Sub

    <test>
    Private Shared Sub invoke_global_and_namespace_delegates()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "delegate int int_func(int);", character.newline,
                                   "func g;", character.newline,
                                   "int_func g_ret;", character.newline,
                                   "void print_a() { b2style::std_out(""A""); }", character.newline,
                                   "void print_b() { b2style::std_out(""B""); }", character.newline,
                                   "int inc(int x) { return x + 1; }", character.newline,
                                   "int dbl(int x) { return x + x; }", character.newline,
                                   "namespace N {", character.newline,
                                   "  ::func ng;", character.newline,
                                   "  ::int_func ng_ret;", character.newline,
                                   "  ::void call_local() {", character.newline,
                                   "    ng();", character.newline,
                                   "    ::b2style::std_out(ng_ret(7));", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  g = print_a;", character.newline,
                                   "  g_ret = inc;", character.newline,
                                   "  N::ng = print_b;", character.newline,
                                   "  N::ng_ret = dbl;", character.newline,
                                   "  g();", character.newline,
                                   "  b2style::std_out(g_ret(5));", character.newline,
                                   "  N::ng();", character.newline,
                                   "  b2style::std_out(N::ng_ret(4));", character.newline,
                                   "  N::call_local();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "A6B8B14")
    End Sub

    <test>
    Private Shared Sub reinterpret_cast_global_and_namespace_variables()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "class B {", character.newline,
                                   "  int x;", character.newline,
                                   "  overridable int f() {", character.newline,
                                   "    return this.x;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "class C : B {", character.newline,
                                   "  int y;", character.newline,
                                   "  override int f() {", character.newline,
                                   "    return this.x + this.y;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "void show(int& x) {", character.newline,
                                   "  b2style::std_out(""I"");", character.newline,
                                   "  b2style::std_out(x);", character.newline,
                                   "}", character.newline,
                                   "void show(type_ptr& x) {", character.newline,
                                   "  b2style::std_out(""P"");", character.newline,
                                   "}", character.newline,
                                   "int gx;", character.newline,
                                   "C gc;", character.newline,
                                   "namespace N {", character.newline,
                                   "  ::int nx;", character.newline,
                                   "  ::C nc;", character.newline,
                                   "  ::void test_unqualified() {", character.newline,
                                   "    nx = 7;", character.newline,
                                   "    reinterpret_cast(nx, ::type_ptr);", character.newline,
                                   "    ::show(nx);", character.newline,
                                   "    reinterpret_cast(nx, ::int);", character.newline,
                                   "    ::show(nx);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  gx = 42;", character.newline,
                                   "  show(gx);", character.newline,
                                   "  reinterpret_cast(gx, type_ptr);", character.newline,
                                   "  show(gx);", character.newline,
                                   "  reinterpret_cast(gx, int);", character.newline,
                                   "  show(gx);", character.newline,
                                   "  N::test_unqualified();", character.newline,
                                   "  N::nx = 9;", character.newline,
                                   "  reinterpret_cast(N::nx, type_ptr);", character.newline,
                                   "  show(N::nx);", character.newline,
                                   "  reinterpret_cast(N::nx, int);", character.newline,
                                   "  show(N::nx);", character.newline,
                                   "  gc.x = 1;", character.newline,
                                   "  gc.y = 2;", character.newline,
                                   "  b2style::std_out(gc.f());", character.newline,
                                   "  reinterpret_cast(gc, B);", character.newline,
                                   "  b2style::std_out(gc.f());", character.newline,
                                   "  reinterpret_cast(gc, C);", character.newline,
                                   "  b2style::std_out(gc.f());", character.newline,
                                   "  N::nc.x = 3;", character.newline,
                                   "  N::nc.y = 4;", character.newline,
                                   "  b2style::std_out(N::nc.f());", character.newline,
                                   "  reinterpret_cast(N::nc, B);", character.newline,
                                   "  b2style::std_out(N::nc.f());", character.newline,
                                   "  reinterpret_cast(N::nc, C);", character.newline,
                                   "  b2style::std_out(N::nc.f());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "I42PI42PI7PI9313737")
    End Sub

    <test>
    Private Shared Sub dealloc_and_undefine_global_and_namespace_primitives()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "int g_ptr;", character.newline,
                                   "int g_arr[2];", character.newline,
                                   "int g_val;", character.newline,
                                   "namespace N {", character.newline,
                                   "  ::int n_arr[2];", character.newline,
                                   "  ::int n_val;", character.newline,
                                   "  ::int n_unqual_arr[2];", character.newline,
                                   "  ::int n_unqual_val;", character.newline,
                                   "  ::void cleanup_unqualified() {", character.newline,
                                   "    n_unqual_arr[0] = 66;", character.newline,
                                   "    ::b2style::std_out(n_unqual_arr[0]);", character.newline,
                                   "    dealloc(n_unqual_arr);", character.newline,
                                   "    undefine(n_unqual_arr);", character.newline,
                                   "    n_unqual_val = 77;", character.newline,
                                   "    ::b2style::std_out(n_unqual_val);", character.newline,
                                   "    undefine(n_unqual_val);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  {", character.newline,
                                   "    int tmp[2];", character.newline,
                                   "    tmp[0] = 11;", character.newline,
                                   "    g_ptr = tmp;", character.newline,
                                   "    undefine(tmp);", character.newline,
                                   "  }", character.newline,
                                   "  b2style::std_out(g_ptr[0]);", character.newline,
                                   "  dealloc(g_ptr);", character.newline,
                                   "  g_arr[0] = 22;", character.newline,
                                   "  b2style::std_out(g_arr[0]);", character.newline,
                                   "  dealloc(g_arr);", character.newline,
                                   "  undefine(g_arr);", character.newline,
                                   "  g_val = 33;", character.newline,
                                   "  b2style::std_out(g_val);", character.newline,
                                   "  undefine(g_val);", character.newline,
                                   "  N::n_arr[0] = 44;", character.newline,
                                   "  b2style::std_out(N::n_arr[0]);", character.newline,
                                   "  dealloc(N::n_arr);", character.newline,
                                   "  undefine(N::n_arr);", character.newline,
                                   "  N::n_val = 55;", character.newline,
                                   "  b2style::std_out(N::n_val);", character.newline,
                                   "  undefine(N::n_val);", character.newline,
                                   "  N::cleanup_unqualified();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11223344556677")

        Dim use_after_undefine As String = strcat("#include <b2style.h>", character.newline,
                                                  "int g_val;", character.newline,
                                                  "void main() {", character.newline,
                                                  "  g_val = 1;", character.newline,
                                                  "  undefine(g_val);", character.newline,
                                                  "  g_val = 2;", character.newline,
                                                  "}", character.newline)
        Dim err_log As String = error_event.capture_log(
                                    error_type.user,
                                    Sub()
                                        assertion.is_false(b3style.with_default_functions().compile(use_after_undefine, Nothing))
                                    End Sub)
        assertions.of(err_log).contains("g_val")
    End Sub

    <test>
    Private Shared Sub duplicate_define_is_idempotent()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#define FOO", character.newline,
                                   "#define FOO", character.newline,
                                   "#define B3STYLE", character.newline,
                                   "void main() {", character.newline,
                                   "  #ifdef FOO", character.newline,
                                   "    b2style::std_out(""A"");", character.newline,
                                   "  #endif", character.newline,
                                   "  #ifdef B3STYLE", character.newline,
                                   "    b2style::std_out(""B"");", character.newline,
                                   "  #endif", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "AB")
    End Sub

    <test>
    Private Shared Sub template_function_normalizes_typedef_alias_in_b3style()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "typedef int my_int;", character.newline,
                                   "template <T>", character.newline,
                                   "T inc(T x) {", character.newline,
                                   "  return ++x;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  int a = 1;", character.newline,
                                   "  my_int b = 10;", character.newline,
                                   "  b2style::std_out(inc<int>(a));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(inc<my_int>(b));", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "2,11")
    End Sub

    <test>
    Private Shared Sub struct_reusing_typedef_alias_preserves_primitive_type()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "typedef int INT;", character.newline,
                                   "struct INT {", character.newline,
                                   "  int x;", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  INT i;", character.newline,
                                   "  i.x = 11;", character.newline,
                                   "  int a = 22;", character.newline,
                                   "  b2style::std_out(i.x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(a);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11,22")
    End Sub

    <test>
    Private Shared Sub undefine_and_redeclare_delegate_and_shadowing_local()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate void func();", character.newline,
                                   "void f1() { b2style::std_out(""A""); }", character.newline,
                                   "void f2() { b2style::std_out(""B""); }", character.newline,
                                   "void main() {", character.newline,
                                   "  func d;", character.newline,
                                   "  d = f1;", character.newline,
                                   "  d();", character.newline,
                                   "  undefine(d);", character.newline,
                                   "  func d;", character.newline,
                                   "  d = f2;", character.newline,
                                   "  d();", character.newline,
                                   "  {", character.newline,
                                   "    int d = 7;", character.newline,
                                   "    b2style::std_out(d);", character.newline,
                                   "    undefine(d);", character.newline,
                                   "  }", character.newline,
                                   "  d();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "AB7B")
    End Sub

    <test>
    Private Shared Sub delegate_reusing_typedef_alias_preserves_primitive_type()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "typedef int F;", character.newline,
                                   "delegate void F(int);", character.newline,
                                   "void emit(int x) { b2style::std_out(x); }", character.newline,
                                   "namespace N {", character.newline,
                                   "  typedef ::int G;", character.newline,
                                   "  delegate ::void G(::int);", character.newline,
                                   "  ::void emit_n(::int x) { ::b2style::std_out(x); }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  F fn;", character.newline,
                                   "  fn = emit;", character.newline,
                                   "  int a = 11;", character.newline,
                                   "  fn(a);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  N::G nfn;", character.newline,
                                   "  nfn = N::emit_n;", character.newline,
                                   "  int b = 22;", character.newline,
                                   "  nfn(b);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(a + b);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11,22,33")
    End Sub

    <test>
    Private Shared Sub namespace_inheritance_and_nested_templates_via_b2style_b3style()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace N {", character.newline,
                                   "  class B {", character.newline,
                                   "    ::int x;", character.newline,
                                   "    ::void show() { ::b2style::std_out(this.x); }", character.newline,
                                   "  };", character.newline,
                                   "  class C : B {", character.newline,
                                   "    ::int y;", character.newline,
                                   "    ::void sum() { ::b2style::std_out(this.x + this.y); }", character.newline,
                                   "  };", character.newline,
                                   "  template <T> class TB {", character.newline,
                                   "    T v;", character.newline,
                                   "    ::void show_tb() { ::b2style::std_out(this.v); }", character.newline,
                                   "  };", character.newline,
                                   "  class TC : TB<::int> {", character.newline,
                                   "    ::int extra;", character.newline,
                                   "    ::void show_tc() { ::b2style::std_out(this.v + this.extra); }", character.newline,
                                   "  };", character.newline,
                                   "  template <T> class Inner { T x; };", character.newline,
                                   "  template <T> class Outer { T inner; };", character.newline,
                                   "  ::void use_nested() {", character.newline,
                                   "    Outer<Inner<::int>> o;", character.newline,
                                   "    o.inner.x = 55;", character.newline,
                                   "    ::b2style::std_out(o.inner.x);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "class D : N::B {", character.newline,
                                   "  int z;", character.newline,
                                   "  void show_d() { b2style::std_out(this.x + this.z); }", character.newline,
                                   "};", character.newline,
                                   "namespace M {", character.newline,
                                   "  class E : ::N::B {", character.newline,
                                   "    ::int w;", character.newline,
                                   "    ::void show_e() { ::b2style::std_out(this.x + this.w); }", character.newline,
                                   "  };", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::C c; c.x = 2; c.y = 3; c.sum(); b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(c, N::B); c.show(); b2style::std_out("","");", character.newline,
                                   "  D d; d.x = 4; d.z = 5; d.show_d(); b2style::std_out("","");", character.newline,
                                   "  M::E e; e.x = 6; e.w = 7; e.show_e(); b2style::std_out("","");", character.newline,
                                   "  N::TC tc; tc.v = 8; tc.extra = 9; tc.show_tc(); b2style::std_out("","");", character.newline,
                                   "  reinterpret_cast(tc, N::TB<int>); tc.show_tb(); b2style::std_out("","");", character.newline,
                                   "  N::use_nested();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(New b2style.compile_wrapper_b3style(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "5,2,9,13,17,8,55")
    End Sub

    <test>
    Private Shared Sub inner_scope_delegate_shadows_outer_typedef()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "typedef int F;", character.newline,
                                   "void emit(int x) { b2style::std_out(x); }", character.newline,
                                   "void in_func() {", character.newline,
                                   "  delegate void F(int);", character.newline,
                                   "  typedef F FAlias;", character.newline,
                                   "  FAlias fn;", character.newline,
                                   "  fn = emit;", character.newline,
                                   "  fn(11);", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  in_func();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  F outer_f = 22;", character.newline,
                                   "  b2style::std_out(outer_f);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  typedef int G;", character.newline,
                                   "  {", character.newline,
                                   "    delegate void G(int);", character.newline,
                                   "    G fn;", character.newline,
                                   "    fn = emit;", character.newline,
                                   "    fn(33);", character.newline,
                                   "  }", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  G outer_g = 44;", character.newline,
                                   "  b2style::std_out(outer_g);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11,22,33,44")
    End Sub

    <test>
    Private Shared Sub delegate_with_struct_params_ref_and_return()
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
                                   "  o.inner.a = 3;", character.newline,
                                   "  o.b = 4;", character.newline,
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
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "4,3,14,23")
    End Sub

    <test>
    Private Shared Sub call_delegate_member_on_class_and_namespace_struct()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "delegate int Unary(int);", character.newline,
                                   "delegate void Emit(int);", character.newline,
                                   "int add1(int x) { return x + 1; }", character.newline,
                                   "void show_int(int x) { b2style::std_out(x); }", character.newline,
                                   "class C {", character.newline,
                                   "  Unary fn;", character.newline,
                                   "  Emit emit;", character.newline,
                                   "  int v;", character.newline,
                                   "  int get_v() { return this.v; }", character.newline,
                                   "};", character.newline,
                                   "namespace ns {", character.newline,
                                   "  struct Holder {", character.newline,
                                   "    ::Unary fn;", character.newline,
                                   "  };", character.newline,
                                   "  Holder s;", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  C c;", character.newline,
                                   "  c.fn = add1;", character.newline,
                                   "  c.emit = show_int;", character.newline,
                                   "  c.emit(c.fn(10));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  ns::s.fn = add1;", character.newline,
                                   "  b2style::std_out(ns::s.fn(20));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  C arr[1];", character.newline,
                                   "  arr[0].v = 7;", character.newline,
                                   "  b2style::std_out(arr[0].get_v());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e))
        assertion.is_not_null(e)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "11,21,7")
    End Sub

    <test>
    Private Shared Sub compile_preserves_executor_on_failure()
        Dim io As New console_io.test_wrapper()
        Dim sentinel As executor = New simulator(New interrupts(+io))
        Dim e As executor = sentinel
        error_event.capture_log(
            error_type.user,
            Sub()
                assertion.is_false(b3style.with_default_functions().compile("void main() { invalid syntax", e))
            End Sub)
        assertion.reference_equal(e, sentinel)

        assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(
            strcat("#include <b2style.h>", character.newline,
                   "#include <b2style/stdio.h>", character.newline,
                   "void main() {", character.newline,
                   "  b2style::std_out(""OK"");", character.newline,
                   "}", character.newline),
            e))
        assertion.is_not_null(e)
        assertion.not_reference_equal(e, sentinel)
        e.assert_execute_without_errors()
        assertion.equal(io.output(), "OK")
    End Sub

    <test>
    Private Shared Sub bottom_up_typedef_chain_resolves()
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
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42")
        End If
    End Sub

    <test>
    Private Shared Sub empty_struct_copy_return_and_param_still_work()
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
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "ok")
        End If
    End Sub

    <test>
    Private Shared Sub static_cast_typedef_type_ptr_roundtrip()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "typedef type_ptr my_ptr;", character.newline,
                                   "struct Pair { int a; int b; };", character.newline,
                                   "namespace ns {", character.newline,
                                   "  typedef ::type_ptr my_ptr;", character.newline,
                                   "  struct Pair { ::int a; ::int b; };", character.newline,
                                   "  ::void check() {", character.newline,
                                   "    Pair s[1];", character.newline,
                                   "    s[0].a = 3;", character.newline,
                                   "    s[0].b = 4;", character.newline,
                                   "    static_cast(s, my_ptr);", character.newline,
                                   "    static_cast(s, Pair);", character.newline,
                                   "    ::b2style::std_out(s[0].a);", character.newline,
                                   "    ::b2style::std_out(s[0].b);", character.newline,
                                   "    static_cast(s, my_ptr);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  Pair s[1];", character.newline,
                                   "  s[0].a = 1;", character.newline,
                                   "  s[0].b = 2;", character.newline,
                                   "  static_cast(s, my_ptr);", character.newline,
                                   "  static_cast(s, Pair);", character.newline,
                                   "  b2style::std_out(s[0].a);", character.newline,
                                   "  b2style::std_out(s[0].b);", character.newline,
                                   "  static_cast(s, my_ptr);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  ns::check();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "12,34")
        End If
    End Sub

    <test>
    Private Shared Sub class_shadows_outer_typedef_in_member_signatures()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#define INNER", character.newline,
                                   "typedef int Foo;", character.newline,
                                   "int get_global_before() { Foo x = 10; return x; }", character.newline,
                                   "class Foo {", character.newline,
                                   "  int v;", character.newline,
                                   "  void construct() {}", character.newline,
                                   "  void destruct() {}", character.newline,
                                   "  void copy_from(Foo& other) {", character.newline,
                                   "    this.v = other.v;", character.newline,
                                   "  }", character.newline,
                                   "  Foo clone() {", character.newline,
                                   "    Foo r;", character.newline,
                                   "    r.v = this.v + 1;", character.newline,
                                   "    return r;", character.newline,
                                   "  }", character.newline,
                                   "};", character.newline,
                                   "typedef int ScopedFoo;", character.newline,
                                   "namespace N {", character.newline,
                                   "  typedef ::int Foo;", character.newline,
                                   "  ::int get_before() { Foo x = 1; return x; }", character.newline,
                                   "  class Foo {", character.newline,
                                   "    ::int v;", character.newline,
                                   "    ::void construct() {}", character.newline,
                                   "    ::void destruct() {}", character.newline,
                                   "    ::void copy_from(Foo& other) {", character.newline,
                                   "      this.v = other.v;", character.newline,
                                   "    }", character.newline,
                                   "    ::void add_into(Foo& dst) {", character.newline,
                                   "      dst.v = this.v + 2;", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    ::b2style::std_out(get_before());", character.newline,
                                   "    Foo a;", character.newline,
                                   "    a.v = 4;", character.newline,
                                   "    Foo b;", character.newline,
                                   "    b.copy_from(a);", character.newline,
                                   "    Foo c;", character.newline,
                                   "    b.add_into(c);", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(b.v);", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(c.v);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  b2style::std_out(get_global_before());", character.newline,
                                   "  Foo a;", character.newline,
                                   "  a.v = 20;", character.newline,
                                   "  Foo b;", character.newline,
                                   "  b.copy_from(a);", character.newline,
                                   "  Foo c = b.clone();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(b.v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(c.v);", character.newline,
                                   "  b2style::std_out("";"");", character.newline,
                                   "  ScopedFoo before = 5;", character.newline,
                                   "  b2style::std_out(before);", character.newline,
                                   "  {", character.newline,
                                   "    #ifdef INNER", character.newline,
                                   "    class ScopedFoo {", character.newline,
                                   "      int v;", character.newline,
                                   "      void construct() {}", character.newline,
                                   "      void destruct() {}", character.newline,
                                   "      void copy_from(ScopedFoo& other) {", character.newline,
                                   "        this.v = other.v;", character.newline,
                                   "      }", character.newline,
                                   "      ScopedFoo clone() {", character.newline,
                                   "        ScopedFoo r;", character.newline,
                                   "        r.v = this.v + 3;", character.newline,
                                   "        return r;", character.newline,
                                   "      }", character.newline,
                                   "    };", character.newline,
                                   "    #endif", character.newline,
                                   "    ScopedFoo sa;", character.newline,
                                   "    sa.v = 7;", character.newline,
                                   "    ScopedFoo sb;", character.newline,
                                   "    sb.copy_from(sa);", character.newline,
                                   "    ScopedFoo sc = sb.clone();", character.newline,
                                   "    b2style::std_out("","");", character.newline,
                                   "    b2style::std_out(sb.v);", character.newline,
                                   "    b2style::std_out("","");", character.newline,
                                   "    b2style::std_out(sc.v);", character.newline,
                                   "  }", character.newline,
                                   "  ScopedFoo after = 30;", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(after);", character.newline,
                                   "  b2style::std_out("";"");", character.newline,
                                   "  N::run();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "10,20,21;5,7,10,30;1,4,6")
        End If
    End Sub

    <test>
    Private Shared Sub namespace_struct_return_method_and_delegate()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "namespace N {", character.newline,
                                   "  struct Pair {", character.newline,
                                   "    ::int a;", character.newline,
                                   "    ::int b;", character.newline,
                                   "  };", character.newline,
                                   "  Pair make_pair(::int a, ::int b) {", character.newline,
                                   "    Pair p;", character.newline,
                                   "    p.a = a;", character.newline,
                                   "    p.b = b;", character.newline,
                                   "    return p;", character.newline,
                                   "  }", character.newline,
                                   "  delegate Pair make_pair_fn(::int, ::int);", character.newline,
                                   "  class Foo {", character.newline,
                                   "    ::int v;", character.newline,
                                   "    ::void construct() {}", character.newline,
                                   "    ::void destruct() {}", character.newline,
                                   "    Foo clone() {", character.newline,
                                   "      Foo r;", character.newline,
                                   "      r.v = this.v + 10;", character.newline,
                                   "      return r;", character.newline,
                                   "    }", character.newline,
                                   "  };", character.newline,
                                   "  ::void run_in_n() {", character.newline,
                                   "    Pair p = make_pair(1, 2);", character.newline,
                                   "    ::b2style::std_out(p.a);", character.newline,
                                   "    ::b2style::std_out(p.b);", character.newline,
                                   "    make_pair_fn fn;", character.newline,
                                   "    fn = make_pair;", character.newline,
                                   "    Pair p2 = fn(3, 4);", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(p2.a);", character.newline,
                                   "    ::b2style::std_out(p2.b);", character.newline,
                                   "    Foo f;", character.newline,
                                   "    f.v = 5;", character.newline,
                                   "    Foo f2 = f.clone();", character.newline,
                                   "    ::b2style::std_out("","");", character.newline,
                                   "    ::b2style::std_out(f2.v);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "namespace M {", character.newline,
                                   "  ::void run_in_m() {", character.newline,
                                   "    ::N::Pair p = ::N::make_pair(7, 8);", character.newline,
                                   "    ::b2style::std_out(p.a);", character.newline,
                                   "    ::b2style::std_out(p.b);", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "void main() {", character.newline,
                                   "  N::run_in_n();", character.newline,
                                   "  b2style::std_out("";"");", character.newline,
                                   "  N::Pair g = N::make_pair(5, 6);", character.newline,
                                   "  b2style::std_out(g.a);", character.newline,
                                   "  b2style::std_out(g.b);", character.newline,
                                   "  b2style::std_out("";"");", character.newline,
                                   "  M::run_in_m();", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "12,34,15;56;78")
        End If
    End Sub

    <test>
    Private Shared Sub global_template_instantiated_from_namespace()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "template <T> class Box {", character.newline,
                                   "  T v;", character.newline,
                                   "  T get() { return this.v; }", character.newline,
                                   "};", character.newline,
                                   "template <T> T id(T x) { return x; }", character.newline,
                                   "namespace N {", character.newline,
                                   "  class NBox : ::Box<::int> {", character.newline,
                                   "  };", character.newline,
                                   "  ::void run() {", character.newline,
                                   "    NBox b;", character.newline,
                                   "    b.v = ::id<::int>(42);", character.newline,
                                   "    ::b2style::std_out(b.get());", character.newline,
                                   "  }", character.newline,
                                   "}", character.newline,
                                   "class GBox : Box<int> {", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  N::run();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  GBox g;", character.newline,
                                   "  g.v = id<int>(7);", character.newline,
                                   "  b2style::std_out(g.get());", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "42,7")
        End If
    End Sub

    <test>
    Private Shared Sub template_instantiated_in_defining_scope_and_isolates_typedefs()
        Dim src As String = strcat("#include <b2style.h>", character.newline,
                                   "#include <b2style/stdio.h>", character.newline,
                                   "#define INNER", character.newline,
                                   "template <T> class Box {", character.newline,
                                   "  T v;", character.newline,
                                   "  T get() { return this.v; }", character.newline,
                                   "};", character.newline,
                                   "template <T> T add_one(T x) {", character.newline,
                                   "  int one = 1;", character.newline,
                                   "  return x + one;", character.newline,
                                   "}", character.newline,
                                   "void helper() {", character.newline,
                                   "  #ifdef INNER", character.newline,
                                   "  class InnerDerived : Box<int> {", character.newline,
                                   "  };", character.newline,
                                   "  #endif", character.newline,
                                   "  InnerDerived d;", character.newline,
                                   "  d.v = 11;", character.newline,
                                   "  typedef int local_int;", character.newline,
                                   "  local_int v = 40;", character.newline,
                                   "  typedef string int;", character.newline,
                                   "  int label = ""h"";", character.newline,
                                   "  b2style::std_out(label);", character.newline,
                                   "  b2style::std_out(add_one<local_int>(v));", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(d.get());", character.newline,
                                   "}", character.newline,
                                   "class OuterDerived : Box<int> {", character.newline,
                                   "};", character.newline,
                                   "void main() {", character.newline,
                                   "  helper();", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  OuterDerived o;", character.newline,
                                   "  o.v = 22;", character.newline,
                                   "  b2style::std_out(o.get());", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(add_one<int>(9));", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "h41,11,22,10")
        End If
    End Sub

    <test>
    Private Shared Sub class_inheritance_across_namespaces_normalizes_member_types()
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
                                   "  typedef ::int my_int;", character.newline,
                                   "  class Base {", character.newline,
                                   "    Inner a;", character.newline,
                                   "    my_int x;", character.newline,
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
                                   "  gd.x = 4;", character.newline,
                                   "  B::NsDerived bd;", character.newline,
                                   "  bd.a.v = 5;", character.newline,
                                   "  bd.x = 6;", character.newline,
                                   "  b2style::std_out(nd.x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(nd.y);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(gd.a.v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(gd.x);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(bd.a.v);", character.newline,
                                   "  b2style::std_out("","");", character.newline,
                                   "  b2style::std_out(bd.x);", character.newline,
                                   "}", character.newline)
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io)).compile(src, e)) AndAlso
           assertion.is_not_null(e) Then
            e.assert_execute_without_errors()
            assertion.equal(io.output(), "1,2,3,4,5,6")
        End If
    End Sub

    <test>
    Private Shared Sub class_template_method_preserves_type_params_across_namespaces_and_typedefs()
        Dim base_node As typed_node = Nothing
        assertion.is_true(b3style.nlp().parse(
            strcat("class Base {", character.newline,
                   "  ::int bias;", character.newline,
                   "  template <T> overridable T echo(T x) { return x; }", character.newline,
                   "  template <T> overridable T bump(T& x) { x = x + this.bias; return x; }", character.newline,
                   "  template <T> overridable T keep(T x) { return x; }", character.newline,
                   "};", character.newline),
            root:=base_node))
        Dim derived_node As typed_node = Nothing
        assertion.is_true(b3style.nlp().parse(
            strcat("class Derived : ::A::Base {", character.newline,
                   "  template <T> override T echo(T x) { return x + this.bias; }", character.newline,
                   "  template <T> override T bump(T& x) { x = x + (this.bias * 2); return x; }", character.newline,
                   "};", character.newline),
            root:=derived_node))
        Using s As New b3style.scope()
            Dim base_def As b3style.scope.class_def = Nothing
            Using s.current_namespace().define("::A")
                base_def = (New b3style.scope.class_def("Base")).with_funcs(base_node.child().child())
            End Using
            Using s.current_namespace().define("::B")
                Dim temps As vector(Of tuple(Of String, b3style.scope.class_def.function_def)) =
                    (New b3style.scope.class_def("Derived")).
                        with_funcs(derived_node.child().child()).
                        inherit_from(base_def).
                        temps().
                        collect_to(Of vector(Of tuple(Of String, b3style.scope.class_def.function_def)))()
                assertion.equal(temps.size(), CUInt(3))
                assertions.of(temps(0).second().content).contains("echo")
                assertions.of(temps(0).second().content).not_contains("reinterpret_cast")
                assertions.of(temps(1).second().content).contains("bump")
                assertions.of(temps(1).second().content).not_contains("reinterpret_cast")
                assertions.of(temps(2).second().content).contains("keep", "reinterpret_cast", "return")
            End Using
        End Using

        Dim io2 As New console_io.test_wrapper()
        Dim e2 As executor = Nothing
        If assertion.is_true(b3style.with_functions(New interrupts(+io2)).compile(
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
               e2)) AndAlso
           assertion.is_not_null(e2) Then
            e2.assert_execute_without_errors()
            assertion.equal(io2.output(), "42")
        End If

        ' Forwarding stops at the pre-existing duplicate template name error; confirm T is not normalized to void.
        assertions.of(error_event.capture_log(
            error_type.user,
            Sub()
                assertion.is_false(b3style.with_default_functions().compile(
                    strcat("#include <b2style.h>", character.newline,
                           "typedef void T;", character.newline,
                           "class VoidBase {", character.newline,
                           "  template <T> overridable T id(T x) { return x; }", character.newline,
                           "};", character.newline,
                           "class VoidDerived : VoidBase {", character.newline,
                           "};", character.newline,
                           "void main() {}", character.newline),
                    Nothing))
            End Sub)).contains(
            "has been defined already.",
            "template < T > T :: id ( :: VoidDerived & this , T i0 ) { reinterpret_cast ( this , :: VoidBase ) ; return :: id < T > ( this , i0 ) ; }")
    End Sub

    <test>
    Private Shared Sub cross_namespace_inheritance_normalizes_template_type_args()
        Dim io As New console_io.test_wrapper()
        Dim e As executor = Nothing
        If assertion.is_true((New b2style.compile_wrapper_b3style(New interrupts(+io))).compile(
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
        assertion.is_true(b3style.nlp().parse(
            strcat("class TplBase {", character.newline,
                   "  template <T> ::Pair<Inner, T> wrap(::Box<T>& x, T y) { ::Pair<Inner, T> r; return r; }", character.newline,
                   "};", character.newline),
            root:=tpl_node))
        Using s As New b3style.scope()
            assertion.is_true(s.type_alias().define("my_int", "::int"))
            assertion.equal(b3style.scope.normalized_type.of("::Box<my_int>"), "::Box<::int>")
            Using s.current_namespace().define("::A")
                assertion.is_true(s.type_alias().define("local_int", "::int"))
                assertion.equal(b3style.scope.normalized_type.of("::Pair<Inner, local_int>"), "::Pair<::A::Inner,::int>")
                assertion.equal(b3style.scope.current_namespace_t.of_namespace_and_name("::Pair<::A::Inner,::int>"),
                                tuple.of("", "Pair<::A::Inner,::int>"))
                assertion.equal(b3style.scope.current_namespace_t.of_namespace_and_name("Pair<::A::Inner,::int>"),
                                tuple.of("::A", "Pair<::A::Inner,::int>"))
                Dim temps As vector(Of tuple(Of String, b3style.scope.class_def.function_def)) =
                    (New b3style.scope.class_def("TplBase")).
                        with_funcs(tpl_node.child().child()).
                        temps().
                        collect_to(Of vector(Of tuple(Of String, b3style.scope.class_def.function_def)))()
                assertion.equal(temps.size(), uint32_1)
                assertions.of(temps(0).second().content).contains("::Pair<::A::Inner,T>", "::Box<T>&", "T y")
            End Using
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
