
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.constants
Imports osi.root.delegates
Imports osi.root.formation
Imports builders = osi.service.compiler.logic.builders

Partial Public Class scope(Of WRITER As {lazy_list_writer, New},
                              __BUILDER As func_t(Of String, WRITER, Boolean),
                              __CODE_GENS As func_t(Of code_gens(Of WRITER)),
                              T As scope(Of WRITER, __BUILDER, __CODE_GENS, T))
    Protected NotInheritable Class type_alias_t
        Private ReadOnly m As New unordered_map(Of String, String)()

        Public Function define(ByVal [alias] As String, ByVal canonical_type As String) As Boolean
            assert(Not [alias].null_or_whitespace())
            [alias] = current_namespace_t.of([alias])
            assert(Not [alias].null_or_whitespace())
            assert(Not canonical_type.null_or_whitespace())
            Dim canonical As builders.parameter_type = normalized_type.parameter_type_of(canonical_type)
            assert(Not canonical Is Nothing)
            If builders.parameter_type.is_ref_type([alias]) Then
                raise_error(error_type.user, "Reference type ", [alias], " is not allowed to be aliased. ")
                Return False
            End If
            If canonical.ref Then
                raise_error(error_type.user,
                            "Reference type ",
                            [alias],
                            " or canonical ",
                            canonical,
                            " is not allowed to be used as a canonical type. ")
                Return False
            End If
            If [alias].Equals(canonical.non_ref_type()) Then
                raise_error(error_type.user,
                            "Cycle typedefs detected, alias ",
                            [alias],
                            " equals to its canonical.")
                Return False
            End If
            m([alias]) = canonical.non_ref_type()
            Return True
        End Function

        Public Function resolve(ByVal [alias] As String, ByRef canonical As String) As Boolean
            assert(Not [alias].null_or_whitespace())
            Return m.find([alias], canonical)
        End Function

        Default Public ReadOnly Property _D(ByVal [alias] As String) As String
            Get
                assert(Not [alias].null_or_whitespace())
                [alias] = m.find_or([alias], [alias])
                assert(Not [alias].null_or_whitespace())
                Return [alias]
            End Get
        End Property

        Public Sub remove(ByVal [alias] As String)
            assert(Not [alias].null_or_whitespace())
            m([alias]) = [alias]
        End Sub
    End Class

    Public Structure type_alias_proxy
        Public Function define(ByVal [alias] As String, ByVal canonical As String) As Boolean
            assert(current().features().with_type_alias())
            Return current().myself().type_alias().define([alias], canonical)
        End Function

        Default Public ReadOnly Property _D(ByVal [alias] As String) As String
            Get
                assert(Not builders.parameter_type.is_ref_type([alias]))
                Dim root As T = current()
                If Not root.features().with_type_alias() Then
                    Return [alias]
                End If
                Dim cur As String = [alias]
                Dim resolved As Boolean = False
                Do
                    resolved = False
                    Dim s As T = root
                    While Not s Is Nothing
                        Dim canonical As String = Nothing
                        If s.myself().type_alias().resolve(cur, canonical) Then
                            assert(Not canonical.null_or_whitespace())
                            If canonical.Equals(cur) Then
                                Return cur
                            End If
                            cur = canonical
                            resolved = True
                            Exit While
                        End If
                        s = s.parent
                    End While
                Loop While resolved
                Return cur
            End Get
        End Property

        Public Sub remove(ByVal [alias] As String)
            assert(current().features().with_type_alias())
            current().myself().type_alias().remove([alias])
        End Sub
    End Structure
End Class
