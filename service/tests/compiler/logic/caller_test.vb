
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.compiler.logic
Imports osi.service.interpreter.primitive

Namespace logic
    ' TODO: Avoid using constructors directly.
    Public NotInheritable Class caller_test
        Inherits executor_case

        Public Sub New()
            MyBase.New(New _callee("add",
                                   "type*",
                                   New paragraph(
                                       New _define("result", scope.type_t.variable_type),
                                       New _add("result", "parameter1", "parameter2"),
                                       New _return("add", "result")
                                   ),
                                   pair.emplace_of("parameter1", scope.type_t.variable_type),
                                   pair.emplace_of("parameter2", scope.type_t.variable_type),
                                   pair.emplace_of("parameter3", scope.type_t.variable_type)),
                       New _define("parameter1", scope.type_t.variable_type),
                       New _define("parameter2", scope.type_t.variable_type),
                       New _define("parameter3", scope.type_t.variable_type),
                       New _define("result", scope.type_t.variable_type),
                       New _copy_const("parameter1", New data_block(100)),
                       New _copy_const("parameter2", New data_block(200)),
                       New _copy_const("parameter3", New data_block(10000)),
                       New _caller("add", "result", "parameter1", "parameter2", "parameter3"))
        End Sub

        Protected Overrides Sub check_result(ByVal e As not_null(Of simulator))
            If assertion.equal(e.get().stack_size(), CULng(4)) Then
                assertion.equal(e.get().access_as_uint32(data_ref.abs(0)), CUInt(100))
                assertion.equal(e.get().access_as_uint32(data_ref.abs(1)), CUInt(200))
                assertion.equal(e.get().access_as_uint32(data_ref.abs(2)), CUInt(10000))
                assertion.equal(e.get().access_as_uint32(data_ref.abs(3)), CUInt(300))
            End If
        End Sub
    End Class

    <test>
    Public NotInheritable Class caller_heap_arg_test
        Private Shared Function make_case(ByVal ParamArray lines() As String) As String
            Dim v As New vector(Of String)()
            assert(v.emplace_back(lines))
            Return v.str(newline.incode())
        End Function

        <test>
        Private Shared Sub heap_element_argument_preserves_return_value()
            Dim code As String = make_case(
                "type int 4",
                "define out_root int",
                "define out_scoped int",
                "callee add_ten int ( x int ) {",
                "define c int",
                "copy_const c i10",
                "define r int",
                "add r x c",
                "return add_ten r",
                "}",
                "define len int",
                "copy_const len i3",
                "define_heap arr int len",
                "define idx int",
                "copy_const idx i0",
                "copy_const arr[idx] i11",
                "copy_const idx i1",
                "copy_const arr[idx] i22",
                "copy_const idx i2",
                "copy_const arr[idx] i33",
                "copy_const idx i1",
                "caller add_ten out_root ( arr[idx] )",
                "start_scope {",
                "define local_idx int",
                "copy_const local_idx i2",
                "define local_res int",
                "caller add_ten local_res ( arr[local_idx] )",
                "copy out_scoped local_res",
                "}")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(32))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(43))
            End If
        End Sub

        <test>
        Private Shared Sub ref_heap_element_and_index_writes_back_to_original_index()
            Dim code As String = make_case(
                "type int 4",
                "define out_ret int",
                "define out_idx int",
                "define out_a0 int",
                "define out_a1 int",
                "callee bump_both int ( elem int& idx int& ) {",
                "define c100 int",
                "copy_const c100 i100",
                "define c1 int",
                "copy_const c1 i1",
                "define ret int",
                "add ret elem c1",
                "add elem elem c100",
                "add idx idx c1",
                "return bump_both ret",
                "}",
                "define len int",
                "copy_const len i3",
                "define_heap arr int len",
                "define k int",
                "copy_const k i0",
                "copy_const arr[k] i5",
                "copy_const k i1",
                "copy_const arr[k] i10",
                "copy_const k i2",
                "copy_const arr[k] i20",
                "copy_const k i0",
                "caller bump_both out_ret ( arr[k] k )",
                "copy out_idx k",
                "copy_const k i0",
                "copy out_a0 arr[k]",
                "copy_const k i1",
                "copy out_a1 arr[k]")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(6))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(1))
                assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(105))
                assertion.equal(sim.access_as_uint32(data_ref.abs(3)), CUInt(10))
            End If
        End Sub

        <test>
        Private Shared Sub caller_ref_rejects_shadowed_or_non_delegate_variable_with_error()
            Dim shadowed As String = make_case(
                "type int 4",
                "callee f type0 ( ) {",
                "}",
                "callee_ref func type0 ( )",
                "define d func",
                "address_of d f",
                "start_scope {",
                "define d int",
                "copy_const d i42",
                "caller_ref d ( )",
                "}")
            Dim shadowed_err As String = error_event.capture_log(
                error_type.user,
                Sub()
                    assertion.is_false(New importer().import(shadowed, DirectCast(Nothing, executor)))
                End Sub)
            assertions.of(shadowed_err).contains("AnchorRef d is not defined.")

            Dim non_delegate As String = make_case(
                "type int 4",
                "define x int",
                "caller_ref x ( )")
            Dim non_delegate_err As String = error_event.capture_log(
                error_type.user,
                Sub()
                    assertion.is_false(New importer().import(non_delegate, DirectCast(Nothing, executor)))
                End Sub)
            assertions.of(non_delegate_err).contains("AnchorRef x is not defined.")
        End Sub

        <test>
        Private Shared Sub redefine_clears_and_updates_anchor_ref()
            Dim cleared As String = make_case(
                "type int 4",
                "callee f type0 ( ) {",
                "}",
                "callee_ref func type0 ( )",
                "define d func",
                "address_of d f",
                "redefine d int",
                "caller_ref d ( )")
            Dim cleared_err As String = error_event.capture_log(
                error_type.user,
                Sub()
                    assertion.is_false(New importer().import(cleared, DirectCast(Nothing, executor)))
                End Sub)
            assertions.of(cleared_err).contains("AnchorRef d is not defined.")

            Dim cleared_from_inner As String = make_case(
                "type int 4",
                "callee f type0 ( ) {",
                "}",
                "callee_ref func type0 ( )",
                "define d func",
                "address_of d f",
                "start_scope {",
                "redefine d int",
                "}",
                "caller_ref d ( )")
            Dim inner_err As String = error_event.capture_log(
                error_type.user,
                Sub()
                    assertion.is_false(New importer().import(cleared_from_inner, DirectCast(Nothing, executor)))
                End Sub)
            assertions.of(inner_err).contains("AnchorRef d is not defined.")

            Dim to_delegate As String = make_case(
                "type int 4",
                "define out_a int",
                "define out_b int",
                "define out_outer int",
                "callee add_ten int ( x int ) {",
                "define c int",
                "copy_const c i10",
                "define r int",
                "add r x c",
                "return add_ten r",
                "}",
                "callee sum_two int ( a int b int ) {",
                "define r int",
                "add r a b",
                "return sum_two r",
                "}",
                "callee_ref fn1 int ( int )",
                "callee_ref fn2 int ( int int )",
                "define x int",
                "start_scope {",
                "redefine x fn1",
                "address_of x add_ten",
                "}",
                "define p1 int",
                "copy_const p1 i15",
                "caller_ref x out_a ( p1 )",
                "redefine x fn2",
                "address_of x sum_two",
                "define p2 int",
                "copy_const p2 i18",
                "caller_ref x out_b ( p1 p2 )",
                "define outer_d fn1",
                "address_of outer_d add_ten",
                "start_scope {",
                "define outer_d int",
                "redefine outer_d fn2",
                "address_of outer_d sum_two",
                "}",
                "caller_ref outer_d out_outer ( p1 )")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(to_delegate, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(25))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(33))
                assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(25))
            End If
        End Sub

        <test>
        Private Shared Sub define_heap_shadowing_size_variable()
            Dim code As String = make_case(
                "type int 4",
                "define out_global int",
                "define out_local int",
                "define out_heap int",
                "define g int",
                "copy_const g i3",
                "start_scope {",
                "define_heap g int g",
                "define idx int",
                "copy_const idx i2",
                "copy_const g[idx] i41",
                "copy out_global g[idx]",
                "}",
                "start_scope {",
                "define n int",
                "copy_const n i3",
                "start_scope {",
                "define_heap n int n",
                "define idx int",
                "copy_const idx i2",
                "copy_const n[idx] i42",
                "copy out_local n[idx]",
                "}",
                "}",
                "define one int",
                "copy_const one i1",
                "define_heap a int one",
                "define z int",
                "copy_const z i0",
                "copy_const a[z] i3",
                "start_scope {",
                "define_heap a int a[z]",
                "define idx int",
                "copy_const idx i2",
                "copy_const a[idx] i43",
                "copy out_heap a[idx]",
                "}")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(41))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(42))
                assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(43))
            End If
        End Sub

        <test>
        Private Shared Sub aliased_ref_params_and_caller_ref_self_param()
            Dim code As String = make_case(
                "type int 4",
                "define out_ref_val int",
                "define out_ref_ref int",
                "define out_heap_same int",
                "define out_heap_diff int",
                "define out_fn1 int",
                "define out_fn2 int",
                "callee add_into type0 ( a int& b int ) {",
                "add a a b",
                "}",
                "callee sum_refs int ( a int& b int& ) {",
                "define r int",
                "add r a b",
                "return sum_refs r",
                "}",
                "callee_ref self_fn int ( self_fn& )",
                "callee second_fn int ( p self_fn& ) {",
                "define r int",
                "copy_const r i202",
                "return second_fn r",
                "}",
                "callee first_fn int ( p self_fn& ) {",
                "address_of p second_fn",
                "define r int",
                "copy_const r i101",
                "return first_fn r",
                "}",
                "define x int",
                "copy_const x i17",
                "caller add_into ( x x )",
                "copy out_ref_val x",
                "define y int",
                "copy_const y i11",
                "caller sum_refs out_ref_ref ( y y )",
                "define len int",
                "copy_const len i3",
                "define_heap arr int len",
                "define i int",
                "define j int",
                "copy_const i i0",
                "copy_const arr[i] i3",
                "copy_const i i1",
                "copy_const arr[i] i19",
                "copy_const i i2",
                "copy_const arr[i] i7",
                "copy_const i i1",
                "copy_const j i1",
                "caller sum_refs out_heap_same ( arr[i] arr[j] )",
                "copy_const i i0",
                "copy_const j i2",
                "caller sum_refs out_heap_diff ( arr[i] arr[j] )",
                "define fn self_fn",
                "address_of fn first_fn",
                "caller_ref fn out_fn1 ( fn )",
                "caller_ref fn out_fn2 ( fn )")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(34))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(22))
                assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(38))
                assertion.equal(sim.access_as_uint32(data_ref.abs(3)), CUInt(10))
                assertion.equal(sim.access_as_uint32(data_ref.abs(4)), CUInt(101))
                assertion.equal(sim.access_as_uint32(data_ref.abs(5)), CUInt(202))
            End If
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
