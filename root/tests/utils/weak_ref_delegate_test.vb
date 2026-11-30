
Option Explicit On
Option Infer Off
Option Strict On

Imports System.Runtime.CompilerServices
Imports osi.root.connector
Imports osi.root.utils
Imports osi.root.utt
Imports osi.root.utt.attributes

<test>
Public NotInheritable Class weak_ref_delegate_test
    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_value(ByVal default_value As Int32) As Func(Of Int32)
        Dim o As New Object()
        Dim f As Func(Of Int32) = weak_ref_delegate.bind(o,
                                                         Function(ByVal i As Object) As Int32
                                                             Return 100
                                                         End Function,
                                                         default_value)
        assertion.equal(f(), 100)
        GC.KeepAlive(o)
        Return f
    End Function

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Function bind_temp_ref(ByVal default_value As String) As Func(Of String)
        Dim o As New Object()
        Dim f As Func(Of String) = weak_ref_delegate.bind(o,
                                                          Function(ByVal i As Object) As String
                                                              Return "alive"
                                                          End Function,
                                                          default_value)
        assertion.equal(f(), "alive")
        GC.KeepAlive(o)
        Return f
    End Function

    <test>
    Private Shared Sub action_bind()
        Dim r As Boolean = False
        Dim o As New Object()
        weak_ref_delegate.bind(o, Sub(ByVal i As Object)
                                      assertion.reference_equal(i, o)
                                      r = True
                                  End Sub)()
        assertion.is_true(r)
    End Sub

    <test>
    Private Shared Sub func_bind()
        Dim r As Boolean = False
        Dim o As New Object()
        Dim j As Object = weak_ref_delegate.bind(o, Function(ByVal i As Object) As Object
                                                        assertion.reference_equal(i, o)
                                                        r = True
                                                        Return i
                                                    End Function)()
        assertion.is_true(r)
        assertion.reference_equal(o, j)
    End Sub

    <test>
    Private Shared Sub func_bind_returns_default_value_after_gc()
        Dim fv As Func(Of Int32) = bind_temp_value(42)
        Dim fr As Func(Of String) = bind_temp_ref("fallback")
        garbage_collector.waitfor_collect()
        assertion.equal(fv(), 42)
        assertion.equal(fr(), "fallback")
    End Sub

    Private Sub New()
    End Sub
End Class
