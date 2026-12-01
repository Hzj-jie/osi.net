
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.formation
Imports osi.root.utt
Imports osi.root.utt.attributes
Imports osi.service.compiler.logic
Imports osi.service.interpreter.primitive
Imports _sizeof = osi.service.compiler.logic._sizeof

Namespace logic
    ' TODO: Avoid using constructors directly.
    Public NotInheritable Class interrupt_test
        Inherits executor_case

        Private ReadOnly text As String
        Private ReadOnly input As disposer(Of StringReader)
        Private ReadOnly out As disposer(Of StringWriter)
        Private ReadOnly err As disposer(Of StringWriter)
        Private ReadOnly _interrupts As interrupts

        Public Sub New()
            MyBase.New(
                New _define("1", scope.type_t.variable_type),
                New _copy_const("1", New data_block(1)),
                New _define("i", scope.type_t.variable_type),
                New _define("input", scope.type_t.variable_type),
                New _interrupt("stdin", "i", "input"),
                New _interrupt("stdout", "input", "i"),
                New _interrupt("stderr", "input", "i"),
                New _define("len", scope.type_t.variable_type),
                New _sizeof("len", "input"),
                New _define("i-less-then-len", scope.type_t.variable_type),
                New _do_while("i-less-then-len", New paragraph(
                    New _define("char", scope.type_t.variable_type),
                    New _define("result", scope.type_t.variable_type),
                    New _cut_len("char", "input", "i", "1"),
                    New _interrupt("stdout", "char", "result"),
                    New _interrupt("stderr", "char", "result"),
                    New _add("i", "i", "1"),
                    New _less("i-less-then-len", "i", "len")
                ))
            )
            text = rnd_en_chars(rnd_int(1000, 2000))
            input = make_disposer(New StringReader(text))
            out = make_disposer(New StringWriter())
            err = make_disposer(New StringWriter())
            Dim io As New console_io()
            io.redirect_input(+input)
            io.redirect_output(+out)
            io.redirect_error(+err)
            _interrupts = New interrupts(io)
        End Sub

        Protected Overrides Sub check_result(ByVal e As not_null(Of simulator))
            assertion.equal(Convert.ToString(+out), strcat(text, text))
            assertion.equal(Convert.ToString(+err), strcat(text, text))
        End Sub

        Protected Overrides Function interrupts() As interrupts
            Return _interrupts
        End Function
    End Class

    <test>
    Public NotInheritable Class interrupt_edge_test
        Private Shared Function make_case(ByVal ParamArray lines() As String) As String
            Dim v As New vector(Of String)()
            assert(v.emplace_back(lines))
            Return v.str(newline.incode())
        End Function

        <test>
        Private Shared Sub aliased_parameter_and_result_preserves_input()
            Dim io As New console_io.test_wrapper()
            Dim code As String = make_case(
                "define x type*",
                "copy_const x shello",
                "interrupt stdout x x")
            Dim e As executor = Nothing
            If assertion.is_true(New importer(New interrupts(+io)).import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.assert_execute_without_errors()
                assertion.equal(io.output(), "hello")
            End If
        End Sub

        <test>
        Private Shared Sub one_byte_result_succeeds_and_zero_size_result_fails()
            Dim io As New console_io.test_wrapper()
            Dim code As String = make_case(
                "type byte 1",
                "define msg type*",
                "copy_const msg shi",
                "define res byte",
                "interrupt stdout msg res")
            Dim e As executor = Nothing
            If assertion.is_true(New importer(New interrupts(+io)).import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.assert_execute_without_errors()
                assertion.equal(io.output(), "hi")
            End If

            Dim zero_code As String = make_case(
                "define msg type*",
                "copy_const msg shi",
                "define z type0",
                "interrupt stdout msg z")
            assertion.is_false(New importer(New interrupts(+io)).import(zero_code, DirectCast(Nothing, executor)))
        End Sub

        <test>
        Private Shared Sub heap_result_resolves_once_and_executes()
            Dim io As New console_io.test_wrapper()
            Dim code As String = make_case(
                "define len type*",
                "copy_const len i2",
                "define_heap arr type* len",
                "define idx type*",
                "copy_const idx i0",
                "define msg type*",
                "copy_const msg sheap",
                "interrupt stdout msg arr[idx]")
            Dim e As executor = Nothing
            If assertion.is_true(New importer(New interrupts(+io)).import(code, e)) AndAlso
               assertion.is_not_null(e) Then
                e.assert_execute_without_errors()
                assertion.equal(io.output(), "heap")
            End If

            Dim instructions As New vector(Of String)()
            Using s As New scope(New interrupts(+io))
                assertion.is_true(s.variables().define("arr", scope.type_t.variable_type))
                assertion.is_true(s.variables().define("idx", scope.type_t.ptr_type))
                assertion.is_true(s.variables().define("msg", scope.type_t.variable_type))
                assertion.is_true(DirectCast(New _interrupt("stdout", "msg", "arr[idx]"), instruction_gen).build(instructions))
            End Using
            Dim add_count As Int32 = 0
            For i As UInt32 = 0 To instructions.size() - uint32_1
                If instructions(i).StartsWith("add ") Then
                    add_count += 1
                End If
            Next
            assertion.equal(add_count, 1)
        End Sub

        Private Sub New()
        End Sub
    End Class
End Namespace
