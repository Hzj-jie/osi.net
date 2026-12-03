
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.interpreter.primitive
Imports osi.service.math
Imports osi.service.resource

Namespace primitive
    Public NotInheritable Class simulator_test
        Inherits [case]

        Private Shared ReadOnly cases() As pair(Of Byte(), String) = {
            make_case(bool_bytes(True), sim1.as_text()),
            make_case(int32_bytes(100), sim2.as_text())}

        Private Shared Function make_case(ByVal b() As Byte, ByVal str As String) As pair(Of Byte(), String)
            Return pair.emplace_of(b, str)
        End Function

        Private Shared Function execute(ByVal s As String, Optional ByRef sim As simulator = Nothing) As Boolean
            If sim Is Nothing Then
                sim = New simulator()
            End If
            assertion.is_true(sim.import(s))
            sim.execute()
            assertion.is_false(sim.halt(), lazier.of(AddressOf sim.halt_error))
            Return True
        End Function

        Private Shared Function case1() As Boolean
            For i As UInt32 = 0 To array_size(cases) - uint32_1
                Dim sim As simulator = Nothing
                If Not execute(cases(CInt(i)).second, sim) Then
                    Return False
                End If
                Dim p As ref(Of Byte()) = sim.access(data_ref.abs(0))
                assertion.array_equal(+p, cases(CInt(i)).first)
            Next
            Return True
        End Function

        Private Shared Function case2() As Boolean
            Dim sim As simulator = Nothing
            If Not execute(sim5.as_text(), sim) Then
                Return False
            End If
            assertion.equal(sim.access_as_bool(data_ref.abs(0)), False)
            assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(1326))
            assertion.equal(sim.access_as_uint32(data_ref.abs(2)), CUInt(51))
            assertion.equal(sim.access_as_uint32(data_ref.abs(3)), CUInt(1))
            assertion.equal(sim.access_as_uint32(data_ref.abs(4)), CUInt(50))
            Return True
        End Function

        Private Shared Function access_heap_case() As Boolean
            Dim sim As simulator = Nothing
            If Not execute(access_heap.as_text(), sim) Then
                Return False
            End If

            assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(1))
            assertion.equal(sim.access_as_uint32(data_ref.abs(1)), CUInt(104))
            assertion.equal(sim.access_ref_as_uint32(sim.access_heap(sim.access_as_uint64(data_ref.abs(2)) - CULng(4))),
                            CUInt(100))
            assertion.equal(sim.access_ref_as_uint32(sim.access_heap(sim.access_as_uint64(data_ref.abs(2)) - CULng(3))),
                            CUInt(101))
            assertion.equal(sim.access_ref_as_uint32(sim.access_heap(sim.access_as_uint64(data_ref.abs(2)) - CULng(2))),
                            CUInt(102))
            assertion.equal(sim.access_ref_as_uint32(sim.access_heap(sim.access_as_uint64(data_ref.abs(2)) - CULng(1))),
                            CUInt(103))
            assertion.equal(sim.access_ref_as_uint32(sim.access_heap(sim.access_as_uint64(data_ref.abs(2)))),
                            CUInt(104))
            Return True
        End Function

        Private Shared Function dealloc_case() As Boolean
            Dim sim As simulator = Nothing
            If Not execute(dealloc.as_text(), sim) Then
                Return False
            End If

            assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(100))
            assertion.equal(assertion.catch_thrown(Of executor_stop_error) _
                                                        (Sub()
                                                             sim.access(data_ref.habs(1))
                                                         End Sub).error_type,
                            executor.error_type.heap_access_out_of_boundary)
            Return True
        End Function

        Private Shared Function instruction_ref_overflow_case() As Boolean
            Dim sim As New simulator()
            assertion.is_true(sim.import("jump rel5"))
            sim.execute()
            assertion.is_true(sim.halt())
            assertion.equal(sim.halt_error(), executor.error_type.instruction_ref_overflow)

            Dim sim2 As New simulator()
            assertion.is_true(sim2.import("push"))
            assertion.equal(assertion.catch_thrown(Of executor_stop_error)(
                                Sub()
                                    sim2.advance_instruction_ref(min_int64)
                                End Sub).error_type,
                            executor.error_type.instruction_ref_overflow)
            assertion.equal(assertion.catch_thrown(Of executor_stop_error)(
                                Sub()
                                    sim2.advance_instruction_ref(max_int64)
                                End Sub).error_type,
                            executor.error_type.instruction_ref_overflow)
            Return True
        End Function

        Private Shared Function self_mov_case() As Boolean
            Dim sim1 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "cpc abs0 i42", Environment.NewLine,
                                             "mov abs0 abs0"),
                                      sim1))
            assertion.equal(sim1.access_as_uint32(data_ref.abs(0)), CUInt(42))

            Dim sim2 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "cpc abs0 i99", Environment.NewLine,
                                             "mov abs0 rel0"),
                                      sim2))
            assertion.equal(sim2.access_as_uint32(data_ref.abs(0)), CUInt(99))

            Dim sim3 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 i7", Environment.NewLine,
                                             "mov abs1 abs0"),
                                      sim3))
            assertion.equal(sim3.access_as_uint32(data_ref.abs(1)), CUInt(7))
            assertion.is_true(isemptyarray(+sim3.access(data_ref.abs(0))))
            Return True
        End Function

        Private Shared Function heap_pointer_overflow_case() As Boolean
            For Each ref_str As String In {"habs1", "hrel0"}
                Dim sim As New simulator()
                assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                    "push", Environment.NewLine,
                                                    "cpc abs1 i1", Environment.NewLine,
                                                    "alloc abs0 abs1", Environment.NewLine,
                                                    "cpc habs0 i42", Environment.NewLine,
                                                    "cpc abs1 a000000000000000001", Environment.NewLine,
                                                    "cp abs0 ", ref_str)))
                sim.execute()
                assertion.is_true(sim.halt())
                assertion.equal(sim.halt_error(), executor.error_type.heap_access_out_of_boundary)
            Next
            Return True
        End Function

        Private Shared Function jmpr_overflow_case() As Boolean
            Dim sim As New simulator()
            assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                "cpc abs0 a000000000000000001", Environment.NewLine,
                                                "jmpr abs0")))
            sim.execute()
            assertion.is_true(sim.halt())
            assertion.equal(sim.halt_error(), executor.error_type.instruction_ref_overflow)
            Return True
        End Function

        Private Shared Function int_overflow_case() As Boolean
            Dim sim As New simulator()
            assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                "push", Environment.NewLine,
                                                "push", Environment.NewLine,
                                                "cpc abs0 a0000000001", Environment.NewLine,
                                                "int abs0 abs1 abs2")))
            sim.execute()
            assertion.is_true(sim.halt())
            assertion.equal(sim.halt_error(), executor.error_type.undefined_interrupt)
            Return True
        End Function

        Private Shared Function cut_overflow_case() As Boolean
            Dim sim_cut As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 sKEEP", Environment.NewLine,
                                             "cpc abs1 sabcd", Environment.NewLine,
                                             "cpc abs2 a0000000001", Environment.NewLine,
                                             "cut abs0 abs1 abs2"),
                                      sim_cut))
            assertion.is_true(isemptyarray(+sim_cut.access(data_ref.abs(0))))
            assertion.is_true(sim_cut.carry_over())

            Dim sim_scut As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 sKEEP", Environment.NewLine,
                                             "cpc abs2 sfirst", Environment.NewLine,
                                             "sapp abs1 abs2", Environment.NewLine,
                                             "cpc abs2 ssecond", Environment.NewLine,
                                             "sapp abs1 abs2", Environment.NewLine,
                                             "cpc abs2 a0000000001", Environment.NewLine,
                                             "scut abs0 abs1 abs2"),
                                      sim_scut))
            assertion.is_true(isemptyarray(+sim_scut.access(data_ref.abs(0))))
            assertion.is_true(sim_scut.carry_over())

            Dim sim_cutl_start As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 sKEEP", Environment.NewLine,
                                             "cpc abs1 sabcd", Environment.NewLine,
                                             "cpc abs2 a0000000001", Environment.NewLine,
                                             "cpc abs3 i2", Environment.NewLine,
                                             "cutl abs0 abs1 abs2 abs3"),
                                      sim_cutl_start))
            assertion.is_true(isemptyarray(+sim_cutl_start.access(data_ref.abs(0))))
            assertion.is_true(sim_cutl_start.carry_over())

            Dim sim_cutl_len As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 sKEEP", Environment.NewLine,
                                             "cpc abs1 sabcd", Environment.NewLine,
                                             "cpc abs2 i1", Environment.NewLine,
                                             "cpc abs3 a0000000001", Environment.NewLine,
                                             "cutl abs0 abs1 abs2 abs3"),
                                      sim_cutl_len))
            assertion.array_equal(+sim_cutl_len.access(data_ref.abs(0)), str_bytes("bcd"))
            assertion.is_true(sim_cutl_len.carry_over())

            Dim sim_cutl_both As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 sKEEP", Environment.NewLine,
                                             "cpc abs1 sabcd", Environment.NewLine,
                                             "cpc abs2 a0000000001", Environment.NewLine,
                                             "cpc abs3 a0000000001", Environment.NewLine,
                                             "cutl abs0 abs1 abs2 abs3"),
                                      sim_cutl_both))
            assertion.is_true(isemptyarray(+sim_cutl_both.access(data_ref.abs(0))))
            assertion.is_true(sim_cutl_both.carry_over())
            Return True
        End Function

        Private Shared Function div_and_ext_by_zero_case() As Boolean
            Dim sim_div As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i99", Environment.NewLine,
                                             "cpc abs2 i5", Environment.NewLine,
                                             "cpc abs3 i0", Environment.NewLine,
                                             "div abs0 abs1 abs2 abs3", Environment.NewLine,
                                             "cpdbz abs4"),
                                      sim_div))
            assertion.is_true(sim_div.divided_by_zero())
            assertion.is_true(sim_div.access_as_bool(data_ref.abs(4)))
            assertion.is_true(isemptyarray(+sim_div.access(data_ref.abs(1))))
            assertion.equal(sim_div.access_as_uint32(data_ref.abs(0)), CUInt(5))

            Dim sim_ext5 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i99", Environment.NewLine,
                                             "cpc abs2 i5", Environment.NewLine,
                                             "cpc abs3 i0", Environment.NewLine,
                                             "ext abs0 abs1 abs2 abs3", Environment.NewLine,
                                             "cpdbz abs4"),
                                      sim_ext5))
            assertion.is_true(sim_ext5.divided_by_zero())
            assertion.is_true(sim_ext5.access_as_bool(data_ref.abs(4)))
            assertion.is_true(isemptyarray(+sim_ext5.access(data_ref.abs(1))))
            assertion.equal(sim_ext5.access_as_uint32(data_ref.abs(0)), CUInt(5))

            Dim sim_ext1 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i99", Environment.NewLine,
                                             "cpc abs2 i1", Environment.NewLine,
                                             "cpc abs3 i0", Environment.NewLine,
                                             "ext abs0 abs1 abs2 abs3", Environment.NewLine,
                                             "cpdbz abs4"),
                                      sim_ext1))
            assertion.is_false(sim_ext1.divided_by_zero())
            assertion.is_false(sim_ext1.access_as_bool(data_ref.abs(4)))
            assertion.equal(sim_ext1.access_as_uint32(data_ref.abs(0)), CUInt(1))
            assertion.equal(sim_ext1.access_as_uint32(data_ref.abs(1)), uint32_0)
            Return True
        End Function

        Private Shared Function fsub_carry_over_case() As Boolean
            Dim q1 As big_udec = big_udec.fraction(New big_uint(1), New big_uint(4))
            Dim q3 As big_udec = big_udec.fraction(New big_uint(3), New big_uint(4))
            Dim five_halves As big_udec = big_udec.fraction(New big_uint(5), New big_uint(2))

            Dim sim As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 a", q1.as_bytes().hex_str(), Environment.NewLine,
                                             "cpc abs2 a", q3.as_bytes().hex_str(), Environment.NewLine,
                                             "fsub abs0 abs1 abs2", Environment.NewLine,
                                             "cpco abs3", Environment.NewLine,
                                             "cpc abs4 a", five_halves.as_bytes().hex_str(), Environment.NewLine,
                                             "fsub abs5 abs4 abs2"),
                                      sim))
            assertion.is_true(sim.access_as_bool(data_ref.abs(3)))
            assertion.equal(New big_udec(+sim.access(data_ref.abs(0))),
                            big_udec.fraction(New big_uint(1), New big_uint(2)))
            assertion.is_false(sim.carry_over())
            assertion.equal(New big_udec(+sim.access(data_ref.abs(5))),
                            big_udec.fraction(New big_uint(7), New big_uint(4)))
            Return True
        End Function

        Private Shared Function shift_carry_over_case() As Boolean
            Dim huge_lfs As New big_uint(1UL << 37)
            Dim pow64 As New big_uint(max_uint64)
            pow64.add(uint32_1)

            Dim sim_lfs As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "cpc abs2 a", huge_lfs.as_bytes().hex_str(), Environment.NewLine,
                                             "lfs abs0 abs1 abs2", Environment.NewLine,
                                             "cpco abs3", Environment.NewLine,
                                             "cpc abs4 i3", Environment.NewLine,
                                             "lfs abs5 abs1 abs4"),
                                      sim_lfs))
            assertion.is_true(sim_lfs.access_as_bool(data_ref.abs(3)))
            assertion.equal(sim_lfs.access_as_uint32(data_ref.abs(0)), uint32_1)
            assertion.is_false(sim_lfs.carry_over())
            assertion.equal(sim_lfs.access_as_uint32(data_ref.abs(5)), CUInt(8))

            Dim sim_rfs As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i16", Environment.NewLine,
                                             "cpc abs2 a", pow64.as_bytes().hex_str(), Environment.NewLine,
                                             "rfs abs0 abs1 abs2", Environment.NewLine,
                                             "cpco abs3", Environment.NewLine,
                                             "cpc abs4 i2", Environment.NewLine,
                                             "rfs abs5 abs1 abs4"),
                                      sim_rfs))
            assertion.is_true(sim_rfs.access_as_bool(data_ref.abs(3)))
            assertion.equal(sim_rfs.access_as_uint32(data_ref.abs(0)), CUInt(16))
            assertion.is_false(sim_rfs.carry_over())
            assertion.equal(sim_rfs.access_as_uint32(data_ref.abs(5)), CUInt(4))
            Return True
        End Function

        Private Shared Function reimport_and_partial_import_failure_case() As Boolean
            Dim sim As New simulator()
            assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                "cpc abs0 i42")))
            Dim valid_bytes() As Byte = Nothing
            assertion.is_true(sim.export(valid_bytes))
            Dim bad_bytes() As Byte = array_concat(valid_bytes, New Byte() {&HFF, &HFF, &HFF, &HFF})
            Dim pos As UInt32 = uint32_0
            assertion.is_false(sim.import(bad_bytes, pos))
            assertion.equal(pos, uint32_0)

            Dim bad_lines As vector(Of String) = vector.of("push", "not_a_real_opcode")
            pos = uint32_0
            assertion.is_false(sim.import(bad_lines, pos))
            assertion.equal(pos, uint32_0)

            sim.execute()
            assertion.is_false(sim.halt(), lazier.of(AddressOf sim.halt_error))
            assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(42))

            ' Run a longer program that allocates heap memory, sets arithmetic flags, and halts.
            assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                "push", Environment.NewLine,
                                                "push", Environment.NewLine,
                                                "push", Environment.NewLine,
                                                "cpc abs0 i1", Environment.NewLine,
                                                "cpc abs1 i5", Environment.NewLine,
                                                "cpc abs2 i0", Environment.NewLine,
                                                "alloc abs3 abs0", Environment.NewLine,
                                                "sub abs3 abs0 abs1", Environment.NewLine,
                                                "div abs3 abs0 abs1 abs2", Environment.NewLine,
                                                "jump rel99")))
            sim.execute()
            assertion.is_true(sim.halt())
            assertion.equal(sim.halt_error(), executor.error_type.instruction_ref_overflow)
            assertion.is_true(sim.carry_over())
            assertion.is_true(sim.divided_by_zero())
            assertion.more(sim.stack_size(), uint64_0)
            assertion.more(sim.instruction_ref(), uint64_0)

            ' Re-importing a shorter program must reset all execution state cleanly.
            assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                "cpc abs0 i7")))
            assertion.is_false(sim.halt())
            assertion.is_false(sim.carry_over())
            assertion.is_false(sim.divided_by_zero())
            assertion.is_false(sim.imaginary_number())
            assertion.equal(sim.stack_size(), uint64_0)
            assertion.equal(sim.instruction_ref(), uint64_0)

            sim.execute()
            assertion.is_false(sim.halt(), lazier.of(AddressOf sim.halt_error))
            assertion.equal(sim.stack_size(), uint64_1)
            assertion.equal(sim.access_as_uint32(data_ref.abs(0)), CUInt(7))
            assertion.equal(assertion.catch_thrown(Of executor_stop_error)(
                                Sub()
                                    sim.access(data_ref.habs(0))
                                End Sub).error_type,
                            executor.error_type.heap_access_out_of_boundary)
            Return True
        End Function

        Private Shared Function heap_access_preserves_carry_over_case() As Boolean
            Dim sim_habs As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "cpc abs2 i5", Environment.NewLine,
                                             "alloc abs0 abs1", Environment.NewLine,
                                             "sub abs3 abs1 abs2", Environment.NewLine,
                                             "cpco habs0"),
                                      sim_habs))
            assertion.is_true(sim_habs.carry_over())
            assertion.is_true(sim_habs.access_as_bool(data_ref.habs(0)))

            Dim sim_hrel As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs0 i1", Environment.NewLine,
                                             "cpc abs1 i5", Environment.NewLine,
                                             "alloc abs3 abs0", Environment.NewLine,
                                             "sub abs2 abs0 abs1", Environment.NewLine,
                                             "cpco hrel0"),
                                      sim_hrel))
            assertion.is_true(sim_hrel.carry_over())
            assertion.is_true(sim_hrel.access_as_bool(data_ref.hrel(0)))

            Dim sim_cp As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "cpc abs2 i5", Environment.NewLine,
                                             "alloc abs0 abs1", Environment.NewLine,
                                             "sub abs3 abs1 abs2", Environment.NewLine,
                                             "cp habs0 abs1", Environment.NewLine,
                                             "cpco abs4"),
                                      sim_cp))
            assertion.is_true(sim_cp.carry_over())
            assertion.is_true(sim_cp.access_as_bool(data_ref.abs(4)))
            assertion.equal(sim_cp.access_as_uint32(data_ref.habs(0)), uint32_1)
            Return True
        End Function

        Private Shared Function malformed_big_udec_halts_with_invalid_buffer_size_case() As Boolean
            Const valid As String = "a010000000101"
            Dim ok_sim As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 ", valid, Environment.NewLine,
                                             "cpc abs2 ", valid, Environment.NewLine,
                                             "fadd abs0 abs1 abs2"),
                                      ok_sim))

            Dim ops() As String = {"fadd", "fsub", "fmul", "fdiv", "fext", "fpow", "fequal", "fless"}
            Dim malformed() As String = {"a01", "a010000000100"}
            For Each op As String In ops
                For Each bad As String In malformed
                    For Each pair_args As String() In {New String() {bad, valid}, New String() {valid, bad}}
                        Dim sim As New simulator()
                        assertion.is_true(sim.import(strcat("push", Environment.NewLine,
                                                            "push", Environment.NewLine,
                                                            "push", Environment.NewLine,
                                                            "cpc abs1 ", pair_args(0), Environment.NewLine,
                                                            "cpc abs2 ", pair_args(1), Environment.NewLine,
                                                            op, " abs0 abs1 abs2")),
                                          op)
                        sim.execute()
                        assertion.is_true(sim.halt(), op, " ", pair_args(0), " ", pair_args(1))
                        assertion.equal(sim.halt_error(),
                                        executor.error_type.invalid_buffer_size,
                                        op,
                                        " ",
                                        pair_args(0),
                                        " ",
                                        pair_args(1))
                    Next
                Next
            Next
            Return True
        End Function

        Private Shared Function div_and_ext_resolve_both_destinations_before_writing_case() As Boolean
            Dim sim_div As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "alloc abs0 abs1", Environment.NewLine,
                                             "cp abs4 abs0", Environment.NewLine,
                                             "cpc abs2 i17", Environment.NewLine,
                                             "cpc abs3 i5", Environment.NewLine,
                                             "div abs0 habs0 abs2 abs3"),
                                      sim_div))
            assertion.is_false(sim_div.divided_by_zero())
            assertion.equal(sim_div.access_as_uint32(data_ref.abs(0)), CUInt(3))
            assertion.equal(sim_div.access_as_uint32(data_ref.habs(4)), CUInt(2))

            Dim sim_div0 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "alloc abs0 abs1", Environment.NewLine,
                                             "cpc habs0 i99", Environment.NewLine,
                                             "cp abs4 abs0", Environment.NewLine,
                                             "cpc abs2 i17", Environment.NewLine,
                                             "cpc abs3 i0", Environment.NewLine,
                                             "div abs0 habs0 abs2 abs3"),
                                      sim_div0))
            assertion.is_true(sim_div0.divided_by_zero())
            assertion.equal(sim_div0.access_as_uint32(data_ref.abs(0)), CUInt(17))
            assertion.is_true(isemptyarray(+sim_div0.access(data_ref.habs(4))))

            Dim sim_ext As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "alloc abs0 abs1", Environment.NewLine,
                                             "cp abs4 abs0", Environment.NewLine,
                                             "cpc abs2 i20", Environment.NewLine,
                                             "cpc abs3 i2", Environment.NewLine,
                                             "ext abs0 habs0 abs2 abs3"),
                                      sim_ext))
            assertion.is_false(sim_ext.divided_by_zero())
            assertion.equal(sim_ext.access_as_uint32(data_ref.abs(0)), CUInt(4))
            assertion.equal(sim_ext.access_as_uint32(data_ref.habs(4)), CUInt(4))

            Dim sim_ext0 As New simulator()
            assertion.is_true(execute(strcat("push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "push", Environment.NewLine,
                                             "cpc abs1 i1", Environment.NewLine,
                                             "alloc abs0 abs1", Environment.NewLine,
                                             "cpc habs0 i99", Environment.NewLine,
                                             "cp abs4 abs0", Environment.NewLine,
                                             "cpc abs2 i20", Environment.NewLine,
                                             "cpc abs3 i0", Environment.NewLine,
                                             "ext abs0 habs0 abs2 abs3"),
                                      sim_ext0))
            assertion.is_true(sim_ext0.divided_by_zero())
            assertion.equal(sim_ext0.access_as_uint32(data_ref.abs(0)), CUInt(20))
            assertion.is_true(isemptyarray(+sim_ext0.access(data_ref.habs(4))))

            For Each op As String In {"div", "ext"}
                Dim sim_oob As New simulator()
                assertion.is_true(sim_oob.import(strcat("push", Environment.NewLine,
                                                        "push", Environment.NewLine,
                                                        "push", Environment.NewLine,
                                                        "push", Environment.NewLine,
                                                        "cpc abs0 i777", Environment.NewLine,
                                                        "cpc abs2 i20", Environment.NewLine,
                                                        "cpc abs3 i3", Environment.NewLine,
                                                        op, " abs0 abs99 abs2 abs3")),
                                  op)
                sim_oob.execute()
                assertion.is_true(sim_oob.halt(), op)
                assertion.equal(sim_oob.access_as_uint32(data_ref.abs(0)), CUInt(777), op)
            Next
            Return True
        End Function

        Public Overrides Function run() As Boolean
            Return case1() AndAlso
                   case2() AndAlso
                   access_heap_case() AndAlso
                   dealloc_case() AndAlso
                   instruction_ref_overflow_case() AndAlso
                   self_mov_case() AndAlso
                   heap_pointer_overflow_case() AndAlso
                   jmpr_overflow_case() AndAlso
                   int_overflow_case() AndAlso
                   cut_overflow_case() AndAlso
                   div_and_ext_by_zero_case() AndAlso
                   fsub_carry_over_case() AndAlso
                   shift_carry_over_case() AndAlso
                   reimport_and_partial_import_failure_case() AndAlso
                   heap_access_preserves_carry_over_case() AndAlso
                   malformed_big_udec_halts_with_invalid_buffer_size_case() AndAlso
                   div_and_ext_resolve_both_destinations_before_writing_case()
        End Function
    End Class
End Namespace
