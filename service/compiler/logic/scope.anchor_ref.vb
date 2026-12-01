
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.formation
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class logic
    Partial Public NotInheritable Class scope
        Public NotInheritable Class anchor_ref
            Inherits function_signature

            Public Sub New(ByVal name As String,
                           ByVal return_type As String,
                           ByVal parameters() As builders.parameter_type)
                MyBase.New(name, return_type, parameters)
            End Sub

            Public Sub New(ByVal name As String,
                           ByVal return_type As String,
                           ByVal parameters As const_array(Of builders.parameter_type))
                MyBase.New(name, return_type, parameters)
            End Sub

            Public Function with_begin(ByVal begin As Func(Of data_ref)) As anchor
                Return New anchor(name, lazier.of(begin), return_type, parameters)
            End Function
        End Class

        ' This class stores only the signatures of callee_refs, but not their variable definitions. Variable definitions
        ' are still in scope.variable_t. Callers should first set the variable, it also ensures the anchor_refs won't be
        ' name-conflicted.
        Private NotInheritable Class anchor_ref_t
            Private ReadOnly decls As New unordered_map(Of String, anchor_ref)()
            Private ReadOnly defs As New unordered_map(Of String, anchor_ref)()

            Public Function decl(ByVal type As String,
                                 ByVal return_type As String,
                                 ByVal parameters() As builders.parameter_type) As Boolean
                assert(Not type.null_or_whitespace())
                assert(Not return_type.null_or_whitespace())
                If decls.emplace(type, New anchor_ref(type, return_type, parameters)).second() Then
                    Return True
                End If
                errors.anchor_ref_redefined(type, decls(type))
                Return False
            End Function

            Public Sub define(ByVal name As String, ByVal anchor As anchor_ref)
                assert(defs.emplace(name, anchor).second())
            End Sub

            Public Sub redefine(ByVal name As String, ByVal anchor As anchor_ref)
                assert(Not anchor Is Nothing)
                defs(name) = anchor
            End Sub

            Public Sub undefine(ByVal name As String)
                defs.erase(name)
            End Sub

            Public Function find_decl(ByVal type As String, ByRef o As anchor_ref) As Boolean
                Return decls.find(type, o)
            End Function

            Public Function [of](ByVal name As String, ByRef o As anchor_ref) As Boolean
                Return defs.find(name, o)
            End Function
        End Class

        Public Structure anchor_ref_proxy
            Private ReadOnly s As scope

            Public Sub New(ByVal s As scope)
                assert(Not s Is Nothing)
                Me.s = s
            End Sub

            Public Function decl(ByVal type As String,
                                 ByVal return_type As String,
                                 ByVal parameters() As builders.parameter_type) As Boolean
                Return s.ar.decl(type, return_type, parameters)
            End Function

            Public Function find_decl(ByVal type As String, ByRef o As anchor_ref) As Boolean
                Dim s As scope = Me.s
                While Not s Is Nothing
                    If s.ar.find_decl(type, o) Then
                        Return True
                    End If
                    s = s.parent
                End While
                Return False
            End Function

            Public Function declared(ByVal type As String) As Boolean
                Return find_decl(type, Nothing)
            End Function

            Public Function define(ByVal type As String, ByVal name As String) As Boolean
                Dim anchor As anchor_ref = Nothing
                If find_decl(type, anchor) Then
                    Me.s.ar.define(name, anchor)
                    Return True
                End If
                Return False
            End Function

            Public Function [of](ByVal name As String, ByRef o As anchor_ref) As Boolean
                Dim s As scope = Me.s
                While Not s Is Nothing
                    If s.ar.of(name, o) Then
                        Return True
                    End If
                    If s.v.find(name, Nothing) Then
                        Return False
                    End If
                    s = s.parent
                End While
                Return False
            End Function
        End Structure

        Public Function anchor_refs() As anchor_ref_proxy
            Return New anchor_ref_proxy(Me)
        End Function
    End Class
End Class
