
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.constants
Imports osi.root.connector
Imports osi.root.formation
Imports osi.root.utils
Imports osi.service.interpreter.primitive

Partial Public NotInheritable Class logic
    Partial Public NotInheritable Class importer
        Private Const comment_start As String = "##"
        Private Shared ReadOnly separators() As String = Function() As String()
                                                             Dim v As New vector(Of String)()
                                                             For i As UInt32 = 0 To strlen(space_chars) - uint32_1
                                                                 v.emplace_back(space_chars(CInt(i)))
                                                             Next
                                                             Return +v
                                                         End Function()
        Private Shared ReadOnly surround_strs() As String = Nothing

        Private ReadOnly functions As interrupts

        Public Sub New(ByVal functions As interrupts)
            assert(Not functions Is Nothing)
            Me.functions = functions
        End Sub

        Public Sub New()
            Me.New(New interrupts())
        End Sub

        Public Function import(ByVal s As vector(Of String), ByVal o As vector(Of instruction_gen)) As Boolean
            If s Is Nothing OrElse o Is Nothing Then
                Return False
            End If
            Dim r As New vector(Of instruction_gen)()
            Dim p As UInt32 = 0
            Dim e As instruction_gen = Nothing
            While parse(s, p, e)
                r.emplace_back(e)
            End While
            If p <> s.size() Then
                Return False
            End If
            o.emplace_back(r)
            Return True
        End Function

        Public Function import(ByVal s As String, ByVal o As vector(Of instruction_gen)) As Boolean
            If s.null_or_empty() Then
                Return False
            End If
            Dim start As Int32 = s.IndexOf(comment_start, StringComparison.Ordinal)
            If start >= 0 Then
                Dim sb As New System.Text.StringBuilder(s.Length())
                Dim pos As Int32 = 0
                While start >= 0
                    sb.Append(s, pos, start - pos)
                    Dim [end] As Int32 = s.IndexOf(character.newline, start + comment_start.Length())
                    If [end] < 0 Then
                        pos = s.Length()
                        Exit While
                    End If
                    pos = [end]
                    start = s.IndexOf(comment_start, pos + 1, StringComparison.Ordinal)
                End While
                If pos < s.Length() Then
                    sb.Append(s, pos, s.Length() - pos)
                End If
                s = sb.ToString()
            End If
            Dim v As vector(Of String) = Nothing
            Return strsplit(s, separators, surround_strs, v) AndAlso
                   Not v.null_or_empty() AndAlso
                   import(v, o)
        End Function

        Private Function import_proxy(Of T)(ByVal i As T,
                                            ByVal f As Func(Of T, vector(Of instruction_gen), Boolean),
                                            ByVal e As exportable) As Boolean
            assert(Not f Is Nothing)
            If e Is Nothing Then
                Return False
            End If

            Dim o As New vector(Of instruction_gen)()
            Return f(i, o) AndAlso e.import(+o)
        End Function

        Public Function import(ByVal s As vector(Of String), ByVal e As exportable) As Boolean
            Return import_proxy(s, AddressOf import, e)
        End Function

        Public Function import(ByVal s As String, ByVal e As exportable) As Boolean
            Return import_proxy(s, AddressOf import, e)
        End Function

        Public Function import(ByVal s As String, ByRef o As executor) As Boolean
            o = New simulator(functions)
            If import(s, direct_cast(Of exportable)(o)) Then
                Return True
            End If
            o = Nothing
            Return False
        End Function

        Public Function import(ByVal s As String) As executor
            Dim o As executor = Nothing
            assert(import(s, o))
            Return o
        End Function
    End Class
End Class
