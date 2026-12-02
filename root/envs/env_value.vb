
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Collections
Imports System.Threading
Imports osi.root.connector
Imports osi.root.constants

Public Module _env_value
    Public Function env_value(ByVal str() As String, ByRef value As String) As Boolean
        If isemptyarray(str) Then
            Return False
        Else
            Dim envs As IDictionary = Environment.GetEnvironmentVariables()
            If Not envs.null_or_empty() Then
                For i As Int32 = 0 To array_size_i(str) - 1
                    If Not str(i).null_or_empty() AndAlso envs.Contains(str(i)) Then
                        value = Convert.ToString(envs(str(i)))
                        raise_error("environment variable ", str(i), " = ", value)
                        Return True
                    End If
                Next
            End If

            Return False
        End If
    End Function

    Public Function env_bool(ByVal envs() As String) As Boolean
        Return env_value(envs, default_string)
    End Function

    Public Function env_value(ByVal str() As String, ByRef o As Int32) As Boolean
        Dim s As String = Nothing
        Dim v As Int32 = 0
        If env_value(str, s) AndAlso Int32.TryParse(s, v) Then
            o = v
            Return True
        End If
        Return False
    End Function

    Public Function env_value(ByVal str() As String, ByRef o As Int64) As Boolean
        Dim s As String = Nothing
        Dim v As Int64 = 0
        If env_value(str, s) AndAlso Int64.TryParse(s, v) Then
            o = v
            Return True
        End If
        Return False
    End Function

    Public Function env_value(ByVal i As String, ByRef o As String) As Boolean
        If i.null_or_empty() Then
            Return False
        End If
        Dim v As String = Environment.GetEnvironmentVariable(i)
        If v Is Nothing Then
            Return False
        End If
        o = v
        Return True
    End Function

    Public Function env_bool(ByVal i As String) As Boolean
        Return env_value(i, default_string)
    End Function

    Public Function env_value(ByVal i As String, ByRef o As Int32) As Boolean
        Dim s As String = Nothing
        Dim v As Int32 = 0
        If env_value(i, s) AndAlso Int32.TryParse(s, v) Then
            o = v
            Return True
        End If
        Return False
    End Function

    Public Function env_value(ByVal i As String, ByRef o As Int64) As Boolean
        Dim s As String = Nothing
        Dim v As Int64 = 0
        If env_value(i, s) AndAlso Int64.TryParse(s, v) Then
            o = v
            Return True
        End If
        Return False
    End Function

    Public Function set_env(ByVal name As String, ByVal value As String) As Boolean
        Try
            Environment.SetEnvironmentVariable(name, value)
            Return True
        Catch
            Return False
        End Try
    End Function

    Public Function erase_env(ByVal name As String) As Boolean
        Return set_env(name, Nothing)
    End Function
End Module

Public NotInheritable Class scoped_environments
    Implements IDisposable

    Private ReadOnly envs() As String
    Private ReadOnly old_values() As String
    Private disposed As Int32

    Public Sub New(ByVal envs(,) As String)
        assert(envs.GetLength(1) >= 2)
        ReDim Me.envs(array_size_i(envs) - 1)
        ReDim Me.old_values(array_size_i(envs) - 1)
        For i As Int32 = 0 To array_size_i(envs) - 1
            Me.envs(i) = envs(i, 0)
            env_value(envs(i, 0), Me.old_values(i))
            assert(set_env(envs(i, 0), envs(i, 1)))
        Next
    End Sub

    Public Sub New(ByVal envs()() As String)
        ReDim Me.envs(array_size_i(envs) - 1)
        ReDim Me.old_values(array_size_i(envs) - 1)
        For i As Int32 = 0 To array_size_i(envs) - 1
            assert(array_size(envs(i)) >= 2)
            Me.envs(i) = envs(i)(0)
            env_value(envs(i)(0), Me.old_values(i))
            assert(set_env(envs(i)(0), envs(i)(1)))
        Next
    End Sub

    Public Sub New(ByVal name As String, ByVal value As String)
        ReDim Me.envs(0)
        ReDim Me.old_values(0)
        Me.envs(0) = name
        env_value(name, Me.old_values(0))
        assert(set_env(name, value))
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If Interlocked.Exchange(disposed, 1) <> 0 Then
            Return
        End If
        For i As Int32 = array_size_i(envs) - 1 To 0 Step -1
            assert(set_env(envs(i), old_values(i)))
        Next
        GC.SuppressFinalize(Me)
    End Sub

    Protected Overrides Sub Finalize()
        Dispose()
        GC.KeepAlive(Me)
        MyBase.Finalize()
    End Sub
End Class
