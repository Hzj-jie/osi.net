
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
    Public NotInheritable Class while_then_test
        Inherits executor_case

        Public Sub New()
            MyBase.New(
                New _define("state", scope.type_t.variable_type),
                New _define("result", scope.type_t.variable_type),
                New _define("i", scope.type_t.variable_type),
                New _define("1", scope.type_t.variable_type),
                New _define("50", scope.type_t.variable_type),
                New _copy_const("state", New data_block(True)),
                New _copy_const("1", New data_block(1)),
                New _copy_const("50", New data_block(50)),
                New _while_then("state", New paragraph(
                    New _add("i", "i", "1"),
                    New _add("result", "result", "i"),
                    New _less_or_equal("state", "i", "50")
                ))
            )
        End Sub

        Protected Overrides Sub check_result(ByVal e As not_null(Of simulator))
            assertion.equal(e.get().access_as_bool(data_ref.abs(0)), False)
            assertion.equal(e.get().access_as_uint32(data_ref.abs(1)), CUInt(1326))
            assertion.equal(e.get().access_as_uint32(data_ref.abs(2)), CUInt(51))
            assertion.equal(e.get().access_as_uint32(data_ref.abs(3)), CUInt(1))
            assertion.equal(e.get().access_as_uint32(data_ref.abs(4)), CUInt(50))
        End Sub
    End Class

    <test>
    Public NotInheritable Class while_then_heap_condition_test
        Private Shared Function make_case(ByVal ParamArray lines() As String) As String
            Dim v As New vector(Of String)()
            assert(v.emplace_back(lines))
            Return v.str(newline.incode())
        End Function

        <test>
        Private Shared Sub reevaluates_heap_condition_inside_non_root_scope()
            Dim code As String = make_case(
                "type int 4",
                "type bool 1",
                "define out_count int",
                "define out_sum int",
                "define zero_count int",
                "define len int",
                "copy_const len i4",
                "define_heap arr bool len",
                "define i int",
                "copy_const i i0",
                "copy_const arr[i] a01",
                "copy_const i i1",
                "copy_const arr[i] a01",
                "copy_const i i2",
                "copy_const arr[i] a01",
                "copy_const i i3",
                "copy_const arr[i] a00",
                "start_scope {",
                "define idx int",
                "copy_const idx i0",
                "define step int",
                "copy_const step i1",
                "define acc int",
                "copy_const acc i0",
                "while_then arr[idx] {",
                "add idx idx step",
                "add acc acc idx",
                "}",
                "copy out_count idx",
                "copy out_sum acc",
                "while_then arr[idx] {",
                "add idx idx step",
                "}",
                "copy zero_count idx",
                "}")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(3))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(6))
                assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(3))
            End If
        End Sub

        <test>
        Private Shared Sub malformed_heap_condition_returns_false()
            Dim code As String = make_case(
                "type int 4",
                "define len int",
                "copy_const len i2",
                "define_heap arr int len",
                "while_then arr[ { }")
            Dim e As executor = Nothing
            assertion.is_false(New importer().import(code, e))
            assertion.is_null(e)
        End Sub

        <test>
        Private Shared Sub do_while_and_do_until_heap_condition_preserve_rel_offsets()
            Dim dw_code As String = make_case(
                "type int 4",
                "type bool 1",
                "define out_count int",
                "define out_sum int",
                "define out_step int",
                "define len int",
                "copy_const len i4",
                "define_heap arr bool len",
                "define i int",
                "copy_const i i0",
                "copy_const arr[i] a01",
                "copy_const i i1",
                "copy_const arr[i] a01",
                "copy_const i i2",
                "copy_const arr[i] a01",
                "copy_const i i3",
                "copy_const arr[i] a00",
                "start_scope {",
                "define idx int",
                "copy_const idx i0",
                "define step int",
                "copy_const step i1",
                "define acc int",
                "copy_const acc i0",
                "do_while arr[idx] {",
                "add idx idx step",
                "add acc acc idx",
                "}",
                "copy out_count idx",
                "copy out_sum acc",
                "copy out_step step",
                "}")
            Dim e1 As executor = Nothing
            If assertion.is_true(New importer().import(dw_code, e1)) AndAlso
               assertion.is_not_null(e1) Then
                e1.execute()
                assertion.is_false(e1.halt(), lazier.of(AddressOf e1.halt_error))
                Dim sim1 As simulator = direct_cast(Of simulator)(e1)
                assertion.equal(sim1.access_as_uint32(data_ref.abs(0)), CUInt(3))
                assertion.equal(sim1.access_as_uint32(data_ref.abs(1)), CUInt(6))
                assertion.equal(sim1.access_as_uint32(data_ref.abs(2)), CUInt(1))
            End If

            Dim du_code As String = make_case(
                "type int 4",
                "type bool 1",
                "define out_count int",
                "define out_sum int",
                "define out_step int",
                "define len int",
                "copy_const len i4",
                "define_heap arr bool len",
                "define i int",
                "copy_const i i0",
                "copy_const arr[i] a00",
                "copy_const i i1",
                "copy_const arr[i] a00",
                "copy_const i i2",
                "copy_const arr[i] a00",
                "copy_const i i3",
                "copy_const arr[i] a01",
                "start_scope {",
                "define idx int",
                "copy_const idx i0",
                "define step int",
                "copy_const step i1",
                "define acc int",
                "copy_const acc i0",
                "do_until arr[idx] {",
                "add idx idx step",
                "add acc acc idx",
                "}",
                "copy out_count idx",
                "copy out_sum acc",
                "copy out_step step",
                "}")
            Dim e2 As executor = Nothing
            If assertion.is_true(New importer().import(du_code, e2)) AndAlso
               assertion.is_not_null(e2) Then
                e2.execute()
                assertion.is_false(e2.halt(), lazier.of(AddressOf e2.halt_error))
                Dim sim2 As simulator = direct_cast(Of simulator)(e2)
                assertion.equal(sim2.access_as_uint32(data_ref.abs(0)), CUInt(3))
                assertion.equal(sim2.access_as_uint32(data_ref.abs(1)), CUInt(6))
                assertion.equal(sim2.access_as_uint32(data_ref.abs(2)), CUInt(1))
            End If

            For Each bad As String In {
                make_case("type int 4", "define len int", "define_heap arr int len", "do_while arr[ { }"),
                make_case("type int 4", "define len int", "define_heap arr int len", "do_until arr[ { }")
            }
                Dim e As executor = Nothing
                assertion.is_false(New importer().import(bad, e), bad)
                assertion.is_null(e, bad)
            Next
        End Sub

        <test>
        Private Shared Sub if_and_while_then_handle_undefine_condition_and_heap_cleanup()
            Dim code As String = make_case(
                "type int 4",
                "type bool 1",
                "define out_if_true int",
                "define out_if_false int",
                "define out_while int",
                "define out_heap_if int",
                "start_scope {",
                "define c1 bool",
                "copy_const c1 a01",
                "if c1 {",
                "copy_const out_if_true i11",
                "undefine c1",
                "} else {",
                "copy_const out_if_true i99",
                "}",
                "define c2 bool",
                "copy_const c2 a00",
                "if c2 {",
                "copy_const out_if_false i99",
                "undefine c2",
                "} else {",
                "copy_const out_if_false i22",
                "}",
                "define w bool",
                "copy_const w a01",
                "while_then w {",
                "copy_const out_while i33",
                "copy_const w a00",
                "undefine w",
                "}",
                "}",
                "define len int",
                "copy_const len i2",
                "define_heap arr bool len",
                "define idx int",
                "copy_const idx i1",
                "start_scope {",
                "copy_const arr[idx] a01",
                "}",
                "if arr[idx] {",
                "copy_const out_heap_if i44",
                "}",
                "if arr[idx] {",
                "copy_const out_heap_if i44",
                "}",
                "stop")
            Dim e As executor = Nothing
            If assertion.is_true(New importer().import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.execute()
                assertion.is_false(e.halt(), lazier.of(AddressOf e.halt_error))
                Dim sim As simulator = direct_cast(Of simulator)(e)
                assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(11))
                assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(22))
                assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(33))
                assertion.equal(sim.access_as_uint32(data_ref.abs(3)), CUInt(44))
                ' 4 out vars + len + arr + idx = 7 (temp heap pointer from if arr[idx] must already be popped).
                assertion.equal(sim.stack_size(), CULng(7))
            End If
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
