
Option Explicit On
Option Infer Off
Option Strict On

Imports osi.root.connector
Imports osi.root.envs
Imports osi.root.formation
Imports osi.root.utt
Imports osi.service.convertor

Public Class environment_transform_test
    Inherits [case]

    Private ReadOnly kv() As pair(Of String, String)

    Sub New()
        ReDim kv(16 - 1)
        For i As Int32 = 0 To array_size_i(kv) - 1
            kv(i) = pair.emplace_of(guid_str(), guid_str())
        Next
    End Sub

    Private Function run_case() As Boolean
        Const start_str As String = environment_transform_default_start_str
        Const end_str As String = environment_transform_default_end_str
        Dim p As String = Nothing
        Dim e As String = Nothing
        For i As Int32 = 0 To 128 - 1
            If rnd_bool() Then
                Dim r As Int32 = rnd_int(0, array_size_i(kv))
                p += start_str + kv(r).first + end_str
                e += kv(r).second
            ElseIf rnd_bool() Then
                p += start_str
                e += start_str
            ElseIf rnd_bool() Then
                p += end_str
                e += end_str
            Else
                Dim r As String = Nothing
                'hope there is no default environment ends with HHHH
                r = rnd_en_chars(rnd_int(1, 20)) + "HHHH"
                p += r
                e += r
            End If
        Next
        Dim o As String = p.env_transform()
        assertion.equal(o, e, p, " -> ", o, ", exp ", e)
        Return True
    End Function

    Public Overrides Function run() As Boolean
        Using New scoped_environments(kv.to_array())
            For i As Int32 = 0 To 1024 * 32 - 1
                If Not run_case() Then
                    Return False
                End If
            Next
            Return True
        End Using
    End Function
End Class

<attributes.test>
Public NotInheritable Class environment_transform_ordinal_test
    <attributes.test>
    Private Shared Sub ignores_linguistic_ignorable_characters_in_start_delimiter()
        Dim kvs() As pair(Of String, String) = {pair.emplace_of("KEY", "VAL")}
        Using New scoped_environments(kvs.to_array())
            Dim shy As String = ChrW(&HAD)
            Dim nul As String = ChrW(0)

            assertion.equal(strcat("$(KEY) $", shy, "(KEY) $(KEY)").env_transform(),
                            strcat("VAL $", shy, "(KEY) VAL"))
            assertion.equal(strcat("$(KEY) $", nul, "(KEY) $(KEY)").env_transform(),
                            strcat("VAL $", nul, "(KEY) VAL"))
            assertion.equal(strcat("$", shy, "(KEY) $(KEY)").env_transform(),
                            strcat("$", shy, "(KEY) VAL"))
            assertion.equal(strcat("$", nul, "(KEY) $(KEY)").env_transform(),
                            strcat("$", nul, "(KEY) VAL"))
        End Using
    End Sub

    Private Sub New()
    End Sub
End Class
