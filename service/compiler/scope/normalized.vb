
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Text
Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports osi.service.automata
Imports builders = osi.service.compiler.logic.builders

Partial Public Class scope(Of WRITER As {lazy_list_writer, New},
                              __BUILDER As func_t(Of String, WRITER, Boolean),
                              __CODE_GENS As func_t(Of code_gens(Of WRITER)),
                              T As scope(Of WRITER, __BUILDER, __CODE_GENS, T))
    Public NotInheritable Class type_name
        Public Shared Function [of](ByVal type As typed_node) As String
            assert(Not type Is Nothing)
            ' May use word().str()
            Return type.input_without_ignored()
        End Function

        Private Sub New()
        End Sub
    End Class

    ' A helper to always de-alias and apply namespace.
    Public NotInheritable Class normalized_type
        ' Calling these functions twice shouldn't make a difference.
        Public Shared Function parameter_type_of(ByVal type As String,
                                                 ByVal ignored_types As unordered_set(Of String)) _
                               As builders.parameter_type
            Return builders.parameter_type.of(type).map_type(
                Function(ByVal t As String) As String
                    Return [of](t, ignored_types)
                End Function)
        End Function

        Public Shared Function parameter_type_of(ByVal type As String) As builders.parameter_type
            Return parameter_type_of(type, Nothing)
        End Function

        Public Shared Function parameter_type_of(ByVal type As typed_node) As builders.parameter_type
            Return parameter_type_of(type_name.of(type))
        End Function

        Public Shared Function [of](ByVal type As String,
                                    ByVal ignored_types As unordered_set(Of String)) As String
            assert(Not type.null_or_whitespace())
            If Not ignored_types Is Nothing AndAlso ignored_types.find(type) <> ignored_types.end() Then
                Return type
            End If
            Dim open As Int32 = type.IndexOf(character.left_angle_bracket)
            If open = npos Then
                Return current().type_alias()(current_namespace_t.of(type))
            End If
            assert(open > 0)
            assert(type.EndsWith(character.right_angle_bracket))
            Dim o As New StringBuilder()
            o.Append(current().type_alias()(current_namespace_t.of(type.Substring(0, open)))).
              Append(character.left_angle_bracket)
            Dim inner As String = type.Substring(open + 1, type.Length() - open - 2)
            assert(Not inner.null_or_whitespace())
            Dim depth As Int32 = 0
            Dim start As Int32 = 0
            For i As Int32 = 0 To inner.Length() - 1
                Dim ch As Char = inner(i)
                If ch = character.left_angle_bracket Then
                    depth += 1
                ElseIf ch = character.right_angle_bracket Then
                    depth -= 1
                    assert(depth >= 0)
                ElseIf ch = character.comma AndAlso depth = 0 Then
                    o.Append(parameter_type_of(inner.Substring(start, i - start).Trim(), ignored_types).full_type()).
                      Append(character.comma)
                    start = i + 1
                End If
            Next
            assert(depth = 0)
            o.Append(parameter_type_of(inner.Substring(start).Trim(), ignored_types).full_type()).
              Append(character.right_angle_bracket)
            Return o.ToString()
        End Function

        Public Shared Function [of](ByVal type As String) As String
            Return [of](type, Nothing)
        End Function

        Public Shared Function [of](ByVal type As typed_node) As String
            Return [of](type_name.of(type))
        End Function

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class variable_name
        Public Shared Function [of](ByVal name As typed_node) As String
            assert(Not name Is Nothing)
            ' May use word().str()
            Return name.input_without_ignored()
        End Function

        Private Sub New()
        End Sub
    End Class

    ' A helper to apply namespace.
    Public NotInheritable Class fully_qualified_variable_name
        ' Calling these functions twice shouldn't make a difference.
        Public Shared Function [of](ByVal name As String) As String
            assert(Not name.null_or_whitespace())
            ' Not in a function, treat the variable namespace-qualified.
            If scope(Of T).current().is_root() Then
                Return current_namespace_t.of(name)
            End If
            Return name
        End Function

        Public Shared Function [of](ByVal name As typed_node) As String
            Return [of](variable_name.of(name))
        End Function

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class function_name
        Public Shared Function [of](ByVal name As typed_node) As String
            assert(Not name Is Nothing)
            ' May use word().str()
            Return name.input_without_ignored()
        End Function

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class fully_qualified_function_name
        Public Shared Function [of](ByVal name As typed_node) As String
            Return [of](function_name.of(name))
        End Function

        Public Shared Function [of](ByVal name As String) As String
            assert(Not name.null_or_whitespace())
            ' TODO: Avoid the hack of not adding :: for main.
            If name.Equals("main") Then
                Return name
            End If
            Return current_namespace_t.of(name)
        End Function

        Private Sub New()
        End Sub
    End Class

    Public NotInheritable Class template_name
        Public Shared Function [of](ByVal name As typed_node) As String
            assert(Not name Is Nothing)
            Return name.input_without_ignored()
        End Function
    End Class
End Class
