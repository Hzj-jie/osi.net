
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class logic
    ' Define an array with @name, @type and @size
    Private NotInheritable Class _define_heap
        Implements instruction_gen

        Private ReadOnly name As String
        Private ReadOnly type As String
        Private ReadOnly size As String

        Public Sub New(ByVal name As String,
                       ByVal type As String,
                       ByVal size As String)
            assert(Not name.null_or_whitespace())
            assert(Not type.null_or_whitespace())
            assert(Not size.null_or_whitespace())
            Me.name = name
            Me.type = type
            Me.size = size
        End Sub

        Private Function build(ByVal o As vector(Of String)) As Boolean Implements instruction_gen.build
            assert(Not o Is Nothing)
            Dim resolved_type As String = type
            If Not scope.current().types().retrieve(resolved_type, Nothing) Then
                If Not scope.current().anchor_refs().declared(resolved_type) Then
                    errors.type_undefined(type, name)
                    Return False
                End If
                resolved_type = scope.type_t.ptr_type
            End If
            Dim size As variable = Nothing
            If Not variable.of(Me.size, o, size) Then
                Return False
            End If
            Dim size_ref As data_ref = scope.current().variables().export(size.name).data_ref
            If size_ref.relative() Then
                size_ref = data_ref.rel(size_ref.offset() + 1)
            End If
            If size.index Then
                size_ref = size_ref.to_heap()
            End If
            Dim offset As UInt64 = 0
            If Not scope.current().variables().define(name, resolved_type, offset) Then
                Return False
            End If
            o.emplace_back(command_str(command.push))
            o.emplace_back(instruction_builder.str(command.alloc, "rel0", size_ref))
            scope.current().when_end_scope(Sub()
                                               If scope.current().variables().defined_in_current_scope(name, offset) Then
                                                   ' The heap ptr has not been removed.
                                                   o.emplace_back(instruction_builder.str(command.dealloc, "rel0"))
                                               End If
                                               o.emplace_back(command_str(command.pop))
                                           End Sub)
            Return True
        End Function
    End Class
End Class
