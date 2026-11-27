
Option Explicit On
Option Infer Off
Option Strict On

Imports System.IO
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.utils
Imports compiler = osi.service.compiler.b2style
Imports executor = osi.service.interpreter.primitive.executor

Public Module b2stylec
    Public Sub main(ByVal args() As String)
        global_init.execute(global_init_level.functor)
        Dim source As String = Nothing
        Dim binary_output_path As String = Nothing
        If isemptyarray(args) Then
            source = Console.In().ReadToEnd()
        ElseIf array_size(args) = 1 Then
            source = File.ReadAllText(args(0))
        Else
            source = File.ReadAllText(args(0))
            binary_output_path = args(1)
        End If
        Dim e As executor = Nothing
        assert(compiler.with_default_functions().compile(source, e))
        If binary_output_path Is Nothing Then
            Dim s As String = Nothing
            assert(e.export(s))
            Console.Out().Write(s)
        Else
            Dim b() As Byte = Nothing
            assert(e.export(b))
            Using binary_output As New FileStream(binary_output_path, FileMode.Create)
                binary_output.Write(b, 0, array_size_i(b))
            End Using
        End If
    End Sub
End Module
