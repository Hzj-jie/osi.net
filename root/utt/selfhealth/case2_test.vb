
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.lock

Public Class case2_test
    Inherits [case]

    <attributes.test>
    <attributes.reserved_processors(5)>
    Private Class case2_case
        Inherits cd_object(Of case2_case)

        Public Const multi_threading_case_thread_count As UInt32 = 4
        Public Const multi_threading_case_repeat_count As UInt32 = 1000
        Private Shared ReadOnly _prepare_runs As New atomic_int()
        Private Shared ReadOnly _finish_runs As New atomic_int()
        Private Shared ReadOnly _d_runs As New atomic_int()
        Private Shared ReadOnly _multi_threading_case_runs As New atomic_int()
        Private Shared ReadOnly b(multi_threading_case_thread_count - uint32_1) As Boolean
        Private Shared ReadOnly c(multi_threading_case_thread_count - uint32_1) As UInt32

        Public Shared Sub reset_counters()
            _prepare_runs.set(0)
            _finish_runs.set(0)
            _d_runs.set(0)
            _multi_threading_case_runs.set(0)
            System.Array.Clear(b, 0, b.Length)
            System.Array.Clear(c, 0, c.Length)
        End Sub

        Public Shared Function prepare_runs() As UInt32
            Return CUInt(+_prepare_runs)
        End Function

        Public Shared Function finish_runs() As UInt32
            Return CUInt(+_finish_runs)
        End Function

        Public Shared Function d_runs() As UInt32
            Return CUInt(+_d_runs)
        End Function

        Public Shared Function multi_threading_case_runs() As UInt32
            Return CUInt(+_multi_threading_case_runs)
        End Function

        <attributes.test>
        <attributes.reserved_processors(10)>
        <attributes.repeat(5)>
        Private Sub d()
            _d_runs.increment()
        End Sub

        <attributes.test>
        <attributes.repeat(10)>
        Private Function e() As Boolean
            Return False
        End Function

        <attributes.prepare>
        <attributes.repeat(100)>
        <attributes.reserved_processors(10000)>
        Private Sub prepare1()
            _prepare_runs.increment()
        End Sub

        <attributes.prepare>
        Private Sub prepare2()
            _prepare_runs.increment()
            _prepare_runs.increment()
        End Sub

        <attributes.finish>
        Private Sub finish1()
            _finish_runs.increment()
        End Sub

        <attributes.finish>
        Private Sub finish2()
            _finish_runs.increment()
            _finish_runs.increment()
        End Sub

        <attributes.finish>
        Private Sub finish3()
            _finish_runs.increment()
            _finish_runs.increment()
            _finish_runs.increment()
            _finish_runs.increment()
        End Sub

        <attributes.test>
        <attributes.multi_threading(multi_threading_case_thread_count)>
        <attributes.repeat(multi_threading_case_repeat_count)>
        Private Shared Sub multi_threading_case()
            _multi_threading_case_runs.increment()
            Dim thread_id As Int32 = 0
            thread_id = CInt(multithreading_case_wrapper.thread_id())
            assertion.more_or_equal_and_less(thread_id, 0, CInt(multi_threading_case_thread_count))
            assertion.is_false(b(thread_id))
            b(thread_id) = False
            assertion.is_false(b(thread_id))
            b(thread_id) = True
            assertion.is_true(b(thread_id))
            b(thread_id) = False
            c(thread_id) += uint32_1
            assertion.less_or_equal(c(thread_id), multi_threading_case_repeat_count)
        End Sub
    End Class

    <attributes.test>
    Private Class inherited_base_case
        Public Shared ReadOnly prepare_runs As New atomic_int()
        Public Shared ReadOnly finish_runs As New atomic_int()
        Public Shared ReadOnly base_test_runs As New atomic_int()

        <attributes.prepare>
        Protected Sub base_prepare()
            prepare_runs.increment()
        End Sub

        <attributes.finish>
        Public Sub base_finish()
            finish_runs.increment()
        End Sub

        <attributes.test>
        Protected Sub base_test()
            base_test_runs.increment()
        End Sub
    End Class

    <attributes.test>
    Private Class inherited_derived_case
        Inherits inherited_base_case

        Public Shared ReadOnly derived_test_runs As New atomic_int()

        <attributes.test>
        Public Sub derived_test()
            derived_test_runs.increment()
        End Sub
    End Class

    <attributes.test>
    Private Class inherited_empty_derived_case
        Inherits inherited_base_case
    End Class

    <attributes.test>
    Private Class flaky_case
        <attributes.test>
        <attributes.flaky>
        Private Shared Sub flaky_only()
        End Sub

        <attributes.test>
        <attributes.flaky>
        <attributes.command_line_specified>
        Private Shared Sub flaky_and_command_line_specified()
        End Sub
    End Class

    Private Shared Sub run_flaky_name_cases()
        Dim inner_field As FieldInfo = GetType(case_wrapper).GetField("c", BindingFlags.NonPublic Or BindingFlags.Instance)
        assertion.is_not_null(inner_field)
        Dim cases As vector(Of [case]) = case2.create(GetType(flaky_case))
        assertion.equal(cases.size(), CUInt(2))

        For i As UInt32 = 0 To cases.size() - uint32_1
            Dim outer As [case] = cases(i)
            assertion.is_true(TypeOf outer Is case_wrapper)
            Dim inner As [case] = direct_cast(Of [case])(inner_field.GetValue(outer))
            assertion.is_true(TypeOf inner Is flaky_case_wrapper)
            assertion.equal(inner.full_name, outer.full_name)
            assertion.equal(inner.assembly_qualified_name, outer.assembly_qualified_name)
            assertion.equal(inner.name, outer.name)
            assertion.not_equal(inner.name, "flaky_case_wrapper")
            If outer.name.EndsWith("flaky_and_command_line_specified") Then
                Dim cmd As [case] = direct_cast(Of [case])(inner_field.GetValue(inner))
                assertion.is_true(TypeOf cmd Is commandline_specified_case_wrapper)
                assertion.equal(cmd.full_name, outer.full_name)
                assertion.equal(cmd.assembly_qualified_name, outer.assembly_qualified_name)
                assertion.equal(cmd.name, outer.name)
            End If
        Next
    End Sub

    Private Shared Sub run_inherited_cases()
        inherited_base_case.prepare_runs.set(0)
        inherited_base_case.finish_runs.set(0)
        inherited_base_case.base_test_runs.set(0)
        inherited_derived_case.derived_test_runs.set(0)
        Dim derived_cases As vector(Of [case]) = case2.create(GetType(inherited_derived_case))
        assertion.equal(derived_cases.size(), CUInt(2))
        For i As UInt32 = 0 To derived_cases.size() - uint32_1
            assertion.is_true(derived_cases(i).prepare())
            assertion.is_true(derived_cases(i).run())
            assertion.is_true(derived_cases(i).finish())
        Next
        assertion.equal(CUInt(+inherited_base_case.prepare_runs), CUInt(2))
        assertion.equal(CUInt(+inherited_base_case.finish_runs), CUInt(2))
        assertion.equal(CUInt(+inherited_base_case.base_test_runs), uint32_1)
        assertion.equal(CUInt(+inherited_derived_case.derived_test_runs), uint32_1)

        Dim empty_cases As vector(Of [case]) = case2.create(GetType(inherited_empty_derived_case))
        assertion.equal(empty_cases.size(), uint32_1)
        assertion.is_true(empty_cases(0).prepare())
        assertion.is_true(empty_cases(0).run())
        assertion.is_true(empty_cases(0).finish())
        assertion.equal(CUInt(+inherited_base_case.prepare_runs), CUInt(3))
        assertion.equal(CUInt(+inherited_base_case.finish_runs), CUInt(3))
        assertion.equal(CUInt(+inherited_base_case.base_test_runs), CUInt(2))
    End Sub

    Public Overrides Function run() As Boolean
        case2_case.reset_counters()
        Dim base_constructed As UInt32 = case2_case.constructed()
        Dim cases As vector(Of [case]) = case2.create(GetType(case2_case))
        assertion.equal(cases.size(), CUInt(3))
        assertion.equal(cases(0).reserved_processors(), CShort(10))
        assertion.equal(cases(1).reserved_processors(), CShort(5))

        assertion.is_true(cases(0).prepare())
        assertion.is_true(cases(0).run())
        assertion.is_true(cases(0).finish())
        assertion.equal(case2_case.constructed() - base_constructed, CUInt(3))
        assertion.equal(case2_case.prepare_runs(), CUInt(3))
        assertion.equal(case2_case.finish_runs(), CUInt(7))
        assertion.equal(case2_case.d_runs(), CUInt(5))
        assertion.equal(case2_case.multi_threading_case_runs(), uint32_0)

        assertion.is_true(cases(1).prepare())
        assertion.is_false(cases(1).run())
        assertion.equal(case2_case.constructed() - base_constructed, CUInt(3))
        assertion.equal(case2_case.prepare_runs(), CUInt(6))
        assertion.equal(case2_case.finish_runs(), CUInt(7))
        assertion.equal(case2_case.d_runs(), CUInt(5))
        assertion.equal(case2_case.multi_threading_case_runs(), uint32_0)

        assertion.is_true(cases(2).prepare())
        assertion.is_true(cases(2).run())
        assertion.is_true(cases(2).finish())
        assertion.equal(case2_case.constructed() - base_constructed, CUInt(3))
        assertion.equal(case2_case.prepare_runs(), CUInt(9))
        assertion.equal(case2_case.finish_runs(), CUInt(14))
        assertion.equal(case2_case.d_runs(), CUInt(5))
        assertion.equal(case2_case.multi_threading_case_runs(),
                     case2_case.multi_threading_case_repeat_count * case2_case.multi_threading_case_thread_count)
        run_inherited_cases()
        run_flaky_name_cases()
        Return True
    End Function
End Class
