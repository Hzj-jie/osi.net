
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Text
Imports System.Threading
Imports osi.root.constants

Public Module _delegate2
    Public Function delegate_is_pinning_object(ByVal d As [Delegate], ByVal o As Object) As Boolean
        If d Is Nothing OrElse o Is Nothing Then
            Return False
        End If
        For Each sub_d As [Delegate] In d.GetInvocationList()
            If Not sub_d.Target() Is Nothing AndAlso object_compare(sub_d.Target(), o) = 0 Then
                Return True
            End If
        Next
        Return False
    End Function

    <Extension()> Public Function is_pinning_object(ByVal d As [Delegate], ByVal o As Object) As Boolean
        Return delegate_is_pinning_object(d, o)
    End Function

    <Extension()> Public Function type_restore(Of T) _
                                              (ByVal v As Action(Of T),
                                               Optional ByVal assert_on_cast_failure As Boolean = True) _
                                              As Action(Of Object)
        If v Is Nothing Then
            Return Nothing
        End If
        Return Sub(ByVal x As Object)
                   v(direct_cast(Of T)(x, assert_on_cast_failure))
               End Sub
    End Function

    <Extension()> Public Function safe_invoke(ByVal method As [Delegate], ByVal args() As Object) As Object
        If method Is Nothing Then
            Return Nothing
        End If
        Return do_(AddressOf method.DynamicInvoke, args, Nothing)
    End Function

    ' This should be rarely used, a typical scenario is to run clean up only.
    <Extension()> Public Sub ignore_exceptions(ByVal v As Action)
        If Not v Is Nothing Then
            Try
                v()
            Catch
            End Try
        End If
    End Sub

    <Extension()> Public Function method_name(ByVal d As [Delegate]) As String
#If PocketPC OrElse Smartphone Then
        Return "#CANNOT_GET_INVOKE_NAME#"
#Else
        If Not d Is Nothing Then
            Try
                Return d.Method().Name()
            Catch
            End Try
        End If
        Return "#CANNOT_GET_INVOKE_NAME#"
#End If
    End Function

    <Extension()> Public Function method_identity(ByVal d As [Delegate]) As String
        If Not d Is Nothing Then
            Try
                Dim rtn As New StringBuilder()
                If Not d.Target() Is Nothing Then
                    rtn.Append(d.Target().GetType().FullName()) _
                       .Append(character.colon)
                End If
                rtn.Append(d.Method().DeclaringType().FullName()) _
                   .Append(character.colon) _
                   .Append(d.Method().Name())
                If isdebugmode() Then
                    rtn.Append(character.at) _
                       .Append(d.Method().Module().FullyQualifiedName())
                End If
                Return Convert.ToString(rtn)
            Catch
            End Try
        End If

        Return "#CANNOT_GET_INVOKE_IDENTITY#"
    End Function

    <Extension()> Public Function to_thread_start(ByVal a As Action) As ThreadStart
        assert(Not a Is Nothing)
        Return Sub()
                   a()
               End Sub
    End Function
End Module
