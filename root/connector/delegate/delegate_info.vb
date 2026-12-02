
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Reflection
Imports osi.root.constants

Public NotInheritable Class delegate_info(Of T)
    Private Shared ReadOnly invoke As MethodInfo =
        Function() As MethodInfo
            assert(GetType(T).is(GetType([Delegate])))
            Dim invoke As MethodInfo = GetType(T).GetMethod("Invoke", binding_flags.instance_public_method)
            assert(Not invoke Is Nothing)
            Return invoke
        End Function()

    Private Shared Function compatible(ByVal src As Type, ByVal dst As Type) As Boolean
        Return (src Is dst) OrElse
               (Not src.IsValueType() AndAlso
                Not dst.IsValueType() AndAlso
                Not src.IsByRef() AndAlso
                Not dst.IsByRef() AndAlso
                dst.IsAssignableFrom(src))
    End Function

    ' Return true if one delegate of T can be created from mi.
    Public Shared Function match(ByVal mi As MethodInfo) As Boolean
        If mi Is Nothing OrElse mi.ContainsGenericParameters() Then
            Return False
        End If

        Dim invoke_params() As ParameterInfo = invoke.GetParameters()
        Dim mi_params() As ParameterInfo = mi.GetParameters()
        If array_size(invoke_params) <> array_size(mi_params) Then
            Return False
        End If

        If Not compatible(mi.ReturnType(), invoke.ReturnType()) Then
            Return False
        End If

        For i As Int32 = 0 To array_size_i(invoke_params) - 1
            If Not compatible(invoke_params(i).ParameterType(), mi_params(i).ParameterType()) Then
                Return False
            End If
        Next

        Return True
    End Function

    Private Sub New()
    End Sub
End Class
